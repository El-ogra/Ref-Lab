<#
.SYNOPSIS
    Builds the offline package of the laboratory.

.DESCRIPTION
    The laboratory receives one package that carries everything it needs on
    a machine with no internet connection:

      - the installer of the laboratory,
      - the published application,
      - the media of SQL Server Express 2022 (decision 21.13),
      - the installer of the .NET 8 desktop runtime,
      - the reconciliation reports of the laboratory,
      - the documentation of the laboratory,
      - the manifest of the package, which names every file with its digest.

    The script writes the manifest after the package is assembled, and the
    installer verifies it before it writes anything to the machine. Nothing in
    the package contacts an external service.

    Every prerequisite of the package is required: a package that is built
    without one of them is a package that fails on the machine of the
    laboratory, which is the moment the owner can least afford it. The
    script therefore refuses to build a package whose prerequisites are
    missing, and it names the one that is missing.

.PARAMETER OutputPath
    The folder the package is written to.

.PARAMETER PublishPath
    The folder the published application is taken from.

.PARAMETER SqlMediaPath
    The folder the media of SQL Server Express 2022 was unpacked into.

.PARAMETER DotnetRuntimePath
    The installer of the .NET 8 desktop runtime. It is required: a machine
    with no internet connection has to be able to install it.

.EXAMPLE
    .\build_offline_package.ps1 -OutputPath C:Package -PublishPath C:RefLabpublish -SqlMediaPath C:SQLEXPRESS_2022 -DotnetRuntimePath C:dotnet-desktop-runtime.exe
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$OutputPath,
    [Parameter(Mandatory = $true)][string]$PublishPath,
    [Parameter(Mandatory = $true)][string]$SqlMediaPath,
    [Parameter(Mandatory = $true)][string]$DotnetRuntimePath,
    [Parameter(Mandatory = $false)][string]$RepositoryRoot = (Split-Path -Parent $PSScriptRoot)
)

$ErrorActionPreference = 'Stop'

function Write-Step([string]$Message) {
    Write-Host "[package] $Message"
}

# ------------------------------------------------------------ the prerequisites --

if (-not (Test-Path $PublishPath)) {
    throw "The published application was not found at '$PublishPath'."
}

foreach ($program in @('RefLab.Presentation.exe', 'RefLab.Installer.exe')) {
    if (-not (Test-Path -Path (Join-Path $PublishPath $program) -PathType Leaf)) {
        throw "The published application at '$PublishPath' does not carry '$program', so the package is not built."
    }
}

if (-not (Test-Path $SqlMediaPath)) {
    throw "The media of SQL Server Express 2022 was not found at '$SqlMediaPath'."
}

if (-not (Test-Path -Path (Join-Path $SqlMediaPath 'setup.exe') -PathType Leaf)) {
    throw "The media of SQL Server Express 2022 at '$SqlMediaPath' does not carry 'setup.exe', so the package is not built."
}

if (-not (Test-Path -Path $DotnetRuntimePath -PathType Leaf)) {
    throw "The installer of the .NET 8 desktop runtime was not found at '$DotnetRuntimePath', so the package is not built: a machine with no internet connection has to be able to install it."
}

$documents = @(
    'RefLab_Deployment_Runbook_EN.md',
    'RefLab_Deployment_Runbook_EN.md',
    'RefLab_Release_Notes_EN.md',
    'README.md')

foreach ($document in $documents | Sort-Object -Unique) {
    $source = Join-Path $RepositoryRoot $document

    if (-not (Test-Path -Path $source -PathType Leaf)) {
        throw "The documentation '$document' was not found at '$source', so the package is not built."
    }
}

foreach ($attribution in @('LICENSE.txt', 'EULA.txt', 'REDISTRIBUTION-NOTICE.txt')) {
    $source = Join-Path $SqlMediaPath $attribution

    if (-not (Test-Path -Path $source -PathType Leaf)) {
        throw "The licence text '$attribution' was not found in the media at '$source', so the package is not built."
    }
}

$reconciliationFolder = Join-Path $RepositoryRoot 'scripts/reconciliation'

if (-not (Test-Path $reconciliationFolder)) {
    throw "The reconciliation reports of the laboratory were not found at '$reconciliationFolder', so the package is not built."
}

$reports = Get-ChildItem -Path $reconciliationFolder -Filter 'R*.sql' -File

foreach ($key in @('R01', 'R02', 'R03', 'R04', 'R05')) {
    if (-not ($reports | Where-Object { $_.Name.StartsWith($key) })) {
        throw "The reconciliation report '$key' is missing from '$reconciliationFolder', so the package is not built."
    }
}

# ------------------------------------------------------------------ the package --

New-Item -ItemType Directory -Path $OutputPath -Force | Out-Null

$applicationFolder = Join-Path $OutputPath 'application'
$mediaFolder = Join-Path $OutputPath 'sqlserver-express-2022'
$runtimeFolder = Join-Path $OutputPath 'dotnet-desktop-runtime'
$docsFolder = Join-Path $OutputPath 'docs'
$reconciliationFolderInPackage = Join-Path $applicationFolder 'reconciliation'

foreach ($folder in @($applicationFolder, $mediaFolder, $runtimeFolder, $docsFolder, $reconciliationFolderInPackage)) {
    New-Item -ItemType Directory -Path $folder -Force | Out-Null
}

Write-Step 'The application is copied into the package.'
Copy-Item -Path (Join-Path $PublishPath '*') -Destination $applicationFolder -Recurse -Force

Write-Step 'The media of SQL Server Express 2022 is copied into the package.'
Copy-Item -Path (Join-Path $SqlMediaPath '*') -Destination $mediaFolder -Recurse -Force

Write-Step 'The installer of the .NET 8 desktop runtime is copied into the package.'
Copy-Item -Path $DotnetRuntimePath -Destination $runtimeFolder -Force

Write-Step 'The reconciliation reports of the laboratory are copied into the package.'
Copy-Item -Path (Join-Path $reconciliationFolder '*') -Destination $reconciliationFolderInPackage -Force

Write-Step 'The documentation of the laboratory is copied into the package.'
foreach ($document in $documents | Sort-Object -Unique) {
    Copy-Item -Path (Join-Path $RepositoryRoot $document) -Destination $docsFolder -Force
}

Write-Step 'The licence and the attribution of the media of SQL Server Express are copied into the package.'
foreach ($attribution in @('LICENSE.txt', 'EULA.txt', 'REDISTRIBUTION-NOTICE.txt')) {
    Copy-Item -Path (Join-Path $SqlMediaPath $attribution) -Destination $docsFolder -Force
}

Write-Step 'The size of the package is stated to the owner.'

$packageBytes = (Get-ChildItem -Path $OutputPath -Recurse -File | Measure-Object -Property Length -Sum).Sum
$packageMegabytes = [math]::Round($packageBytes / 1MB, 1)

Set-Content -Path (Join-Path $OutputPath 'package-size.txt') -Value ("The package of the laboratory is $packageMegabytes MB.") -Encoding UTF8

Write-Step "The package is $packageMegabytes MB."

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
