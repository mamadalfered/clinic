#Requires -RunAsAdministrator
<#
.SYNOPSIS
  Update the live iFarm Plus IIS site after code changes.
  Preserves uploads, logs, .env and the live API web.config.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File .\deploy\update-iis.ps1

.EXAMPLE
  .\deploy\update-iis.ps1 -FrontendOnly

.EXAMPLE
  .\deploy\update-iis.ps1 -BackendOnly -SkipMigrate

.EXAMPLE
  .\deploy\update-iis.ps1 -MigrateOnly
#>
[CmdletBinding()]
param(
    [string]$SiteRoot = "C:\inetpub\ifarm",
    [string]$SiteName = "ifarm",
    [string]$SitePool = "ifarm-web",
    [string]$ApiPool = "ifarm-api",
    [int]$Port = 8088,
    [string]$PublicOrigin = "http://185.81.97.154:8088",
    [switch]$FrontendOnly,
    [switch]$BackendOnly,
    [switch]$MigrateOnly,
    [switch]$SkipPublish,
    [switch]$SkipMigrate,
    [switch]$SkipSmokeTest
)

$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"

. (Join-Path $PSScriptRoot "dotNetHelpers.ps1")
$dotnet = Get-DotNetExe

if (($FrontendOnly -and $BackendOnly) -or ($MigrateOnly -and ($FrontendOnly -or $BackendOnly))) {
    throw "Use only one of -FrontendOnly, -BackendOnly or -MigrateOnly."
}

function Write-Step([string]$Message) {
    Write-Host ""
    Write-Host "==> $Message" -ForegroundColor Cyan
}

function Wait-AppPoolStopped([string]$Name, [int]$TimeoutSec = 60) {
    $sw = [Diagnostics.Stopwatch]::StartNew()
    do {
        $state = (Get-WebAppPoolState -Name $Name).Value
        if ($state -eq "Stopped") { return }
        Start-Sleep -Milliseconds 500
    } while ($sw.Elapsed.TotalSeconds -lt $TimeoutSec)
    throw "App pool '$Name' did not stop in ${TimeoutSec}s (state=$state)."
}

function Get-EnvValue([string]$Path, [string]$Key) {
    if (-not (Test-Path $Path)) { return $null }
    $line = Get-Content $Path | Where-Object { $_ -match ("^" + [regex]::Escape($Key) + "=") } | Select-Object -First 1
    if (-not $line) { return $null }
    return ($line -replace ("^" + [regex]::Escape($Key) + "="), "").Trim()
}

function Invoke-Robocopy([string]$Source, [string]$Destination, [string[]]$Extra = @(), [switch]$NoMirror) {
    $mode = if ($NoMirror) { "/E" } else { "/MIR" }
    $rcArgs = @($Source, $Destination, $mode, "/NFL", "/NDL", "/NJH", "/NJS", "/nc", "/ns", "/np") + $Extra
    & robocopy @rcArgs | Out-Null
    $rc = $LASTEXITCODE
    if ($rc -ge 8) { throw "robocopy failed ($rc) from $Source to $Destination" }
}

$deployDir = $PSScriptRoot
$repoRoot = Split-Path -Parent $deployDir
$frontRoot = Join-Path $repoRoot "front"
$apiProj = Join-Path $repoRoot "backend\4.EndPoints\Clinic.API\Clinic.API.csproj"
$infraProj = Join-Path $repoRoot "backend\3.Infrastructure\Clinic.Infrastructure\Clinic.Infrastructure.csproj"
$publishScript = Join-Path $deployDir "publish-iis.ps1"
$stageRoot = Join-Path $deployDir "out"
$stageWeb = Join-Path $stageRoot "web"
$stageApi = Join-Path $stageRoot "api"
$liveWeb = Join-Path $SiteRoot "web"
$liveApi = Join-Path $SiteRoot "api"
$liveEnv = Join-Path $liveApi ".env"
$liveApiConfig = Join-Path $liveApi "web.config"
$liveWebConfig = Join-Path $deployDir "iis\web.config"

Write-Host "iFarm Plus - update live IIS site" -ForegroundColor Green
Write-Host "Repo: $repoRoot"
Write-Host "Live: $SiteRoot"

Import-Module WebAdministration -ErrorAction Stop
if (-not (Get-Website -Name $SiteName -ErrorAction SilentlyContinue)) {
    throw "IIS site '$SiteName' not found. Run deploy\install-iis.ps1 first."
}

if (-not $MigrateOnly) {
    if (-not $SkipPublish) {
        if ($FrontendOnly) {
            Write-Step "Building frontend"
            Push-Location $frontRoot
            $previousErrorAction = $ErrorActionPreference
            $ErrorActionPreference = "Continue"
            try {
                $depsReady = (Test-Path 'node_modules\vite\bin\vite.js') -and (Test-Path 'node_modules\.bin\vite.cmd')
                if (-not $depsReady) {
                    if (Test-Path 'package-lock.json') {
                        npm ci --offline --no-audit --no-fund
                        if ($LASTEXITCODE -ne 0) { npm ci --prefer-offline --no-audit --no-fund }
                    }
                    else { npm install --prefer-offline --no-audit --no-fund }
                    if ($LASTEXITCODE -ne 0) { throw "npm install/ci failed." }
                }
                npm run build
                if ($LASTEXITCODE -ne 0) { throw "npm run build failed." }
            }
            finally {
                $ErrorActionPreference = $previousErrorAction
                Pop-Location
            }
        }
        elseif ($BackendOnly) {
            Write-Step "Publishing backend"
            Assert-DotNetSdk8 -DotNetExe $dotnet
            if (Test-Path $stageApi) { Remove-Item $stageApi -Recurse -Force }
            New-Item -ItemType Directory -Force -Path $stageApi | Out-Null
            & $dotnet publish $apiProj -c Release -o $stageApi --nologo
            if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed." }
        }
        else {
            Write-Step "Full publish (frontend + backend)"
            if (Test-Path $stageRoot) { Remove-Item $stageRoot -Recurse -Force }
            & $publishScript -OutRoot $stageRoot -AspNetEnvironment Production -PublicOrigin $PublicOrigin
            if ($LASTEXITCODE -ne 0) { throw "publish-iis.ps1 failed ($LASTEXITCODE)." }
        }
    }
    else {
        Write-Host "Skipping publish (-SkipPublish): using existing $stageRoot" -ForegroundColor Yellow
    }

    # Back up live secrets/config before replacing files.
    $stamp = Get-Date -Format "yyyyMMdd-HHmmss"
    $envBackup = Join-Path $env:TEMP "ifarm-env-$stamp.bak"
    $apiConfigBackup = Join-Path $env:TEMP "ifarm-api-web-$stamp.config"
    if (Test-Path $liveEnv) { Copy-Item $liveEnv $envBackup -Force }
    if (Test-Path $liveApiConfig) { Copy-Item $liveApiConfig $apiConfigBackup -Force }

    if (-not $FrontendOnly) {
        Write-Step "Stopping app pool $ApiPool"
        if ((Get-WebAppPoolState -Name $ApiPool).Value -ne "Stopped") {
            Stop-WebAppPool -Name $ApiPool
            Wait-AppPoolStopped -Name $ApiPool
        }
    }

    if (-not $BackendOnly) {
        Write-Step "Copying frontend"
        $webSource = if ($FrontendOnly) { Join-Path $frontRoot "dist" } else { $stageWeb }
        if (-not (Test-Path (Join-Path $webSource "index.html"))) {
            throw "Frontend output missing at $webSource"
        }
        Invoke-Robocopy $webSource $liveWeb
        Copy-Item $liveWebConfig (Join-Path $liveWeb "web.config") -Force
    }

    if (-not $FrontendOnly) {
        Write-Step "Copying backend (preserving uploads/logs/.env/web.config)"
        if (-not (Test-Path (Join-Path $stageApi "Clinic.API.dll"))) {
            throw "Backend output missing at $stageApi"
        }
        Invoke-Robocopy $stageApi $liveApi @(
            "/XD", (Join-Path $liveApi "uploads"), (Join-Path $liveApi "logs"),
            "/XF", ".env", "web.config"
        ) -NoMirror

        New-Item -ItemType Directory -Force -Path (Join-Path $liveApi "uploads"),(Join-Path $liveApi "logs") | Out-Null
        if (-not (Test-Path $liveEnv)) {
            if (Test-Path $envBackup) { Copy-Item $envBackup $liveEnv -Force }
            else { throw "Live .env not found and no backup available. Create $liveEnv first." }
        }
        if (-not (Test-Path $liveApiConfig)) {
            Copy-Item (Join-Path $stageApi "web.config") $liveApiConfig -Force
            $cfg = [IO.File]::ReadAllText($liveApiConfig)
            $cfg = $cfg.Replace('value="Staging"', 'value="Production"')
            [IO.File]::WriteAllText($liveApiConfig, $cfg, [Text.UTF8Encoding]::new($false))
        }
        elseif (Test-Path $apiConfigBackup) {
            Copy-Item $apiConfigBackup $liveApiConfig -Force
        }

        $apiUser = "IIS AppPool\$ApiPool"
        icacls $liveApi /grant "${apiUser}:(OI)(CI)RX" /T /Q | Out-Null
        icacls (Join-Path $liveApi "uploads") /grant "${apiUser}:(OI)(CI)M" /T /Q | Out-Null
        icacls (Join-Path $liveApi "logs") /grant "${apiUser}:(OI)(CI)M" /T /Q | Out-Null
    }
}
else {
    Write-Host "MigrateOnly: skipping build/copy." -ForegroundColor Yellow
}

if (-not $SkipMigrate -and -not $FrontendOnly) {
    $migrateOnStartup = Get-EnvValue $liveEnv "Database__MigrateOnStartup"
    if (-not $MigrateOnly -and $migrateOnStartup -eq "true") {
        Write-Step "Migrations: API applies them at startup (Database__MigrateOnStartup=true)"
    }
    else {
        Write-Step "Applying EF Core migrations"
        $cs = Get-EnvValue $liveEnv "ConnectionStrings__DefaultConnection"
        if ([string]::IsNullOrWhiteSpace($cs)) {
            throw "ConnectionStrings__DefaultConnection not found in $liveEnv"
        }
        Assert-DotNetSdk8 -DotNetExe $dotnet
        Ensure-DotNetEf -DotNetExe $dotnet
        & $dotnet ef database update --project $infraProj --startup-project $apiProj --connection $cs
        if ($LASTEXITCODE -ne 0) { throw "dotnet ef database update failed." }
    }
}
else {
    Write-Host "Skipping migrations." -ForegroundColor Yellow
}

if (-not $MigrateOnly) {
    Write-Step "Starting IIS"
    if ((Get-WebAppPoolState -Name $ApiPool).Value -eq "Stopped") {
        Start-WebAppPool -Name $ApiPool
    }
    if ((Get-Website -Name $SiteName).State -ne "Started") {
        Start-Website -Name $SiteName
    }
    try { Restart-WebAppPool -Name $SitePool } catch { }
    Start-Sleep -Seconds 3
}

$base = "http://localhost:$Port"

if (-not $SkipSmokeTest) {
    Write-Step "Smoke tests"
    $healthOk = $false
    foreach ($path in @("/health", "/", "/api/auth/roles")) {
        try {
            $r = Invoke-WebRequest ($base + $path) -UseBasicParsing -TimeoutSec 45
            Write-Host ("  OK  {0}  {1}" -f $r.StatusCode, $path) -ForegroundColor Green
            if ($path -eq "/health") { $healthOk = $true }
        }
        catch {
            Write-Host ("  FAIL  {0}  {1}" -f $path, $_.Exception.Message) -ForegroundColor Yellow
        }
    }
    if (-not $healthOk) { throw "Smoke test failed: /health is not healthy." }
}

Write-Host ""
Write-Host "Update complete." -ForegroundColor Green
Write-Host "Site: $base" -ForegroundColor Green

# موفقیت صریح: برخی دستورهای بومی (robocopy) کد ۱ = «فایل کپی شد» برمی‌گردانند
# و نباید باعث شود PowerShell -File با exit code ۱ تمام شود.
$global:LASTEXITCODE = 0
exit 0
