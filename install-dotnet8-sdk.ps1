# Robust .NET 8 SDK installer (user-local or machine-wide)
# Tries: winget → official installer EXE → dotnet-install.ps1
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12 -bor [Net.SecurityProtocolType]::Tls13

$log = Join-Path $PSScriptRoot 'install-and-open-log.txt'
function Log([string]$msg) {
    $line = "[{0}] {1}" -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $msg
    Add-Content -Path $log -Value $line -Encoding UTF8
    Write-Host $line
}

function Test-DotNet8Sdk {
    $candidates = @(
        (Join-Path $env:LOCALAPPDATA 'Microsoft\dotnet\dotnet.exe'),
        (Join-Path ${env:ProgramFiles} 'dotnet\dotnet.exe'),
        'dotnet'
    )
    foreach ($c in $candidates) {
        try {
            if ($c -ne 'dotnet' -and -not (Test-Path $c)) { continue }
            $sdks = & $c --list-sdks 2>$null | Out-String
            if ($sdks -match '(?m)^\s*8\.') {
                return @{ Ok = $true; DotNet = $c; Sdks = $sdks.Trim() }
            }
        } catch { }
    }
    return @{ Ok = $false }
}

try {
    Set-Content -Path $log -Value "=== .NET 8 SDK install ===" -Encoding UTF8
    Log "Starting .NET 8 SDK install helpers..."

    $check = Test-DotNet8Sdk
    if ($check.Ok) {
        Log "SDK 8 already present via $($check.DotNet)"
        Log $check.Sdks
        Write-Host ""
        Write-Host "SUCCESS: .NET 8 SDK is already installed." -ForegroundColor Green
        exit 0
    }

    $installed = $false

    # --- Method 1: winget ---
    $winget = Get-Command winget -ErrorAction SilentlyContinue
    if ($winget) {
        Log "Trying winget install Microsoft.DotNet.SDK.8 ..."
        try {
            & winget install --id Microsoft.DotNet.SDK.8 -e --accept-source-agreements --accept-package-agreements --disable-interactivity
            if ($LASTEXITCODE -eq 0) {
                $check = Test-DotNet8Sdk
                if ($check.Ok) {
                    Log "winget succeeded"
                    $installed = $true
                } else {
                    Log "winget exited 0 but SDK 8 not listed yet (PATH may need refresh)"
                }
            } else {
                Log "winget exit code: $LASTEXITCODE"
            }
        } catch {
            Log "winget failed: $($_.Exception.Message)"
        }
    } else {
        Log "winget not found"
    }

    # --- Method 2: Official Windows x64 SDK installer (aka.ms) ---
    if (-not $installed) {
        $installer = Join-Path $env:TEMP 'dotnet-sdk-8-win-x64.exe'
        $urls = @(
            'https://aka.ms/dotnet/8.0/dotnet-sdk-win-x64.exe',
            'https://builds.dotnet.microsoft.com/dotnet/Sdk/8.0.411/dotnet-sdk-8.0.411-win-x64.exe'
        )
        foreach ($url in $urls) {
            try {
                Log "Downloading SDK installer from $url"
                Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $installer -TimeoutSec 600
                if ((Test-Path $installer) -and ((Get-Item $installer).Length -gt 1MB)) {
                    Log "Downloaded $([math]::Round((Get-Item $installer).Length/1MB,1)) MB"
                    Log "Running installer (quiet, no restart)..."
                    $p = Start-Process -FilePath $installer -ArgumentList '/install','/quiet','/norestart' -Wait -PassThru
                    Log "Installer exit code: $($p.ExitCode)"
                    # 0 = success, 3010 = success reboot required
                    if ($p.ExitCode -in 0, 3010) {
                        $env:Path = [System.Environment]::GetEnvironmentVariable('Path','Machine') + ';' +
                                    [System.Environment]::GetEnvironmentVariable('Path','User')
                        Start-Sleep -Seconds 2
                        $check = Test-DotNet8Sdk
                        if ($check.Ok) {
                            Log "Official installer succeeded"
                            $installed = $true
                            break
                        }
                        Log "Installer finished but SDK not detected yet"
                    }
                } else {
                    Log "Download too small or missing"
                }
            } catch {
                Log "Download/install from $url failed: $($_.Exception.Message)"
            }
        }
    }

    # --- Method 3: Microsoft dotnet-install.ps1 (user-local, no admin) ---
    if (-not $installed) {
        try {
            $script = Join-Path $env:TEMP 'dotnet-install.ps1'
            $installUrls = @(
                'https://dot.net/v1/dotnet-install.ps1',
                'https://builds.dotnet.microsoft.com/dotnet/scripts/v1/dotnet-install.ps1'
            )
            $got = $false
            foreach ($u in $installUrls) {
                try {
                    Log "Fetching $u"
                    Invoke-WebRequest -UseBasicParsing -Uri $u -OutFile $script -TimeoutSec 120
                    $got = $true
                    break
                } catch {
                    Log "Fetch failed: $($_.Exception.Message)"
                }
            }
            if ($got) {
                $installDir = Join-Path $env:LOCALAPPDATA 'Microsoft\dotnet'
                Log "Running dotnet-install.ps1 Channel 8.0 → $installDir"
                & $script -Channel 8.0 -InstallDir $installDir
                $local = Join-Path $installDir 'dotnet.exe'
                if (Test-Path $local) {
                    $sdks = & $local --list-sdks 2>&1 | Out-String
                    Log "Local sdks:`n$sdks"
                    if ($sdks -match '(?m)^\s*8\.') {
                        $installed = $true
                        Log "dotnet-install.ps1 succeeded"
                    }
                }
            }
        } catch {
            Log "dotnet-install.ps1 failed: $($_.Exception.Message)"
        }
    }

    $final = Test-DotNet8Sdk
    if ($final.Ok -or $installed) {
        Log "SUCCESS"
        Write-Host ""
        Write-Host "SUCCESS: .NET 8 SDK installed." -ForegroundColor Green
        Write-Host "Close this window, then run: Install and Open Alarm Clock.bat" -ForegroundColor Cyan
        exit 0
    }

    Log "ALL METHODS FAILED"
    Write-Host ""
    Write-Host "Could not install the SDK automatically." -ForegroundColor Red
    Write-Host ""
    Write-Host "Do this manually (recommended):" -ForegroundColor Yellow
    Write-Host "  1. Open: https://dotnet.microsoft.com/download/dotnet/8.0"
    Write-Host "  2. Under SDK 8.0.x → Windows → x64 → Download Installer"
    Write-Host "  3. Run the installer, finish setup"
    Write-Host "  4. Close ALL terminals, then double-click:"
    Write-Host "       Install and Open Alarm Clock.bat  (on Desktop)"
    Write-Host ""
    Write-Host "Log: $log"
    # Open download page for the user
    try { Start-Process 'https://dotnet.microsoft.com/download/dotnet/8.0' } catch { }
    exit 1
} catch {
    Log "FATAL: $($_.Exception.Message)"
    Write-Host $_.Exception.Message -ForegroundColor Red
    try { Start-Process 'https://dotnet.microsoft.com/download/dotnet/8.0' } catch { }
    exit 1
}
