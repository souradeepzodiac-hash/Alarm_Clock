@echo off
setlocal EnableExtensions
title Alarm Clock - Build Now
cd /d "%~dp0"

set "PS=%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe"
if not exist "%PS%" set "PS=%SystemRoot%\SysWOW64\WindowsPowerShell\v1.0\powershell.exe"
if not exist "%PS%" set "PS=C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe"

echo Running agent-build-now.ps1 ...
if exist "%PS%" (
  "%PS%" -NoProfile -ExecutionPolicy Bypass -File "%~dp0agent-build-now.ps1"
  set ERR=%ERRORLEVEL%
) else (
  echo PowerShell not found — using pure CMD build...
  call "%~dp0build-and-open-cmd.bat"
  set ERR=%ERRORLEVEL%
)

echo Exit code: %ERR%
echo See: %~dp0install-and-open-log.txt
if not "%ERR%"=="0" pause
exit /b %ERR%
