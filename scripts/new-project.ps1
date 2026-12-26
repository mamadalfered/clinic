<#
.SYNOPSIS
    ساخت پروژهٔ تازه از این قالب؛ کپی + تغییر نام + جایگزینی نام در کد و مستندات.

.DESCRIPTION
    ⚠️ این اسکریپت فقط داخل پوشهٔ مقصد می‌نویسد. پوشهٔ مقصد نباید داخل خود
    قالب باشد (جلوگیری از بازگشت بی‌پایان) و نباید ریشهٔ قالب یا والد آن باشد.

.EXAMPLE
    ./scripts/new-project.ps1 -Name Warehouse -Destination K:\Projects\Warehouse

.EXAMPLE
    ./scripts/new-project.ps1 -Name Warehouse -InitGit
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true, Position = 0)]
    [ValidatePattern('^[A-Za-z][A-Za-z0-9]{1,49}$')]
    [string]$Name,

    [string]$Destination,

    [switch]$Force,

    [switch]$InitGit
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$Root = Split-Path -Parent $PSScriptRoot
$LowerName = $Name.Substring(0, 1).ToLowerInvariant() + $Name.Substring(1)

if (-not $Destination) {
    $Destination = Join-Path (Split-Path -Parent $Root) $Name
}

$Destination = [System.IO.Path]::GetFullPath($Destination)
$RootFull = [System.IO.Path]::GetFullPath($Root)
$separator = [System.IO.Path]::DirectorySeparatorChar

if ($Destination -eq $RootFull) {
    throw 'مقصد نمی‌تواند خودِ پوشهٔ قالب باشد.'
}

if ($Destination.StartsWith($RootFull + $separator, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "مقصد نباید داخل قالب باشد: $Destination"
}

if ($RootFull.StartsWith($Destination.TrimEnd($separator) + $separator, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw 'مقصد نمی‌تواند والدِ پوشهٔ قالب باشد.'
}

if (Test-Path -LiteralPath $Destination) {
    $existing = @(Get-ChildItem -LiteralPath $Destination -Force)
    if ($existing.Count -gt 0 -and -not $Force) {
        throw "مقصد خالی نیست: $Destination (برای نوشتن روی آن -Force بدهید.)"
    }
} else {
    New-Item -ItemType Directory -Path $Destination | Out-Null
}

Write-Host "قالب: $RootFull"
Write-Host "مقصد: $Destination"
Write-Host "نام پروژه: $Name (کلیدهای فرانت: $LowerName.*)"

# ---------------------------------------------------------------------------
# ۱) کپی فایل‌ها با حذف خروجی‌های بیلد، وابستگی‌ها و رازهای محلی
# ---------------------------------------------------------------------------
$ExcludedSegments = @(
    '.git', 'bin', 'obj', 'node_modules', 'dist', 'dist-ssr',
    'coverage', 'TestResults', '.vs', '.idea', '.vite', '.preview'
)

$SkippedFiles = @('.env', '.env.local', '.env.production.local', 'Thumbs.db', '.DS_Store')

$rootItem = Get-Item -LiteralPath $RootFull
$files = Get-ChildItem -LiteralPath $RootFull -Recurse -Force -File

$copied = 0

foreach ($file in $files) {
    $relative = $file.FullName.Substring($RootFull.Length).TrimStart($separator)
    $segments = $relative -split '[\\/]'

    if ($segments | Where-Object { $ExcludedSegments -contains $_ }) { continue }
    if ($SkippedFiles -contains $file.Name) { continue }

    # deploy/.env محلی است؛ نمونه‌ها می‌مانند.
    if ($relative -match '(^|[\\/])\.env$') { continue }

    $targetPath = Join-Path $Destination $relative
    $targetDirectory = Split-Path -Parent $targetPath

    if (-not (Test-Path -LiteralPath $targetDirectory)) {
        New-Item -ItemType Directory -Path $targetDirectory -Force | Out-Null
    }

    Copy-Item -LiteralPath $file.FullName -Destination $targetPath -Force
    $copied++
}

Write-Host "کپی شد: $copied فایل"

# ---------------------------------------------------------------------------
# ۲) تغییر نام پوشه‌ها (از عمیق‌ترین) و سپس فایل‌ها
# ---------------------------------------------------------------------------
$renamed = 0

# ⚠️ جایگزینی کور «Clinic» کافی نیست: واژه‌های عمومی مثل
# outputTemplate (Serilog)، MessageTemplate و grid-template-columns
# هم شامل «clinic» هستند و نباید تغییر کنند. فقط نشانهٔ برند را
# می‌گیریم: Clinic/clinic که قبلش حرف یا خط تیره نباشد.
$brandPattern = [regex]'(?<![A-Za-z])Clinic'
$lowerBrandPattern = [regex]'(?<![A-Za-z-])clinic'

$directories = Get-ChildItem -LiteralPath $Destination -Recurse -Force -Directory |
    Sort-Object { $_.FullName.Length } -Descending

foreach ($directory in $directories) {
    if ($brandPattern.IsMatch($directory.Name) -or $lowerBrandPattern.IsMatch($directory.Name)) {
        $newName = $brandPattern.Replace($directory.Name, $Name)
        $newName = $lowerBrandPattern.Replace($newName, $LowerName)
        if ($newName -ne $directory.Name) {
            Rename-Item -LiteralPath $directory.FullName -NewName $newName
            $renamed++
        }
    }
}

$renamedFiles = Get-ChildItem -LiteralPath $Destination -Recurse -Force -File

foreach ($file in $renamedFiles) {
    if ($brandPattern.IsMatch($file.Name) -or $lowerBrandPattern.IsMatch($file.Name)) {
        $newName = $brandPattern.Replace($file.Name, $Name)
        $newName = $lowerBrandPattern.Replace($newName, $LowerName)
        if ($newName -ne $file.Name) {
            Rename-Item -LiteralPath $file.FullName -NewName $newName
            $renamed++
        }
    }
}

Write-Host "تغییر نام: $renamed مورد"

# ---------------------------------------------------------------------------
# ۳) جایگزینی نام در محتوای فایل‌های متنی
# ---------------------------------------------------------------------------
$TextExtensions = @(
    '.cs', '.csproj', '.sln', '.props', '.targets', '.json', '.md', '.txt',
    '.js', '.jsx', '.mjs', '.cjs', '.css', '.html', '.ps1', '.sh',
    '.yml', '.yaml', '.conf', '.http', '.xml', '.editorconfig', '.gitignore',
    '.gitattributes', '.example', '.development', '.production', '.sql'
)

$TextFileNames = @('.gitignore', '.gitattributes', '.editorconfig', '.env.example')

$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
$utf8Bom = [System.Text.UTF8Encoding]::new($true)
$replacedFiles = 0
$replacedOccurrences = 0

$allFiles = Get-ChildItem -LiteralPath $Destination -Recurse -Force -File

foreach ($file in $allFiles) {
    $isText = $TextExtensions -contains $file.Extension -or $TextFileNames -contains $file.Name
    if (-not $isText) { continue }
    if ($file.Length -gt 5MB) { continue }

    $content = [System.IO.File]::ReadAllText($file.FullName)

    if ($content -notmatch 'Clinic|clinic') { continue }

    $before = $brandPattern.Matches($content).Count + $lowerBrandPattern.Matches($content).Count
    if ($before -eq 0) { continue }

    $updated = $brandPattern.Replace($content, $Name)
    $updated = $lowerBrandPattern.Replace($updated, $LowerName)

    # ⚠️ Windows PowerShell 5.1 فایل .ps1 بدون BOM را ANSI می‌خواند و متن
    # فارسی را خراب می‌کند؛ برای اسکریپت‌ها BOM لازم است.
    $encoding = if ($file.Extension -eq '.ps1') { $utf8Bom } else { $utf8NoBom }
    [System.IO.File]::WriteAllText($file.FullName, $updated, $encoding)

    $replacedFiles++
    $replacedOccurrences += $before
}

Write-Host "جایگزینی نام: $replacedFiles فایل، $replacedOccurrences مورد"

# ---------------------------------------------------------------------------
# ۴) بررسی نهایی — هیچ نام قالب نباید در نام فایل باقی بماند
# ---------------------------------------------------------------------------
$leftovers = @(Get-ChildItem -LiteralPath $Destination -Recurse -Force -File |
    Where-Object { $_.Name -cmatch '(?<![A-Za-z])Clinic|(?<![A-Za-z-])clinic' })

if ($leftovers.Count -gt 0) {
    Write-Warning "این فایل‌ها هنوز نام قالب دارند:"
    $leftovers | ForEach-Object { Write-Warning "  $($_.FullName)" }
}

# ---------------------------------------------------------------------------
# ۵) Git (اختیاری)
# ---------------------------------------------------------------------------
if ($InitGit) {
    if (Get-Command git -ErrorAction SilentlyContinue) {
        Push-Location $Destination
        try {
            git init | Out-Null
            git add . | Out-Null
            git commit -m "chore: bootstrap $Name from clinic" | Out-Null
            Write-Host 'مخزن Git ساخته شد.'
        } finally {
            Pop-Location
        }
    } else {
        Write-Warning 'git پیدا نشد؛ از ساخت مخزن صرف‌نظر شد.'
    }
}

# ---------------------------------------------------------------------------
# ۶) راهنمای قدم بعد
# ---------------------------------------------------------------------------
Write-Host ''
Write-Host '✔ پروژه ساخته شد. قدم‌های بعد:' -ForegroundColor Green
Write-Host "  1) cd `"$Destination`""
Write-Host '  2) backend: Copy-Item .env.example .env و پرکردن Jwt__Key'
Write-Host '  3) backend: dotnet restore; dotnet ef database update; dotnet run --project 4.EndPoints/*.API'
Write-Host '  4) front: npm install; npm run dev'
Write-Host '  5) npm run check && npm run smoke'
Write-Host '  6) دامنهٔ نمونه (Item) را با دامنهٔ واقعی جایگزین کنید — docs/NEW-PROJECT.md'
