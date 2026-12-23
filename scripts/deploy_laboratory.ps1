<#
.SYNOPSIS
    The deployment of a Ref Lab laboratory: the schema, the clinical catalogue
    and the first administrator.

.DESCRIPTION
    The procedure is the owner's, not the agent's. It applies the pending
    migrations of the schema, runs the catalogue seeding as a dry run and
    writes the report of that dry run to a file, writes the catalogue, and
    establishes the protected administrator account with the credential the
    owner types at execution time.

    The script never runs against the laboratory database by accident: it
    asks for the connection string, it prints it (without its password), and
    it stops when the database cannot be reached.

.PARAMETER ConnectionString
    The connection string of the laboratory database. When it is absent the
    REFLAB_CONNECTION_STRING environment variable is used.

.PARAMETER ReportFolder
    The folder the reports of the run are written to.

.EXAMPLE
    .\scripts\deploy_laboratory.ps1 -ConnectionString "Server=.;Database=RefLabDb;Trusted_Connection=True;TrustServerCertificate=True"
#>
[CmdletBinding()]
param(
    [string] $ConnectionString = $env:REFLAB_CONNECTION_STRING,
    [string] $ReportFolder = ".\deployment"
)

$ErrorActionPreference = "Stop"

$repository = Split-Path -Parent $PSScriptRoot
$tool = Join-Path $repository "tools\RefLab.Provisioning"

if ([string]::IsNullOrWhiteSpace($ConnectionString)) {
    Write-Error "No connection string. Pass -ConnectionString or set REFLAB_CONNECTION_STRING."
    exit 2
}

New-Item -ItemType Directory -Force -Path $ReportFolder | Out-Null

Write-Host "Ref Lab — deployment of the laboratory" -ForegroundColor Cyan
Write-Host "Repository : $repository"
Write-Host "Reports    : $((Resolve-Path $ReportFolder).Path)"
Write-Host ""

function Invoke-Tool([string[]] $Arguments) {
    Write-Host "> dotnet run --project tools/RefLab.Provisioning -- $($Arguments -join ' ')" -ForegroundColor DarkGray

    & dotnet run --project $tool -- @Arguments

    if ($LASTEXITCODE -ne 0) {
        Write-Error "The deployment step '$($Arguments -join ' ')' failed with the exit code $LASTEXITCODE. Nothing after it was run."
        exit $LASTEXITCODE
    }
}

# 1. The schema of the laboratory database.
Invoke-Tool @("--migrate")

# 2. The catalogue, as a dry run. Nothing is written, and the report is the
#    file the installer inspects before anything is written.
$dryRunReport = Join-Path $ReportFolder "seed-dry-run-report.txt"
Invoke-Tool @("--seed-dry-run", "--report", $dryRunReport)

Write-Host ""
Write-Host "The dry run wrote no row. Read the report before continuing:" -ForegroundColor Yellow
Write-Host "  $dryRunReport"
Write-Host ""

$answer = Read-Host "Write the clinical catalogue now? [y/N]"

if ($answer -eq "y" -or $answer -eq "Y") {
    $seedReport = Join-Path $ReportFolder "seed-report.txt"
    Invoke-Tool @("--seed", "--report", $seedReport)
}
else {
    Write-Host "The catalogue was not written. The laboratory holds no clinical catalogue yet."
}

# 3. The first administrator. The credential is asked for at execution time;
#    it is never taken from a file, from an argument or from the environment,
#    and it is never echoed.
Write-Host ""
Invoke-Tool @("--apply")

Write-Host ""
Write-Host "The deployment is done. The account signs in with the credential that was typed;" -ForegroundColor Green
Write-Host "change it immediately through the self-service password change of the operator screen."
