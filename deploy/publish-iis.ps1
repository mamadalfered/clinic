<#
  ============================================================================
  publish-iis.ps1 — تولید خروجی استقرار برای سرور IIS
  ============================================================================
  خروجی:
    deploy/out/web   ریشهٔ سایت فرانت  (front/dist + web.config)
    deploy/out/api   ریشهٔ بک‌اند      (dotnet publish + .env)

  استفاده:
    .\deploy\publish-iis.ps1
    .\deploy\publish-iis.ps1 -ConnectionString 'Server=.\SQLEXPRESS;Database=ClinicDb;...'

  ⚠️ deploy/out در .gitignore است و فایل .env تولیدشده هرگز کامیت نمی‌شود.
  ⚠️ کلیدهای تصادفی هرگز چاپ نمی‌شوند؛ فقط مسیر فایل نوشته می‌شود.
  راهنمای کامل: docs/DEPLOYMENT.md — بخش «استقرار روی IIS»
#>
[CmdletBinding()]
param(
  [string]$OutRoot = '',
  [string]$ConnectionString = '',
  [string]$PublicOrigin = 'http://localhost:8088',
  [ValidateSet('Staging', 'Production')]
  [string]$AspNetEnvironment = 'Staging',
  [switch]$ForceEnv
)

# محیط IIS از web.config خوانده می‌شود (ASPNETCORE_ENVIRONMENT داخل .env اثر ندارد؛
# محیط پیش از خواندن config تعیین می‌شود).
# Staging: سرور تست کارفرما — seed مجاز است.
# Production: گارد ProductionConfigurationValidator باید رد شود → seed خاموش و CORS صریح.

$ErrorActionPreference = 'Stop'

$deployDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot  = Split-Path -Parent $deployDir
if (-not $OutRoot) { $OutRoot = Join-Path $deployDir 'out' }

function New-RandomKey {
  # RNGCryptoServiceProvider در PowerShell 5.1 (.NET Framework) در دسترس است؛
  # متد ایستای RandomNumberGenerator.GetBytes فقط در .NET 6+ هست.
  $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
  try {
    $bytes = New-Object byte[] 48
    $rng.GetBytes($bytes)
    [Convert]::ToBase64String($bytes)
  }
  finally {
    $rng.Dispose()
  }
}

# ---------------------------------------------------------------- 1) فرانت
Write-Host '[1/4] ساخت فرانت (npm run build با VITE_API_URL=/api)...'
$frontDir = Join-Path $repoRoot 'front'
Push-Location $frontDir
try {
  $env:VITE_API_URL = '/api'   # same-origin: همان پروکسی IIS
  # نصب مجدد وابستگی‌ها فقط وقتی لازم است که node_modules/ابزار vite ناقص باشد.
  # در به‌روزرسانی‌های روزمره، build از همان node_modules کار می‌کند و
  # npm ci هر بار چند دقیقه شبکه/دیسک می‌گیرد.
  $depsReady = (Test-Path 'node_modules\vite\bin\vite.js') -and (Test-Path 'node_modules\.bin\vite.cmd')
  if (-not $depsReady) {
    if (Test-Path 'package-lock.json') {
      npm ci --offline --no-audit --no-fund
      if ($LASTEXITCODE -ne 0) {
        Write-Host '      offline install failed; retrying from registry...'
        npm ci --prefer-offline --no-audit --no-fund
      }
    }
    else {
      npm install --prefer-offline --no-audit --no-fund
    }
    if ($LASTEXITCODE -ne 0) { throw 'نصب وابستگی‌های فرانت شکست خورد.' }
  }
  else {
    Write-Host '      node_modules موجود است؛ نصب مجدد انجام نشد.'
  }
  npm run build
  if ($LASTEXITCODE -ne 0) { throw 'build فرانت شکست خورد.' }
}
finally {
  Remove-Item Env:VITE_API_URL -ErrorAction SilentlyContinue
  Pop-Location
}

# ---------------------------------------------------------------- 2) بک‌اند
Write-Host '[2/4] انتشار بک‌اند (dotnet publish -c Release)...'
$apiOut = Join-Path $OutRoot 'api'
$apiProj = Join-Path $repoRoot 'backend/4.EndPoints/Clinic.API/Clinic.API.csproj'
dotnet publish $apiProj -c Release -o $apiOut --nologo
if ($LASTEXITCODE -ne 0) { throw 'publish بک‌اند شکست خورد.' }

# محیط اجرا در web.config سایت بک‌اند — IIS همین را اعمال می‌کند.
$apiConfigPath = Join-Path $apiOut 'web.config'
if (-not (Test-Path $apiConfigPath)) { throw 'web.config بک‌اند پیدا نشد.' }

$apiConfig = [System.IO.File]::ReadAllText($apiConfigPath)
$envBlock = '  <environmentVariables>' + "`r`n" +
            ('    <environmentVariable name="ASPNETCORE_ENVIRONMENT" value="' + $AspNetEnvironment + '" />') + "`r`n" +
            '  </environmentVariables>'

if ($apiConfig -match '</aspNetCore>') {
  $apiConfig = $apiConfig -replace '</aspNetCore>', ($envBlock + "`r`n  </aspNetCore>")
}
elseif ($apiConfig -match '<aspNetCore[^>]*/>') {
  $apiConfig = $apiConfig -replace '(<aspNetCore[^>]*?)\s*/>', ('$1>' + "`r`n" + $envBlock + "`r`n  </aspNetCore>")
}
else {
  throw 'عنصر aspNetCore در web.config پیدا نشد.'
}

# سقف آپلود IIS — پیش‌فرض ۳۰MB است ولی API تا ۱۳۰MB قبول می‌کند.
# (هم‌تراز Storage:MaxRequestBytes و FilesController.MaxUploadRequestBytes)
if ($apiConfig -notmatch '<requestFiltering') {
  $requestLimitBlock = '  <security>' + "`r`n" +
    '    <requestFiltering>' + "`r`n" +
    '      <requestLimits maxAllowedContentLength="136314880" />' + "`r`n" +
    '    </requestFiltering>' + "`r`n" +
    '  </security>'
  $apiConfig = $apiConfig -replace '</system.webServer>', ($requestLimitBlock + "`r`n  </system.webServer>")
}

[System.IO.File]::WriteAllText($apiConfigPath, $apiConfig, [System.Text.UTF8Encoding]::new($false))
Write-Host "      محیط سایت بک‌اند: $AspNetEnvironment (web.config)"

# ---------------------------------------------------------------- 3) وب
Write-Host '[3/4] آماده‌سازی ریشهٔ سایت فرانت...'
$webOut = Join-Path $OutRoot 'web'
if (Test-Path $webOut) { Remove-Item $webOut -Recurse -Force }
New-Item -ItemType Directory -Path $webOut -Force | Out-Null
Copy-Item (Join-Path $repoRoot 'front/dist/*') $webOut -Recurse
Copy-Item (Join-Path $deployDir 'iis/web.config') (Join-Path $webOut 'web.config')

# ------------------------------------------------- 4) .env بک‌اند (اختیاری)
Write-Host '[4/4] بررسی .env بک‌اند...'
$envFile = Join-Path $apiOut '.env'
if ((Test-Path $envFile) -and -not $ForceEnv) {
  Write-Host "      .env موجود است: $envFile (بدون تغییر؛ -ForceEnv برای بازنویسی)"
}
else {
  # تولید در محیط Production: seed باید خاموش باشد (گارد fail-fast).
  $seedEnabled = ($AspNetEnvironment -ne 'Production')

  $lines = @(
    '# ======================================================================',
    '#  تولیدشده توسط deploy/publish-iis.ps1 — در git نیاید.',
    '#  محیط اجرا (Staging/Production) در web.config سایت بک‌اند ست شده است.',
    '# ======================================================================',
    '',
    '# کلید امضای JWT — تصادفی (≥۳۲ الزام است)',
    # ⚠️ پرانتز لازم است: بدون آن، ویرگولِ بعدی به عبارت `+` می‌چسبد و
    #    کل بقیهٔ آرایه تبدیل به operand سمت راست می‌شود (اولویت operator).
    ('Jwt__Key=' + (New-RandomKey)),
    '',
    '# مهاجرت idempotent است؛ روشن بماند.',
    'Database__MigrateOnStartup=true',
    ('Database__SeedOnStartup=' + $(if ($seedEnabled) { 'true' } else { 'false' })),
    # گارد DbInitializer: بیرون از Development فقط با این اجازهٔ صریح seed می‌شود.
    $(if ($seedEnabled) { 'Database__AllowSeedOutsideDevelopment=true' } else { '# Database__AllowSeedOutsideDevelopment=false' }),
    '',
    '# نمایش کد OTP در صفحهٔ ورود — فقط سرور تست Staging (در Production هرگز).',
    ('Otp__ExposeCodeInResponse=' + $(if ($AspNetEnvironment -eq 'Staging') { 'true' } else { 'false' })),
    '',
    '# TLS روی IIS سایت فرانت است؛ ریدایرکت HTTPS در بک‌اند لازم نیست.',
    'Https__Redirect=false',
    '',
    '# CORS — پروکسی IIS هم‌مبدأ است، ولی در Production باید صریح باشد.',
    ('Cors__AllowedOrigins__0=' + $PublicOrigin),
    '',
    'Seed__AdminEmail=admin@example.com',
    'Seed__AdminPassword=Admin@12345',
    'Seed__AdminFullName=مدیر سامانه',
    '',
    '# تخمین مدت ویزیت با مدل زبانی (Qwen/DeepSeek سازگار با OpenAI).',
    '# خاموش = پیش‌فرض؛ با فعال‌سازی و کلید، AI به‌جای/کنار fallback غیر-AI.',
    'Ai__Enabled=false',
    '# Qwen: BaseUrl=https://dashscope.aliyuncs.com/compatible-mode/v1  Model=qwen-plus',
    '# DeepSeek: BaseUrl=https://api.deepseek.com/v1  Model=deepseek-chat',
    'Ai__Provider=deepseek',
    'Ai__BaseUrl=https://api.deepseek.com/v1',
    'Ai__ApiKey=',
    'Ai__Model=deepseek-chat',
    '',
    '# پیامک (ملی‌پیامک) — بدون کلید روی Noop/لاگ می‌ماند.',
    'Sms__Melipayamak__Enabled=false',
    'Sms__Melipayamak__Username=',
    'Sms__Melipayamak__Password=',
    'Sms__Melipayamak__LineNumber='
  )
  if ($ConnectionString) {
    $lines += ''
    $lines += 'ConnectionStrings__DefaultConnection=' + $ConnectionString
  }
  [System.IO.File]::WriteAllLines($envFile, $lines, [System.Text.UTF8Encoding]::new($false))
  Write-Host "      .env ساخته شد: $envFile"
}

# ---------------------------------------------------------------- خلاصه
Write-Host ''
Write-Host '==== خروجی استقرار آماده است ===='
Write-Host "  وب (ریشهٔ سایت فرانت): $webOut"
Write-Host "  API (ریشهٔ سایت بک‌اند): $apiOut"
Write-Host "  محیط بک‌اند: $AspNetEnvironment  |  آدرس عمومی: $PublicOrigin"
if ($AspNetEnvironment -eq 'Staging') {
  Write-Host ''
  Write-Host '  ℹ️ Staging = سرور تست؛ seed روشن است. برای بهره‌برداری واقعی:'
  Write-Host '     .\deploy\publish-iis.ps1 -AspNetEnvironment Production -PublicOrigin https://<دامنه> -ForceEnv'
}
if (-not $ConnectionString) {
  Write-Host ''
  Write-Host '  ⚠️ رشتهٔ اتصال دیتابیس داده نشد؛ قبل از اجرا در فایل زیر تنظیمش کن:'
  Write-Host "     $envFile"
}
Write-Host ''
Write-Host '  مراحل بعدی (روی سرور، با PowerShell مدیر):'
  Write-Host '    appcmd add site /name:clinic-api /bindings:http://127.0.0.1:7000 /physicalPath:"<مسیر>\out\api"'
  Write-Host '    appcmd add site /name:clinic     /bindings:http/*:8088:        /physicalPath:"<مسیر>\out\web"'
Write-Host '    appcmd set section:system.webServer/proxy/enabled:true'
Write-Host '  راهنمای کامل: docs/DEPLOYMENT.md — بخش «استقرار روی IIS»'
