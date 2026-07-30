# Agent-safe build/open: uses Program Files\dotnet (SDK 10 / net10.0-windows)
# Prefer invoking via full path:
#   %SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe -File this.ps1
# Or use build-and-open-cmd.bat if powershell is not on PATH.
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

$src = 'C:\Users\KIIT0001\AlarmClock'
$proj = 'C:\Users\KIIT0001\AlarmClock\AlarmClock\AlarmClock.csproj'
$publish = 'C:\Users\KIIT0001\AlarmClock\publish'
$log = Join-Path $src 'install-and-open-log.txt'
$desktop = 'C:\Users\KIIT0001\OneDrive\Desktop'
if (-not (Test-Path $desktop)) { $desktop = [Environment]::GetFolderPath('Desktop') }
$install = Join-Path $desktop 'AlarmClock'

function Log([string]$msg) {
    $line = "[{0}] {1}" -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $msg
    Add-Content -Path $log -Value $line -Encoding UTF8
    Write-Host $line
}

try {
    Set-Content -Path $log -Value "=== Alarm Clock agent-build-now ===" -Encoding UTF8
    Log "Desktop=$desktop"
    Log "Install=$install"
    Log "Publish=$publish"

    $candidates = @(
        (Join-Path $env:LOCALAPPDATA 'Microsoft\dotnet\dotnet.exe'),
        'C:\Program Files\dotnet\dotnet.exe'
    )
    $dotnet = $null
    foreach ($c in $candidates) {
        if (Test-Path $c) { $dotnet = $c; break }
    }
    if (-not $dotnet) {
        $w = Get-Command dotnet -ErrorAction SilentlyContinue
        if ($w) { $dotnet = $w.Source }
    }
    if (-not $dotnet) { throw 'dotnet.exe not found' }

    Log "Using: $dotnet"
    $sdks = & $dotnet --list-sdks 2>&1 | Out-String
    Log "SDKs:`n$sdks"
    if ($sdks -notmatch '(?m)^\s*(8|9|10)\.') {
        throw "No usable SDK 8/9/10 listed. Output: $sdks"
    }

    Log "Publishing self-contained single-file..."
    & $dotnet publish $proj -c Release -r win-x64 --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -o $publish
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit $LASTEXITCODE" }

    $pubExe = Join-Path $publish 'AlarmClock.exe'
    if (-not (Test-Path $pubExe)) { throw "Published exe missing: $pubExe" }
    Log "Published: $pubExe size=$((Get-Item $pubExe).Length)"

    if (-not (Test-Path $install)) { New-Item -ItemType Directory -Path $install -Force | Out-Null }
    Copy-Item -Path (Join-Path $publish '*') -Destination $install -Recurse -Force
    $exe = Join-Path $install 'AlarmClock.exe'
    if (-not (Test-Path $exe)) { throw "Install copy failed: $exe missing" }
    Log "Installed: $exe"

    try {
        $lnk = Join-Path $desktop 'Alarm Clock.lnk'
        $ws = New-Object -ComObject WScript.Shell
        $sc = $ws.CreateShortcut($lnk)
        $sc.TargetPath = $exe
        $sc.WorkingDirectory = $install
        $sc.Description = 'Native Windows Alarm Clock'
        $sc.Save()
        Log "Shortcut: $lnk"
    } catch {
        Log "Shortcut warning: $($_.Exception.Message)"
    }

    $p = Start-Process -FilePath $exe -WorkingDirectory $install -PassThru
    Start-Sleep -Seconds 2
    $running = -not $p.HasExited
    Log "Process started Id=$($p.Id) Running=$running HasExited=$($p.HasExited)"
    Log "SUCCESS_EXE=$exe"
    Log "PROCESS_STARTED=$running"
    Log "PROCESS_ID=$($p.Id)"
    Log "=== done SUCCESS ==="
    exit 0
}
catch {
    Log "ERROR: $($_.Exception.Message)"
    Log $_.ScriptStackTrace
    Log "=== done FAILURE ==="
    exit 1
}
