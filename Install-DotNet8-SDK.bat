@echo off
title Install .NET 8 SDK for Alarm Clock
color 0B
cd /d "%~dp0"
echo.
echo  Installing .NET 8 SDK (required to build Alarm Clock)
echo  =====================================================
echo.
set "PS=%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe"
if not exist "%PS%" set "PS=C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe"
if not exist "%PS%" (
  echo PowerShell not found. Install .NET SDK manually:
  echo   https://dotnet.microsoft.com/download
  start "" "https://dotnet.microsoft.com/download"
  pause
  exit /b 1
)
"%PS%" -NoProfile -ExecutionPolicy Bypass -File "%~dp0install-dotnet8-sdk.ps1"
set ERR=%ERRORLEVEL%
echo.
if %ERR% neq 0 (
  echo SDK install did not complete. See install-and-open-log.txt
  echo Opening download page in your browser...
  start "" "https://dotnet.microsoft.com/download/dotnet/8.0"
  pause
  exit /b %ERR%
)
echo.
echo Next: double-click "Install and Open Alarm Clock.bat" on your Desktop
echo    or run: install-and-open-noninteractive.bat
echo.
pause
exit /b 0
