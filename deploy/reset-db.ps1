<#
  ============================================================================
  reset-db.ps1 — حذف کامل دیتابیس و ساخت مجدد از صفر + دادهٔ نمونه
  ============================================================================

  ⚠️  هشدار: این اسکریپت volume دیتابیس را حذف می‌کند. همهٔ کاربران، محتوا،
      سفارش‌ها و آپلودهای ثبت‌شده در دیتابیس از بین می‌روند و دادهٔ نمونه
      جایش می‌آید. فقط روی سرور تست/دمو اجرا شود، هرگز روی دیتابیس واقعی.

  چه کار می‌کند:
    1) docker compose down -v           حذف کانتینرها و volume دیتابیس
    2) docker compose up -d sqlserver   دیتابیس خالی؛ انتظار تا healthy
    3) docker compose up -d --build api با MIGRATE_ON_STARTUP=true
                                        اجرای هر ۲۴ مهاجرت از صفر
    4) کانتینر یک‌بارمصرف ifarm-seed  با ASPNETCORE_ENVIRONMENT=Staging و
       Database__SeedOnStartup=true     ریختن دادهٔ نمونه، سپس توقف و حذف
    5) docker compose up -d --build     بالا آمدن نهایی (Production، Seed خاموش)

  استفاده:
    .\deploy\reset-db.ps1 -DryRun   فقط نمایش دستورها؛ هیچ تغییری اعمال نمی‌شود
    .\deploy\reset-db.ps1           اجرای واقعی؛ باید عبارت RESET تایپ شود

  پیش‌نیاز: deploy/.env (از .env.example کپی شود) و Docker Desktop روشن.
  راهنمای کامل: backend/docs/DB-MIGRATIONS.md — بخش ۹
#>
[CmdletBinding()]
param(
  [switch]$DryRun,
  [string]$AdminEmail = 'admin@example.com',
  [string]$AdminPassword = 'Admin@12345',
  [int]$SeedTimeoutSeconds = 300
)

$ErrorActionPreference = 'Stop'

$deployDir   = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $deployDir

$composeFile  = 'docker-compose.yml'
$seedContainer = 'ifarm-seed'

function Invoke-Docker {
  param(
    [string[]]$Arguments,
    [switch]$AllowFail
  )

  Write-Host ('  docker ' + ($Arguments -join ' ')) -ForegroundColor DarkGray
  if ($DryRun) { return }

  & docker @Arguments
  if (-not $AllowFail -and $LASTEXITCODE -ne 0) {
    throw "دستور docker با کد $LASTEXITCODE شکست خورد: docker $($Arguments -join ' ')"
  }
}

function Wait-LogMarker {
  param(
    [scriptblock]$ReadLogs,
    [string]$Marker,
    [string]$FailPattern,
    [int]$TimeoutSeconds,
    [string]$What
  )

  $deadline = (Get-Date).AddSeconds($TimeoutSeconds)

  while ((Get-Date) -lt $deadline) {
    $logs = & $ReadLogs

    # نشانه‌های خطای کشنده در Serilog (سطح FTL) یا متن Fatal
    if ($FailPattern -and $logs -match $FailPattern) {
      Write-Host $logs -ForegroundColor DarkYellow
      throw "لاگ $What خطای کشنده دارد؛ جزئیات در خروجی بالا."
    }

    if ($logs -match $Marker) { return }
    Start-Sleep -Seconds 3
  }

  Write-Host (& $ReadLogs) -ForegroundColor DarkYellow
  throw "$What در $TimeoutSeconds ثانیه آماده نشد (نشانه: $Marker)."
}

# ---------------------------------------------------------------------------
# پیش‌بررسی‌ها
# ---------------------------------------------------------------------------
if (-not (Test-Path $composeFile)) {
  throw "docker-compose.yml در $deployDir پیدا نشد."
}

if (-not (Test-Path '.env')) {
  throw "فایل deploy/.env موجود نیست. اول این را اجرا کنید: Copy-Item .env.example .env و رمزها را پر کنید."
}

if (-not $DryRun) {
  if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw 'docker در PATH نیست (Docker Desktop روشن است؟).'
  }

  & docker compose version | Out-Null
  if ($LASTEXITCODE -ne 0) {
    throw 'docker compose v2 لازم است.'
  }
}

Write-Host ''
Write-Host '  ============================================================' -ForegroundColor Yellow
Write-Host '   ریست کامل دیتابیس — همهٔ دادهٔ فعلی حذف می‌شود' -ForegroundColor Yellow
Write-Host '   فقط سرور تست/دمو. روی دیتابیس واقعی اجرا نکنید.' -ForegroundColor Yellow
Write-Host '  ============================================================' -ForegroundColor Yellow
Write-Host ''

if ($DryRun) {
  Write-Host '  حالت -DryRun: فقط دستورها نمایش داده می‌شوند.' -ForegroundColor Cyan
} else {
  $answer = Read-Host '  برای تأیید، عبارت RESET را تایپ کنید'
  if ($answer -cne 'RESET') {
    Write-Host '  لغو شد؛ هیچ تغییری اعمال نشد.' -ForegroundColor Yellow
    exit 1
  }
}

# ---------------------------------------------------------------------------
# ۱) حذف کانتینرها و volume دیتابیس
# ---------------------------------------------------------------------------
Write-Host ''
Write-Host '[1/5] حذف کانتینرها و volume دیتابیس' -ForegroundColor Cyan
Invoke-Docker -Arguments @('compose', '-f', $composeFile, 'down', '-v', '--remove-orphans')

# ---------------------------------------------------------------------------
# ۲) SQL Server خالی
# ---------------------------------------------------------------------------
Write-Host ''
Write-Host '[2/5] بالا آوردن SQL Server' -ForegroundColor Cyan
$env:MIGRATE_ON_STARTUP = 'true'
$env:SEED_ON_STARTUP    = 'false'
Invoke-Docker -Arguments @('compose', '-f', $composeFile, 'up', '-d', 'sqlserver')

if (-not $DryRun) {
  $sqlId = (& docker compose -f $composeFile ps -q sqlserver | Out-String).Trim()
  if (-not $sqlId) { throw 'کانتینر sqlserver بالا نیامد.' }

  Write-Host '  انتظار برای healthy شدن SQL Server...'
  $status   = 'starting'
  $deadline = (Get-Date).AddSeconds(180)
  while ((Get-Date) -lt $deadline) {
    $status = (& docker inspect --format '{{.State.Health.Status}}' $sqlId | Out-String).Trim()
    if ($status -eq 'healthy') { break }
    Start-Sleep -Seconds 3
  }

  if ($status -ne 'healthy') {
    throw "SQL Server در زمان مقرر healthy نشد (وضعیت: $status)."
  }
}

# ---------------------------------------------------------------------------
# ۳) مهاجرت خودکار با بالا آوردن API
# ---------------------------------------------------------------------------
Write-Host ''
Write-Host '[3/5] اجرای مهاجرت‌ها از صفر (MIGRATE_ON_STARTUP=true)' -ForegroundColor Cyan
Invoke-Docker -Arguments @('compose', '-f', $composeFile, 'up', '-d', '--build', 'api')

if (-not $DryRun) {
  Wait-LogMarker -What 'API (مهاجرت)' -TimeoutSeconds 240 \
    -ReadLogs { (& docker compose -f $composeFile logs --no-log-prefix api 2>&1 | Out-String) } \
    -Marker 'Now listening on' -FailPattern '(\bFTL\b|Fatal)'
}

# ---------------------------------------------------------------------------
# ۴) دادهٔ نمونه — کانتینر یک‌بارمصرف با محیط Staging
#    (Seed در Production عمداً بلاک است؛ پایین را ببینید)
# ---------------------------------------------------------------------------
Write-Host ''
Write-Host '[4/5] ریختن دادهٔ نمونه' -ForegroundColor Cyan
Invoke-Docker -Arguments @(
  'compose', '-f', $composeFile, 'run', '-d', '--no-deps', '--name', $seedContainer,
  '-e', 'ASPNETCORE_ENVIRONMENT=Staging',
  '-e', 'Database__MigrateOnStartup=false',
  '-e', 'Database__SeedOnStartup=true',
  '-e', 'Database__AllowSeedOutsideDevelopment=true',
  '-e', "Seed__AdminEmail=$AdminEmail",
  '-e', "Seed__AdminPassword=$AdminPassword",
  'api'
)

if (-not $DryRun) {
  Wait-LogMarker -What 'کانتینر Seed' -TimeoutSeconds $SeedTimeoutSeconds \
    -ReadLogs { (& docker logs $seedContainer 2>&1 | Out-String) } \
    -Marker 'Now listening on' -FailPattern '(\bFTL\b|Fatal)'

  # Seed تمام شده (برنامه بعد از Seed به سراغ وب‌سرور رفته) → کانتینر موقت بسته شود
  Invoke-Docker -Arguments @('stop', $seedContainer) -AllowFail
  Invoke-Docker -Arguments @('rm', '-f', $seedContainer) -AllowFail
}

# ---------------------------------------------------------------------------
# ۵) بالا آمدن نهایی با تنظیمات عادی
# ---------------------------------------------------------------------------
Write-Host ''
Write-Host '[5/5] بالا آوردن نهایی (Production، Seed خاموش)' -ForegroundColor Cyan
$env:SEED_ON_STARTUP = 'false'
Invoke-Docker -Arguments @('compose', '-f', $composeFile, 'up', '-d', '--build')

if (-not $DryRun) {
  Wait-LogMarker -What 'API' -TimeoutSeconds 240 \
    -ReadLogs { (& docker compose -f $composeFile logs --no-log-prefix api 2>&1 | Out-String) } \
    -Marker 'Now listening on' -FailPattern '(\bFTL\b|Fatal)'
}

# ---------------------------------------------------------------------------
# خلاصه
# ---------------------------------------------------------------------------
$webPort = '8088'
$portLine = Get-Content '.env' | Where-Object { $_ -match '^\s*WEB_PORT\s*=' } | Select-Object -First 1
if ($portLine -and $portLine -match '=\s*(\d+)') { $webPort = $matches[1] }

Write-Host ''
if ($DryRun) {
  Write-Host ' اجرا نشد (DryRun). برای اجرای واقعی همین دستور را بدون -DryRun بزنید.' -ForegroundColor Cyan
} else {
  Write-Host ' تمام شد.' -ForegroundColor Green
  Write-Host "   سایت:      http://localhost:$webPort"
  Write-Host "   سلامت:     http://localhost:$webPort/health"
  Write-Host "   مدیر:      $AdminEmail"
  Write-Host "   رمز:       $AdminPassword"
  Write-Host ''
  Write-Host '   چک تاریخچهٔ مهاجرت (انتظار: ۲۴ ردیف و وجود A18/A19):' -ForegroundColor Gray
  Write-Host '     sqlcmd -S localhost,1433 -U sa -P <رمز> -C -d ClinicDb -Q "SELECT MigrationId FROM __EFMigrationsHistory ORDER BY MigrationId"' -ForegroundColor Gray
}
Write-Host ''