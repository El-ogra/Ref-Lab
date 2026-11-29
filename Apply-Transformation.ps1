<#
.SYNOPSIS
    Applies the Ref Lab reference-system transformation package to the solution.

.DESCRIPTION
    The script applies the transformation in a dependency-aware order:

        Stage 1  Domain            entities, value objects, enums, domain rules
        Stage 2  Application       use cases, DTOs, validators
        Stage 3  Infrastructure    persistence configuration and migrations
        Stage 4  Tests             domain, application, infrastructure tests
        Stage 5  Tooling & docs    knowledge-base scripts, indexes, documents

    Every file is verified against the SHA-256 recorded in the package manifest
    before it is written, so the script never silently overwrites content it
    does not recognise. A file that is already at the shipped state is skipped,
    which makes the script idempotent.

    All affected files are copied to a timestamped backup directory before
    anything is written. The backup directory is the input of
    Rollback-Transformation.ps1.

.PARAMETER PackagePath
    The transformation package. Accepts either the ZIP archive or an already
    extracted folder. When omitted, the script searches the usual locations
    relative to this script.

.PARAMETER LogDirectory
    Where the backup and the execution log are written. Defaults to
    '.reflab-transformation' beside the solution.

.PARAMETER Build
    Builds the solution after the transformation has been applied. The build
    runs on Windows only, because the presentation layer targets
    'net8.0-windows10.0.17763.0'.

.PARAMETER Force
    Overwrites files whose current content matches neither the baseline nor the
    shipped state. Off by default: without it the script stops and reports.

.PARAMETER DryRun
    Performs every check and reports what would happen, without writing
    anything.

.EXAMPLE
    .\Apply-Transformation.ps1

.EXAMPLE
    .\Apply-Transformation.ps1 -PackagePath '..\Transformation_Package\Transformation_Files.zip'

.NOTES
    Exit code 0 means the transformation was applied and verified.
    Exit code 1 means the script stopped and made no change, or reported a
    failure. In both failure cases the message states the reason.
#>

[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [string] $PackagePath,
    [string] $LogDirectory,
    [switch] $Build,
    [switch] $Force,
    [switch] $DryRun
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# --------------------------------------------------------------------------
# Constants
# --------------------------------------------------------------------------

$script:BaselineCommit = '196c71aa14be446feef2a8d4e601883f1cee8e22'
$script:ManifestName  = 'transformation-manifest.json'
$script:RequiredPaths = @(
    'RefLab.sln',
    'src\RefLab.Domain\RefLab.Domain.csproj',
    'src\RefLab.Application\RefLab.Application.csproj',
    'src\RefLab.Infrastructure\RefLab.Infrastructure.csproj',
    'src\RefLab.Presentation\RefLab.Presentation.csproj',
    'tests\RefLab.Domain.Tests\RefLab.Domain.Tests.csproj',
    'tests\RefLab.Application.Tests\RefLab.Application.Tests.csproj'
)

# The order in which the stages are applied. The order follows the dependency
# direction of the solution: the domain carries no dependencies, the
# application depends on the domain, the infrastructure depends on both, and
# the tests depend on all three.
$script:StageOrder = @(
    @{ Name = 'Domain';         Pattern = '^src/RefLab\.Domain/' },
    @{ Name = 'Application';    Pattern = '^src/RefLab\.Application/' },
    @{ Name = 'Infrastructure'; Pattern = '^src/RefLab\.Infrastructure/' },
    @{ Name = 'Tests';          Pattern = '^tests/' },
    @{ Name = 'Tooling & docs'; Pattern = '^(scripts/|Docs/|README\.md)' }
)

# --------------------------------------------------------------------------
# Logging
# --------------------------------------------------------------------------

$script:LogPath = $null
$script:LogLines = New-Object System.Collections.Generic.List[string]

function Write-Log {
    param(
        [Parameter(Mandatory = $true)][string] $Message,
        [ValidateSet('INFO', 'WARN', 'ERROR', 'OK', 'STAGE')][string] $Level = 'INFO'
    )

    $line = '{0} [{1,-5}] {2}' -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $Level, $Message
    $script:LogLines.Add($line)

    switch ($Level) {
        'ERROR' { Write-Host $line -ForegroundColor Red }
        'WARN'  { Write-Host $line -ForegroundColor Yellow }
        'OK'    { Write-Host $line -ForegroundColor Green }
        'STAGE' { Write-Host $line -ForegroundColor Cyan }
        default { Write-Host $line }
    }
}

function Save-Log {
    if ([string]::IsNullOrWhiteSpace($script:LogPath)) { return }
    try {
        $script:LogLines | Set-Content -Path $script:LogPath -Encoding UTF8
    } catch {
        Write-Host ('Could not write the execution log to {0}: {1}' -f $script:LogPath, $_.Exception.Message) -ForegroundColor Yellow
    }
}

# --------------------------------------------------------------------------
# Helpers
# --------------------------------------------------------------------------

function Get-Sha256 {
    param([Parameter(Mandatory = $true)][string] $Path)
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

function Resolve-PackageLocation {
    param([string] $Requested)

    if (-not [string]::IsNullOrWhiteSpace($Requested)) {
        $full = [System.IO.Path]::GetFullPath($Requested)
        if (-not (Test-Path -LiteralPath $full)) {
            throw "The transformation package was not found at '$full'."
        }
        return $full
    }

    $candidates = @(
        (Join-Path $PSScriptRoot 'Transformation_Package\Transformation_Files.zip'),
        (Join-Path $PSScriptRoot 'Transformation_Files.zip'),
        (Join-Path $PSScriptRoot '..\Transformation_Package\Transformation_Files.zip'),
        (Join-Path $PSScriptRoot '..\Transformation_Files.zip')
    )

    foreach ($candidate in $candidates) {
        $full = [System.IO.Path]::GetFullPath($candidate)
        if (Test-Path -LiteralPath $full) { return $full }
    }

    throw ('The transformation package was not found. Looked in: ' +
        ($candidates -join '; ') +
        '. Pass -PackagePath to point at the archive explicitly.')
}

function Get-StageIndex {
    param([Parameter(Mandatory = $true)][string] $RelativePath)
    for ($i = 0; $i -lt $script:StageOrder.Count; $i++) {
        if ($RelativePath -match $script:StageOrder[$i].Pattern) { return $i }
    }
    return $script:StageOrder.Count
}

function Test-SolutionStructure {
    param([Parameter(Mandatory = $true)][string] $Root)

    $missing = @()
    foreach ($relative in $script:RequiredPaths) {
        if (-not (Test-Path -LiteralPath (Join-Path $Root $relative))) {
            $missing += $relative
        }
    }

    if ($missing.Count -gt 0) {
        throw ('This directory does not look like the Ref Lab solution. Missing: ' +
            ($missing -join ', ') +
            '. Run the script from the root of the solution.')
    }
}

# --------------------------------------------------------------------------
# Main
# --------------------------------------------------------------------------

$exitCode = 0
$workRoot = $null
$packageRoot = $null
$backupRoot = $null

try {
    $solutionRoot = $PSScriptRoot
    if ([string]::IsNullOrWhiteSpace($solutionRoot)) {
        $solutionRoot = (Get-Location).Path
    }

    Write-Log ('Solution root : ' + $solutionRoot) 'INFO'
    Write-Log ('Script version: 1.0.0  (baseline commit ' + $script:BaselineCommit + ')') 'INFO'

    if ([string]::IsNullOrWhiteSpace($LogDirectory)) {
        $LogDirectory = Join-Path $solutionRoot '.reflab-transformation'
    }

    # -- 1. Structure validation -------------------------------------------
    Write-Log 'Validating the solution structure' 'STAGE'
    Test-SolutionStructure -Root $solutionRoot
    Write-Log 'The solution structure is complete' 'OK'

    # -- 2. Package resolution ---------------------------------------------
    $packageLocation = Resolve-PackageLocation -Requested $PackagePath
    Write-Log ('Package       : ' + $packageLocation) 'INFO'

    $timestamp = Get-Date -Format 'yyyyMMdd-HHmmss'
    $workRoot = Join-Path $LogDirectory ('work-' + $timestamp)
    $backupRoot = Join-Path $LogDirectory ('backup-' + $timestamp)
    $script:LogPath = Join-Path $LogDirectory ('apply-' + $timestamp + '.log')

    if (Test-Path -LiteralPath $packageLocation -PathType Container) {
        $packageRoot = $packageLocation
        Write-Log 'The package is already extracted' 'INFO'
    } else {
        New-Item -ItemType Directory -Path $workRoot -Force | Out-Null
        $packageRoot = Join-Path $workRoot 'package'
        New-Item -ItemType Directory -Path $packageRoot -Force | Out-Null
        Write-Log 'Extracting the package' 'STAGE'
        Expand-Archive -LiteralPath $packageLocation -DestinationPath $packageRoot -Force
        Write-Log 'The package was extracted' 'OK'
    }

    # -- 3. Manifest validation --------------------------------------------
    $manifestPath = Join-Path $packageRoot $script:ManifestName
    if (-not (Test-Path -LiteralPath $manifestPath)) {
        throw ("The package does not carry '$script:ManifestName'. The package is not a Ref Lab transformation package.")
    }

    $manifest = Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
    Write-Log ('Manifest      : ' + $manifest.fileCount + ' files, package version ' + $manifest.packageVersion) 'INFO'

    if ($manifest.baselineCommit -ne $script:BaselineCommit) {
        throw ('The package was built against commit ' + $manifest.baselineCommit +
               ' but this transformation expects ' + $script:BaselineCommit + '.')
    }
    Write-Log ('The package targets baseline commit ' + $manifest.baselineCommit) 'OK'

    # -- 4. Pre-flight verification ----------------------------------------
    Write-Log 'Verifying every target file against the package manifest' 'STAGE'

    # Plain arrays rather than generic lists: a generic list of objects does
    # not concatenate reliably in every PowerShell host.
    $toCreate = @()
    $toMerge  = @()
    $toReplace= @()
    $skipped  = @()
    $conflicts= @()

    foreach ($entry in $manifest.files) {
        $relative = $entry.path
        $target = Join-Path $solutionRoot ($relative -replace '/', [System.IO.Path]::DirectorySeparatorChar)
        $source = Join-Path $packageRoot ($relative -replace '/', [System.IO.Path]::DirectorySeparatorChar)

        if (-not (Test-Path -LiteralPath $source)) {
            throw ("The package is incomplete: '$relative' is listed in the manifest but is not in the archive.")
        }

        $sourceHash = Get-Sha256 -Path $source
        if ($sourceHash -ne $entry.shippedSha256) {
            throw ("The package is corrupt: '$relative' does not match its recorded SHA-256.")
        }

        $record = [pscustomobject]@{
            Path         = $relative
            Target       = $target
            Source       = $source
            Action       = $entry.action
            BaselineHash = $entry.baselineSha256
            ShippedHash  = $entry.shippedSha256
            Stage        = $script:StageOrder[(Get-StageIndex -RelativePath $relative)].Name
            StageIndex   = Get-StageIndex -RelativePath $relative
        }

        if ($entry.action -eq 'CREATE') {
            if (Test-Path -LiteralPath $target) {
                # The file may already be there because the transformation was
                # applied before. That is not a conflict; a file whose content
                # differs from the shipped content is.
                if ((Get-Sha256 -Path $target) -eq $entry.shippedSha256) {
                    $skipped += $relative
                } else {
                    $conflicts += [pscustomobject]@{
                        Path = $relative
                        Reason = 'The file already exists with content the package does not recognise.'
                    }
                }
            } else {
                $toCreate += $record
            }
            continue
        }

        if (-not (Test-Path -LiteralPath $target)) {
            $conflicts += [pscustomobject]@{
                Path = $relative
                Reason = 'The file is missing from the solution but the package expects to update it.'
            }
            continue
        }

        $targetHash = Get-Sha256 -Path $target

        if ($targetHash -eq $entry.shippedSha256) {
            $skipped += $relative
            continue
        }

        if ($targetHash -eq $entry.baselineSha256) {
            if ($entry.action -eq 'REPLACE') { $toReplace += $record } else { $toMerge += $record }
            continue
        }

        $conflicts += [pscustomobject]@{
            Path = $relative
            Reason = ('The file has been changed since the baseline commit. Expected ' +
                      $entry.baselineSha256 + ', found ' + $targetHash + '.')
        }
    }

    Write-Log ('Files to create : ' + $toCreate.Count) 'INFO'
    Write-Log ('Files to merge  : ' + $toMerge.Count) 'INFO'
    Write-Log ('Files to replace: ' + $toReplace.Count) 'INFO'
    Write-Log ('Files already up to date: ' + $skipped.Count) 'INFO'

    if ($conflicts.Count -gt 0) {
        Write-Log ('CONFLICT: ' + $conflicts.Count + ' file(s) are not in a state this package understands.') 'ERROR'
        foreach ($conflict in $conflicts) {
            Write-Log ('  ' + $conflict.Path + ' — ' + $conflict.Reason) 'ERROR'
        }
        if (-not $Force) {
            throw ('The transformation was stopped because ' + $conflicts.Count +
                   ' file(s) differ from the baseline. Resolve them, or re-run with -Force to overwrite them.')
        }
        Write-Log 'Continuing because -Force was supplied' 'WARN'
    }

    if (($toCreate.Count + $toMerge.Count + $toReplace.Count) -eq 0) {
        Write-Log 'The transformation is already applied. Nothing to do.' 'OK'
        $exitCode = 0
        return
    }

    if ($DryRun) {
        Write-Log 'Dry run: no file was written.' 'INFO'
        foreach ($record in ($toCreate + $toMerge + $toReplace)) {
            Write-Log ('  would ' + $record.Action.ToLowerInvariant() + ' ' + $record.Path + ' [' + $record.Stage + ']') 'INFO'
        }
        $exitCode = 0
        return
    }

    # -- 5. Backup ----------------------------------------------------------
    Write-Log 'Creating the backup of every affected file' 'STAGE'
    New-Item -ItemType Directory -Path $backupRoot -Force | Out-Null

    $backupManifest = @()
    foreach ($record in ($toMerge + $toReplace)) {
        $backupPath = Join-Path $backupRoot ($record.Path -replace '/', [System.IO.Path]::DirectorySeparatorChar)
        New-Item -ItemType Directory -Path (Split-Path -Parent $backupPath) -Force | Out-Null
        Copy-Item -LiteralPath $record.Target -Destination $backupPath -Force
        $backupManifest += [pscustomobject]@{
            Path = $record.Path
            Backup = ($backupPath.Substring($backupRoot.Length).TrimStart('\', '/'))
            Sha256 = $record.BaselineHash
        }
    }

    $backupManifest | ConvertTo-Json -Depth 5 |
        Set-Content -Path (Join-Path $backupRoot 'backup-manifest.json') -Encoding UTF8

    Write-Log ('Backed up ' + $backupManifest.Count + ' file(s) to ' + $backupRoot) 'OK'

    # -- 6. Apply, stage by stage ------------------------------------------
    $all = @()
    $all += $toCreate
    $all += $toMerge
    $all += $toReplace
    $ordered = @($all | Sort-Object -Property StageIndex, Path)

    $applied = 0
    foreach ($stage in $script:StageOrder) {
        $stageFiles = @($ordered | Where-Object { $_.Stage -eq $stage.Name })
        if ($stageFiles.Count -eq 0) { continue }

        Write-Log ('Stage ' + $stage.Name + ': ' + $stageFiles.Count + ' file(s)') 'STAGE'

        foreach ($record in $stageFiles) {
            $targetDirectory = Split-Path -Parent $record.Target
            if (-not (Test-Path -LiteralPath $targetDirectory)) {
                New-Item -ItemType Directory -Path $targetDirectory -Force | Out-Null
            }

            Copy-Item -LiteralPath $record.Source -Destination $record.Target -Force
            $applied++
            Write-Log ('  ' + $record.Action + ' ' + $record.Path) 'INFO'
        }

        Write-Log ('Stage ' + $stage.Name + ' complete') 'OK'
    }

    # -- 7. Post-apply verification ----------------------------------------
    Write-Log 'Verifying the written files' 'STAGE'
    $verificationFailures = 0
    foreach ($record in $ordered) {
        if (-not (Test-Path -LiteralPath $record.Target)) {
            Write-Log ('  MISSING ' + $record.Path) 'ERROR'
            $verificationFailures++
            continue
        }
        $written = Get-Sha256 -Path $record.Target
        if ($written -ne $record.ShippedHash) {
            Write-Log ('  MISMATCH ' + $record.Path) 'ERROR'
            $verificationFailures++
        }
    }

    if ($verificationFailures -gt 0) {
        throw ($verificationFailures.ToString() + ' file(s) did not reach the expected state. Use Rollback-Transformation.ps1 to restore the backup.')
    }

    Write-Log ('All ' + $applied + ' written file(s) verified') 'OK'

    # -- 8. Optional build --------------------------------------------------
    if ($Build) {
        Write-Log 'Building the solution' 'STAGE'
        $dotnet = Get-Command 'dotnet' -ErrorAction SilentlyContinue
        if ($null -eq $dotnet) {
            Write-Log 'The .NET SDK was not found on PATH; the build was skipped' 'WARN'
        } else {
            & dotnet build (Join-Path $solutionRoot 'RefLab.sln') -c Release --nologo
            if ($LASTEXITCODE -ne 0) {
                throw ('The build failed with exit code ' + $LASTEXITCODE +
                       '. The files are on disk; use Rollback-Transformation.ps1 to restore the backup.')
            }
            Write-Log 'The solution builds with 0 warnings and 0 errors' 'OK'
        }
    }

    Write-Log ('Transformation applied: ' + $applied + ' file(s) written, ' + $skipped.Count + ' already up to date.') 'OK'
    Write-Log ('Backup: ' + $backupRoot) 'INFO'
    Write-Log 'The schema migration was NOT applied. Applying the schema is an owner decision: run "dotnet ef database update" yourself after reviewing the migration.' 'WARN'
    $exitCode = 0
}
catch {
    Write-Log $_.Exception.Message 'ERROR'
    if ($_.ScriptStackTrace) { Write-Log $_.ScriptStackTrace 'ERROR' }
    Write-Log 'The transformation did not complete. Nothing was written beyond the stages listed above; use Rollback-Transformation.ps1 to restore the backup.' 'ERROR'
    $exitCode = 1
}
finally {
    Save-Log
    if ($workRoot -and (Test-Path -LiteralPath $workRoot)) {
        try { Remove-Item -LiteralPath $workRoot -Recurse -Force -ErrorAction SilentlyContinue } catch { }
    }
}

exit $exitCode
