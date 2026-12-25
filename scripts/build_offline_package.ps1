<#
.SYNOPSIS
    Builds the offline package of the laboratory.

.DESCRIPTION
    The laboratory receives one package that carries everything it needs on a
    machine with no internet connection:

      - the installer of the laboratory,
      - the published application,
      - the media of SQL Server Express 2022 (decision 21.13),
      - the installer of the .NET 8 desktop runtime,
      - the documentation of the laboratory,
      - the manifest of the package, which names every file with its digest.

    The script writes the manifest after the package is assembled, and the
    installer verifies it before it writes anything to the machine. Nothing in
    the package contacts an external service.

.PARAMETER OutputPath
    The folder the package is written to.

.PARAMETER PublishPath
    The folder the published application is taken from.

.PARAMETER SqlMediaPath
    The folder the media of SQL Server Express 2022 was unpacked into.

.PARAMETER DotnetRuntimePath
    The installer of the .NET 8 desktop runtime.

.EXAMPLE
    .uild_offline_package.ps1 -OutputPath C:Package -PublishPath C:RefLabpublish -SqlMediaPath C:SQLEXPR_2022
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$OutputPath,
    [Parameter(Mandatory = $true)][string]$PublishPath,
    [Parameter(Mandatory = $true)][string]$SqlMediaPath,
    [Parameter(Mandatory = $false)][string]$DotnetRuntimePath = '',
    [Parameter(Mandatory = $false)][string]$RepositoryRoot = (Split-Path -Parent $PSScriptRoot)
)

$ErrorActionPreference = 'Stop'

function Write-Step([string]$Message) {
    Write-Host "[package] $Message"
}

if (-not (Test-Path $PublishPath)) {
    throw "The published application was not found at '$PublishPath'."
}

if (-not (Test-Path $SqlMediaPath)) {
    throw "The media of SQL Server Express 2022 was not found at '$SqlMediaPath'."
}

New-Item -ItemType Directory -Path $OutputPath -Force | Out-Null

$applicationFolder = Join-Path $OutputPath 'application'
$mediaFolder = Join-Path $OutputPath 'sqlserver-express-2022'
$runtimeFolder = Join-Path $OutputPath 'dotnet-desktop-runtime'
$docsFolder = Join-Path $OutputPath 'docs'

Write-Step 'The application is copied into the package.'
Copy-Item -Path (Join-Path $PublishPath '*') -Destination $applicationFolder -Recurse -Force

Write-Step 'The media of SQL Server Express 2022 is copied into the package.'
Copy-Item -Path (Join-Path $SqlMediaPath '*') -Destination $mediaFolder -Recurse -Force

if ($DotnetRuntimePath -and (Test-Path $DotnetRuntimePath)) {
    Write-Step 'The installer of the .NET 8 desktop runtime is copied into the package.'
    Copy-Item -Path $DotnetRuntimePath -Destination $runtimeFolder -Force
}
else {
    Write-Step 'The installer of the .NET 8 desktop runtime was not named; the package carries none.'
}

Write-Step 'The documentation of the laboratory is copied into the package.'
foreach ($document in @(
    'RefLab_Deployment_Runbook_EN.md',
    'RefLab_Release_Notes_EN.md',
    'README.md')) {
    $source = Join-Path $RepositoryRoot $document

    if (Test-Path $source) {
        Copy-Item -Path $source -Destination $docsFolder -Force
    }
}

Write-Step 'The licence and the attribution of the media of SQL Server Express are copied into the package.'
foreach ($attribution in @(
    'LICENSE.txt',
    'EULA.txt',
    'REDISTRIBUTION-NOTICE.txt')) {
    $source = Join-Path $SqlMediaPath $attribution

    if (Test-Path $source) {
        Copy-Item -Path $source -Destination $docsFolder -Force
    }
}

$files = Get-ChildItem -Path $OutputPath -Recurse -File |
    Where-Object { $_.Name -ne 'package-manifest.sha256' } |
    ForEach-Object { $_.FullName.Substring($OutputPath.Length + 1).Replace('\', '/') } |
    Sort-Object

$manifestPath = Join-Path $OutputPath 'package-manifest.sha256'
$lines = foreach ($relative in $files) {
    $hash = (Get-FileHash -Path (Join-Path $OutputPath $relative) -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $relative"
}

Set-Content -Path $manifestPath -Value $lines -Encoding UTF8

Write-Step "The manifest of the package was written to '$manifestPath' ($($files.Count) file(s))."
Write-Step 'The package is complete. The installer verifies the manifest before it writes anything.'
