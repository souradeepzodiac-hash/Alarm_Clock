# Non-interactive build, install to Desktop, open Alarm Clock
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

$src = 'C:\Users\KIIT0001\AlarmClock'
$proj = 'C:\Users\KIIT0001\AlarmClock\AlarmClock\AlarmClock.csproj'
$desktop = 'C:\Users\KIIT0001\OneDrive\Desktop'
if (-not (Test-Path $desktop)) { $desktop = [Environment]::GetFolderPath('Desktop') }
$install = Join-Path $desktop 'AlarmClock'
$publish = 'C:\Users\KIIT0001\AlarmClock\publish'
$localDotnetDir = Join-Path $env:LOCALAPPDATA 'Microsoft\dotnet'
$localDotnet = Join-Path $localDotnetDir 'dotnet.exe'
$progDotnet = 'C:\Program Files\dotnet\dotnet.exe'
$log = Join-Path $src 'install-and-open-log.txt'

function Log($msg) {
    $line = "[{0}] {1}" -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $msg
    Add-Content -Path $log -Value $line -Encoding UTF8
    Write-Host $line
}

try {
    Set-Content -Path $log -Value "=== Alarm Clock install start ===" -Encoding UTF8
    Log "Desktop=$desktop"
    Log "Install=$install"
    Log "Publish=$publish"

    $dotnet = $null
    if (Test-Path $localDotnet) { $dotnet = $localDotnet }
    elseif (Test-Path $progDotnet) { $dotnet = $progDotnet }
    else {
        $w = Get-Command dotnet -ErrorAction SilentlyContinue
        if ($w) { $dotnet = $w.Source }
    }

    # SDK 8+ can build net8.0-windows (SDK 10 downloads 8.x targeting packs from NuGet)
    $hasUsableSdk = $false
    if ($dotnet) {
        Log "Using candidate: $dotnet"
        $sdks = & $dotnet --list-sdks 2>&1 | Out-String
        Log "SDKs:`n$sdks"
        if ($sdks -match '(?m)^\s*(8|9|10)\.') { $hasUsableSdk = $true }
    } else {
        Log "No dotnet.exe found initially"
    }

    if (-not $hasUsableSdk) {
        Log "Installing .NET 8 SDK via install-dotnet8-sdk.ps1..."
        $sdkScript = Join-Path $src 'install-dotnet8-sdk.ps1'
        if (-not (Test-Path $sdkScript)) { throw "Missing $sdkScript" }
        & $sdkScript
        if ($LASTEXITCODE -ne 0) {
            throw 'SDK install failed. Install manually from https://dotnet.microsoft.com/download/dotnet/8.0 then re-run.'
        }
        # Refresh candidates after install
        if (Test-Path $localDotnet) { $dotnet = $localDotnet }
        elseif (Test-Path $progDotnet) { $dotnet = $progDotnet }
        else {
            $w = Get-Command dotnet -ErrorAction SilentlyContinue
            if ($w) { $dotnet = $w.Source }
        }
        if (-not $dotnet) { throw 'dotnet.exe not found after SDK install' }
        $env:PATH = "$localDotnetDir;C:\Program Files\dotnet;$env:PATH"
        $sdks = & $dotnet --list-sdks 2>&1 | Out-String
        Log "After install SDKs:`n$sdks"
        if ($sdks -notmatch '(?m)^\s*(8|9|10)\.') { throw 'No usable SDK (8+) after install' }
    }

    Log "Publishing self-contained single-file..."
    & $dotnet publish $proj -c Release -r win-x64 --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -o $publish
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit $LASTEXITCODE" }

    $pubExe = Join-Path $publish 'AlarmClock.exe'
    if (-not (Test-Path $pubExe)) { throw "Published exe missing: $pubExe" }
    Log "Published: $pubExe"

    if (-not (Test-Path $install)) { New-Item -ItemType Directory -Path $install -Force | Out-Null }
    Copy-Item -Path (Join-Path $publish '*') -Destination $install -Recurse -Force
    $exe = Join-Path $install 'AlarmClock.exe'
    if (-not (Test-Path $exe)) { throw "Install copy failed: $exe missing" }
    Log "Installed: $exe"

    $lnk = Join-Path $desktop 'Alarm Clock.lnk'
    $ws = New-Object -ComObject WScript.Shell
    $sc = $ws.CreateShortcut($lnk)
    $sc.TargetPath = $exe
    $sc.WorkingDirectory = $install
    $sc.Description = 'Native Windows Alarm Clock'
    $sc.Save()
    Log "Shortcut: $lnk"

    $p = Start-Process -FilePath $exe -WorkingDirectory $install -PassThru
    Start-Sleep -Seconds 2
    $running = -not $p.HasExited
    Log "Process started Id=$($p.Id) Running=$running HasExited=$($p.HasExited)"
    Log "SUCCESS_EXE=$exe"
    Log "PROCESS_STARTED=$running"
    Log "PROCESS_ID=$($p.Id)"
    Log "=== done ==="
    exit 0
}
catch {
    Log "ERROR: $($_.Exception.Message)"
    Log $_.ScriptStackTrace
    exit 1
}
