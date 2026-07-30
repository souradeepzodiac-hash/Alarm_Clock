# Build a standalone single-file AlarmClock.exe (self-contained, win-x64)
# Requires: .NET 8 SDK  https://dotnet.microsoft.com/download/dotnet/8.0

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root

Write-Host "==> Restoring packages..." -ForegroundColor Cyan
dotnet restore .\AlarmClock.sln

Write-Host "==> Publishing self-contained single-file executable..." -ForegroundColor Cyan
dotnet publish .\AlarmClock\AlarmClock.csproj `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -o .\publish

Write-Host ""
Write-Host "Build complete." -ForegroundColor Green
Write-Host "Executable: $root\publish\AlarmClock.exe"
Write-Host "You can copy AlarmClock.exe anywhere and run it (no install required)."
