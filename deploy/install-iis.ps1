#Requires -RunAsAdministrator
<#
.SYNOPSIS
  First-time install of iFarm Plus on IIS (front + API + database).

.DESCRIPTION
  Builds the frontend and backend, creates the IIS sites/app pools, grants
  NTFS permissions, applies EF migrations and runs smoke tests.
  For day-to-day updates use update-iis.ps1 instead.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File .\deploy\install-iis.ps1
#>
[CmdletBinding()]
param(
    [string]$SiteRoot = "C:\inetpub\ifarm",
    [string]$SiteName = "ifarm",
    [string]$SitePool = "ifarm-web",
    [string]$ApiPool = "ifarm-api",
    [int]$Port = 8088,
    [string]$Domain = "ifarmplus.ir",
    [string]$PublicOrigin = "http://185.81.97.154:8088",
    [string]$ConnectionString = "",
    [ValidateSet("Production", "Staging")]
    [string]$Environment = "Production",
    [switch]$SkipMigrate,
    [switch]$SkipSmokeTest
)

$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"

. (Join-Path $PSScriptRoot "dotNetHelpers.ps1")
$dotnet = Get-DotNetExe

function Write-Step([string]$Message) {
    Write-Host ""
    Write-Host "==> $Message" -ForegroundColor Cyan
}

Write-Host "iFarm Plus - first-time IIS install" -ForegroundColor Green
Write-Host "Repo: $(Split-Path -Parent $PSScriptRoot)"
Write-Host "Live: $SiteRoot"
Write-Host "Site: $SiteName  port $Port"

Assert-DotNetSdk8 -DotNetExe $dotnet
foreach ($cmd in @("node", "npm")) {
    if (-not (Get-Command $cmd -ErrorAction SilentlyContinue)) {
        throw "Required command '$cmd' not found. Install Node.js 24.x."
    }
}
if (-not (Test-Path "$env:ProgramFiles\IIS\Asp.Net Core Module\V2\aspnetcorev2.dll")) {
    throw "ASP.NET Core Hosting Bundle 8.x (ANCM V2) is missing."
}
if (-not (Test-Path "$env:SystemRoot\system32\inetsrv\rewrite.dll")) {
    throw "IIS URL Rewrite module is missing."
}

Import-Module WebAdministration -ErrorAction Stop

New-Item -ItemType Directory -Force -Path $SiteRoot,
    (Join-Path $SiteRoot "web"), (Join-Path $SiteRoot "api") | Out-Null

Write-Step "Building and publishing"
$publishArgs = @{
    OutRoot = $SiteRoot
    AspNetEnvironment = $Environment
    PublicOrigin = $PublicOrigin
    ForceEnv = $true
}
if ($ConnectionString) { $publishArgs.ConnectionString = $ConnectionString }
& (Join-Path $PSScriptRoot "publish-iis.ps1") @publishArgs
if ($LASTEXITCODE -ne 0) { throw "publish-iis.ps1 failed." }

$webPath = Join-Path $SiteRoot "web"
$apiPath = Join-Path $SiteRoot "api"
$uploads = Join-Path $apiPath "uploads"
$logs = Join-Path $apiPath "logs"
New-Item -ItemType Directory -Force -Path $uploads, $logs | Out-Null

Write-Step "Creating IIS app pools"
foreach ($pool in @($SitePool, $ApiPool)) {
    if (-not (Test-Path "IIS:\AppPools\$pool")) {
        New-WebAppPool -Name $pool | Out-Null
    }
    Set-ItemProperty "IIS:\AppPools\$pool" -Name managedRuntimeVersion -Value ""
    Set-ItemProperty "IIS:\AppPools\$pool" -Name managedPipelineMode -Value Integrated
    Set-ItemProperty "IIS:\AppPools\$pool" -Name startMode -Value "AlwaysRunning"
    if ((Get-WebAppPoolState -Name $pool).Value -ne "Started") { Start-WebAppPool -Name $pool }
}

Write-Step "Creating IIS sites"
if ($Port -eq 80 -and (Get-Website -Name "Default Web Site" -ErrorAction SilentlyContinue)) {
    if ((Get-Website -Name "Default Web Site").State -eq "Started") {
        Stop-Website -Name "Default Web Site"
    }
}
if (Get-Website -Name $SiteName -ErrorAction SilentlyContinue) {
    Remove-Website -Name $SiteName
}
New-Website -Name $SiteName -PhysicalPath $webPath -ApplicationPool $SitePool -Port $Port -Force | Out-Null

if (Get-Website -Name "$SiteName-api" -ErrorAction SilentlyContinue) {
    Remove-Website -Name "$SiteName-api"
}
New-Website -Name "$SiteName-api" -PhysicalPath $apiPath -ApplicationPool $ApiPool -Port 7000 -IPAddress "127.0.0.1" -Force | Out-Null

if ($Domain) {
    foreach ($hostName in @($Domain, "www.$Domain")) {
        if (-not (Get-WebBinding -Name $SiteName -Protocol http -Port 80 -HostHeader $hostName -ErrorAction SilentlyContinue)) {
            New-WebBinding -Name $SiteName -Protocol http -Port 80 -HostHeader $hostName | Out-Null
        }
    }
}

Write-Step "Granting NTFS permissions"
$webUser = "IIS AppPool\$SitePool"
$apiUser = "IIS AppPool\$ApiPool"
icacls $webPath /grant "${webUser}:(OI)(CI)RX" /T /Q | Out-Null
icacls $apiPath /grant "${apiUser}:(OI)(CI)RX" /T /Q | Out-Null
icacls $uploads /grant "${apiUser}:(OI)(CI)M" /T /Q | Out-Null
icacls $logs /grant "${apiUser}:(OI)(CI)M" /T /Q | Out-Null

if (-not $SkipMigrate) {
    Write-Step "Applying EF Core migrations"
    & (Join-Path $PSScriptRoot "migrate-db.ps1") -SiteRoot $SiteRoot
    if ($LASTEXITCODE -ne 0) { throw "migrate-db.ps1 failed." }
}

Start-Website -Name $SiteName
Start-Website -Name "$SiteName-api"

if (-not $SkipSmokeTest) {
    Write-Step "Smoke tests"
    Start-Sleep -Seconds 4
    $base = "http://localhost:$Port"
    foreach ($path in @("/health", "/", "/api/auth/roles")) {
        try {
            $r = Invoke-WebRequest ($base + $path) -UseBasicParsing -TimeoutSec 45
            Write-Host ("  OK  {0}  {1}" -f $r.StatusCode, $path) -ForegroundColor Green
        }
        catch {
            Write-Host ("  FAIL  {0}  {1}" -f $path, $_.Exception.Message) -ForegroundColor Yellow
        }
    }
}

Write-Host ""
Write-Host "Install complete." -ForegroundColor Green
Write-Host "  Site: http://localhost:$Port" -ForegroundColor Green
Write-Host "  API : http://127.0.0.1:7000/health" -ForegroundColor Green
