# Shared helpers for the iFarm IIS deploy scripts (ASCII-only).
function Get-DotNetExe {
    $cmd = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($cmd -and $cmd.Source -and (Test-Path $cmd.Source)) {
        return $cmd.Source
    }

    $candidates = @(
        (Join-Path $env:ProgramFiles "dotnet\dotnet.exe"),
        (Join-Path ${env:ProgramFiles(x86)} "dotnet\dotnet.exe"),
        (Join-Path $env:LOCALAPPDATA "Microsoft\dotnet\dotnet.exe")
    )
    foreach ($path in $candidates) {
        if ($path -and (Test-Path $path)) {
            $dir = Split-Path -Parent $path
            if ($env:Path -notlike "*${dir}*") {
                $env:Path = "$dir;$env:Path"
            }
            return $path
        }
    }

    throw "dotnet was not found. Install .NET 8 SDK from https://dotnet.microsoft.com/download/dotnet/8.0"
}

function Assert-DotNetSdk8 {
    param([string]$DotNetExe)

    $sdks = & $DotNetExe --list-sdks 2>$null
    if (-not ($sdks | Where-Object { $_ -match '^8\.' })) {
        $runtimeHint = (& $DotNetExe --list-runtimes 2>$null) -join "; "
        throw ".NET 8 SDK is required (dotnet publish). Installed runtimes: $runtimeHint"
    }
}

function Ensure-DotNetEf {
    param([string]$DotNetExe)

    if (Get-Command dotnet-ef -ErrorAction SilentlyContinue) { return }
    Write-Host "Installing dotnet-ef 8.0.* ..."
    & $DotNetExe tool install --global dotnet-ef --version "8.0.*"
    if ($LASTEXITCODE -ne 0) { throw "dotnet tool install dotnet-ef failed." }
    $env:Path = "$env:USERPROFILE\.dotnet\tools;$env:Path"
}
