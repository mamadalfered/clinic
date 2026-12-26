#Requires -Version 5.1
<#
.SYNOPSIS
  Apply EF Core migrations for the iFarm Plus database.

.DESCRIPTION
  Reads ConnectionStrings__DefaultConnection from the live API .env
  (C:\inetpub\ifarm\api\.env) unless -ConnectionString is supplied.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File .\deploy\migrate-db.ps1

.EXAMPLE
  .\deploy\migrate-db.ps1 -List

.EXAMPLE
  .\deploy\migrate-db.ps1 -Migration A17_ChecklistActions
#>
[CmdletBinding()]
param(
    [string]$SiteRoot = "C:\inetpub\ifarm",
    [string]$Migration = "",
    [string]$ConnectionString = "",
    [switch]$List
)

$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"

. (Join-Path $PSScriptRoot "dotNetHelpers.ps1")
$dotnet = Get-DotNetExe
Assert-DotNetSdk8 -DotNetExe $dotnet

$deployDir = $PSScriptRoot
$repoRoot = Split-Path -Parent $deployDir
$apiProj = Join-Path $repoRoot "backend\4.EndPoints\Clinic.API\Clinic.API.csproj"
$infraProj = Join-Path $repoRoot "backend\3.Infrastructure\Clinic.Infrastructure\Clinic.Infrastructure.csproj"
$migrationsDir = Join-Path $repoRoot "backend\3.Infrastructure\Clinic.Infrastructure\Persistence\Migrations"
$liveEnv = Join-Path $SiteRoot "api\.env"
$deployEnv = Join-Path $deployDir "out\api\.env"

function Get-EnvConnectionString([string]$Path) {
    if (-not (Test-Path $Path)) { return $null }
    $line = Get-Content $Path | Where-Object { $_ -match '^ConnectionStrings__DefaultConnection=' } | Select-Object -First 1
    if (-not $line) { return $null }
    return ($line -replace '^ConnectionStrings__DefaultConnection=', '').Trim()
}

function Resolve-MigrationId([string]$NameOrFile) {
    if ([string]::IsNullOrWhiteSpace($NameOrFile)) { return $null }
    $name = $NameOrFile.Trim()
    if ($name.EndsWith(".cs", [StringComparison]::OrdinalIgnoreCase)) {
        $name = [IO.Path]::GetFileNameWithoutExtension($name)
    }
    if ($name.EndsWith(".Designer", [StringComparison]::OrdinalIgnoreCase)) {
        $name = $name.Substring(0, $name.Length - ".Designer".Length)
    }

    $files = Get-ChildItem -Path $migrationsDir -Filter "*.cs" -File |
        Where-Object { $_.Name -notmatch 'Designer\.cs$' -and $_.Name -ne 'AppDbContextModelSnapshot.cs' }

    $exact = $files | Where-Object { [IO.Path]::GetFileNameWithoutExtension($_.Name) -eq $name } | Select-Object -First 1
    if ($exact) { return [IO.Path]::GetFileNameWithoutExtension($exact.Name) }

    $byShort = $files | Where-Object {
        $id = [IO.Path]::GetFileNameWithoutExtension($_.Name)
        $id -match '^\d+_(.+)$' -and $Matches[1] -eq $name
    } | Select-Object -First 1
    if ($byShort) { return [IO.Path]::GetFileNameWithoutExtension($byShort.Name) }

    $available = ($files | ForEach-Object { [IO.Path]::GetFileNameWithoutExtension($_.Name) }) -join "`n  "
    throw "Migration not found: '$NameOrFile'`nAvailable:`n  $available"
}

Ensure-DotNetEf -DotNetExe $dotnet

if ($List) {
    Write-Host "==> Migrations in project" -ForegroundColor Cyan
    $listCs = if ([string]::IsNullOrWhiteSpace($ConnectionString)) { Get-EnvConnectionString $liveEnv } else { $ConnectionString }
    if ($listCs) {
        & $dotnet ef migrations list --project $infraProj --startup-project $apiProj --connection $listCs
    }
    else {
        & $dotnet ef migrations list --project $infraProj --startup-project $apiProj
    }
    if ($LASTEXITCODE -ne 0) { throw "dotnet ef migrations list failed." }
    exit 0
}

if ([string]::IsNullOrWhiteSpace($ConnectionString)) {
    $ConnectionString = Get-EnvConnectionString $liveEnv
    if ([string]::IsNullOrWhiteSpace($ConnectionString)) {
        $ConnectionString = Get-EnvConnectionString $deployEnv
    }
    if ([string]::IsNullOrWhiteSpace($ConnectionString)) {
        throw "No connection string. Set ConnectionStrings__DefaultConnection in $liveEnv or pass -ConnectionString."
    }
}

$target = Resolve-MigrationId -NameOrFile $Migration
if ($target) {
    Write-Host "==> Applying migrations up to $target" -ForegroundColor Cyan
    & $dotnet ef database update $target --project $infraProj --startup-project $apiProj --connection $ConnectionString
}
else {
    Write-Host "==> Applying all pending migrations" -ForegroundColor Cyan
    & $dotnet ef database update --project $infraProj --startup-project $apiProj --connection $ConnectionString
}

if ($LASTEXITCODE -ne 0) { throw "dotnet ef database update failed." }
Write-Host "Database update complete." -ForegroundColor Green
