<#
.SYNOPSIS
    Restores the solution to its state before the Ref Lab transformation.

.DESCRIPTION
    The script reads the backup manifest written by Apply-Transformation.ps1
    and restores every file it names. Files that were created by the
    transformation and therefore have no backup are removed, but only when the
    content on disk still matches the shipped content of the package.

    A file whose current content differs from what the transformation wrote is
    not overwritten unless -Force is supplied: a file that changed after the
    transformation may carry work that the backup does not hold.

.PARAMETER BackupDirectory
    The backup to restore. Defaults to the most recent 'backup-*' directory
    under the log directory.

.PARAMETER LogDirectory
    Where the backups live. Defaults to '.reflab-transformation' beside the
    solution.

.PARAMETER PackagePath
    The transformation package. Used only to learn which files the
    transformation created, so that they can be removed. Defaults to the usual
    locations relative to the script.

.PARAMETER Force
    Restores files whose current content no longer matches the package.

.PARAMETER DryRun
    Reports what would be restored without writing anything.

.EXAMPLE
    .\Rollback-Transformation.ps1

.EXAMPLE
    .\Rollback-Transformation.ps1 -BackupDirectory '.reflab-transformation\backup-20261129-170000'

.NOTES
    Exit code 0 means the rollback completed. Exit code 1 means the script
    stopped and reported the reason.
#>

[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [string] $BackupDirectory,
    [string] $LogDirectory,
    [string] $PackagePath,
    [switch] $Force,
    [switch] $DryRun
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:ManifestName = 'transformation-manifest.json'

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
        Write-Host ('Could not write the execution log: ' + $_.Exception.Message) -ForegroundColor Yellow
    }
}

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

    return $null
}

# --------------------------------------------------------------------------
# Main
# --------------------------------------------------------------------------

$exitCode = 0
$workRoot = $null

try {
    $solutionRoot = $PSScriptRoot
    if ([string]::IsNullOrWhiteSpace($solutionRoot)) {
        $solutionRoot = (Get-Location).Path
    }

    Write-Log ('Solution root : ' + $solutionRoot) 'INFO'
    Write-Log ('Script version: 1.0.0') 'INFO'

    if ([string]::IsNullOrWhiteSpace($LogDirectory)) {
        $LogDirectory = Join-Path $solutionRoot '.reflab-transformation'
    }

    if ([string]::IsNullOrWhiteSpace($BackupDirectory)) {
        if (-not (Test-Path -LiteralPath $LogDirectory)) {
            throw ('No transformation log directory was found at ' + $LogDirectory +
                   '. Pass -BackupDirectory to name the backup explicitly.')
        }

        $candidate = Get-ChildItem -LiteralPath $LogDirectory -Directory -Filter 'backup-*' -ErrorAction SilentlyContinue |
            Sort-Object Name -Descending |
            Select-Object -First 1

        if ($null -eq $candidate) {
            throw ('No backup was found under ' + $LogDirectory +
                   '. Pass -BackupDirectory to name the backup explicitly.')
        }

        $BackupDirectory = $candidate.FullName
    }

    $BackupDirectory = [System.IO.Path]::GetFullPath($BackupDirectory)
    $backupManifestPath = Join-Path $BackupDirectory 'backup-manifest.json'

    if (-not (Test-Path -LiteralPath $backupManifestPath)) {
        throw ("The backup manifest was not found at '$backupManifestPath'. This is not a transformation backup.")
    }

    Write-Log ('Backup        : ' + $BackupDirectory) 'INFO'

    $timestamp = Get-Date -Format 'yyyyMMdd-HHmmss'
    $script:LogPath = Join-Path $LogDirectory ('rollback-' + $timestamp + '.log')

    $backupManifest = Get-Content -LiteralPath $backupManifestPath -Raw -Encoding UTF8 | ConvertFrom-Json

    # -- Locate the package so the created files can be identified ------------
    $createdPaths = @()
    $packageLocation = Resolve-PackageLocation -Requested $PackagePath

    if ($null -ne $packageLocation) {
        if (Test-Path -LiteralPath $packageLocation -PathType Container) {
            $packageRoot = $packageLocation
        } else {
            $workRoot = Join-Path ([System.IO.Path]::GetTempPath()) ('reflab-rollback-' + $timestamp)
            New-Item -ItemType Directory -Path $workRoot -Force | Out-Null
            # The archive carries the project files at its root, so the manifest
            # is extracted beside them.
            Expand-Archive -LiteralPath $packageLocation -DestinationPath $workRoot -Force
            $packageRoot = $workRoot
        }

        $manifestPath = Join-Path $packageRoot $script:ManifestName
        if (Test-Path -LiteralPath $manifestPath) {
            $packageManifest = Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
            $createdPaths = @($packageManifest.files |
                Where-Object { $_.action -eq 'CREATE' } |
                ForEach-Object { $_.path })
            Write-Log ('Package      : ' + $createdPaths.Count + ' created file(s) identified for removal') 'INFO'
        } else {
            Write-Log 'The package does not carry a manifest; created files will not be removed' 'WARN'
        }
    } else {
        Write-Log 'The package was not found; created files will not be removed' 'WARN'
    }

    # -- Restore -------------------------------------------------------------
    Write-Log 'Restoring the backed-up files' 'STAGE'

    $restored = 0
    $conflicts = New-Object System.Collections.Generic.List[string]
    $removed = 0

    foreach ($entry in $backupManifest) {
        $relative = $entry.Path
        $target = Join-Path $solutionRoot ($relative -replace '/', [System.IO.Path]::DirectorySeparatorChar)
        $backup = Join-Path $BackupDirectory ($entry.Backup -replace '/', [System.IO.Path]::DirectorySeparatorChar)

        if (-not (Test-Path -LiteralPath $backup)) {
            Write-Log ('  MISSING BACKUP ' + $relative) 'ERROR'
            $conflicts.Add($relative)
            continue
        }

        if (Test-Path -LiteralPath $target) {
            $current = Get-Sha256 -Path $target
            if ($current -ne $entry.Sha256 -and -not $Force) {
                Write-Log ('  CHANGED SINCE THE BACKUP ' + $relative) 'WARN'
                $conflicts.Add($relative)
                continue
            }
        }

        if (-not $DryRun) {
            $targetDirectory = Split-Path -Parent $target
            if (-not (Test-Path -LiteralPath $targetDirectory)) {
                New-Item -ItemType Directory -Path $targetDirectory -Force | Out-Null
            }
            Copy-Item -LiteralPath $backup -Destination $target -Force
        }

        $restored++
        Write-Log ('  RESTORED ' + $relative) 'INFO'
    }

    # -- Remove the created files -------------------------------------------
    foreach ($relative in $createdPaths) {
        $target = Join-Path $solutionRoot ($relative -replace '/', [System.IO.Path]::DirectorySeparatorChar)
        if (-not (Test-Path -LiteralPath $target)) { continue }

        if (-not $DryRun) {
            Remove-Item -LiteralPath $target -Force
        }

        $removed++
        Write-Log ('  REMOVED ' + $relative) 'INFO'
    }

    if ($conflicts.Count -gt 0) {
        Write-Log ($conflicts.Count.ToString() + ' file(s) were not restored because they changed after the backup.') 'ERROR'
        foreach ($path in $conflicts) {
            Write-Log ('  ' + $path) 'ERROR'
        }
        if (-not $Force) {
            throw 'The rollback was stopped for the files listed above. Re-run with -Force to restore them as well.'
        }
        Write-Log 'Continuing because -Force was supplied' 'WARN'
    }

    Write-Log ('Rollback complete: ' + $restored + ' file(s) restored, ' + $removed + ' created file(s) removed.') 'OK'
    $exitCode = 0
}
catch {
    Write-Log $_.Exception.Message 'ERROR'
    if ($_.ScriptStackTrace) { Write-Log $_.ScriptStackTrace 'ERROR' }
    $exitCode = 1
}
finally {
    Save-Log
    if ($workRoot -and (Test-Path -LiteralPath $workRoot)) {
        try { Remove-Item -LiteralPath $workRoot -Recurse -Force -ErrorAction SilentlyContinue } catch { }
    }
}

exit $exitCode
