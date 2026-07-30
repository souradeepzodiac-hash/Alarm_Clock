@echo off
REM Pure CMD build + install + open (no PowerShell required)
setlocal EnableExtensions EnableDelayedExpansion
title Alarm Clock - Build (CMD)
cd /d "%~dp0"

set "LOG=%~dp0install-and-open-log.txt"
set "PROJ=%~dp0AlarmClock\AlarmClock.csproj"
set "ROOT=%~dp0"
set "DESKTOP=%USERPROFILE%\OneDrive\Desktop"
if not exist "%DESKTOP%" set "DESKTOP=%USERPROFILE%\Desktop"
if not exist "%DESKTOP%" set "DESKTOP=%SystemDrive%\Users\%USERNAME%\Desktop"
set "INSTALL=%DESKTOP%\AlarmClock"

echo === CMD build %DATE% %TIME% ===> "%LOG%"
echo Desktop=%DESKTOP%>> "%LOG%"
echo Install=%INSTALL%>> "%LOG%"

REM Prefer known dotnet locations (PATH may be empty/broken)
set "DOTNET="
if exist "%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe" set "DOTNET=%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe"
if not defined DOTNET if exist "%ProgramFiles%\dotnet\dotnet.exe" set "DOTNET=%ProgramFiles%\dotnet\dotnet.exe"
if not defined DOTNET if exist "%ProgramFiles(x86)%\dotnet\dotnet.exe" set "DOTNET=%ProgramFiles(x86)%\dotnet\dotnet.exe"
if not defined DOTNET if exist "C:\Program Files\dotnet\dotnet.exe" set "DOTNET=C:\Program Files\dotnet\dotnet.exe"

if not defined DOTNET (
  echo ERROR: dotnet.exe not found.>> "%LOG%"
  echo.
  echo ERROR: dotnet.exe not found.
  echo Install .NET SDK from https://dotnet.microsoft.com/download
  start "" "https://dotnet.microsoft.com/download"
  pause
  exit /b 1
)

echo Using: %DOTNET%
echo Using: %DOTNET%>> "%LOG%"
set "DOTNET_CLI_TELEMETRY_OPTOUT=1"
"%DOTNET%" --list-sdks
"%DOTNET%" --list-sdks >> "%LOG%" 2>&1

REM Create app logo (app.ico + app.png) before compile
set "PS=%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe"
if not exist "%PS%" set "PS=C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe"
if exist "%PS%" (
  echo.
  echo Creating app logo and icon...
  "%PS%" -NoProfile -ExecutionPolicy Bypass -File "%~dp0create-app-icon.ps1"
  if errorlevel 1 echo WARNING: icon script failed — building without custom logo>> "%LOG%"
) else (
  echo WARNING: PowerShell not found; skipping logo generation>> "%LOG%"
)

echo.
echo Closing any running Alarm Clock so files can be replaced...
taskkill /IM AlarmClock.exe /F >nul 2>&1
taskkill /IM AlarmClock.exe /F >nul 2>&1
timeout /t 2 /nobreak >nul

REM IMPORTANT: Do NOT delete Desktop install until the new build succeeds.
REM Only unlock intermediate publish folders if needed.
call :UnlockExe "%ROOT%publish\AlarmClock.exe"

REM Always publish to a unique folder so a locked "publish" path cannot break the build
set "STAMP=%DATE:~-4%%DATE:~4,2%%DATE:~7,2%_%TIME:~0,2%%TIME:~3,2%%TIME:~6,2%"
set "STAMP=%STAMP: =0%"
set "STAMP=%STAMP:/=%"
set "STAMP=%STAMP::=%"
set "PUBLISH=%ROOT%publish_out_%STAMP%"
echo Publish output: !PUBLISH!
echo Publish output: !PUBLISH!>> "%LOG%"

echo.
echo [1/3] Publishing standalone AlarmClock.exe ...
echo This may take 1-3 minutes the first time.
echo.
"%DOTNET%" publish "%PROJ%" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:PublishDir="!PUBLISH!\\" -o "!PUBLISH!"
if errorlevel 1 (
  echo BUILD_FAILED>> "%LOG%"
  echo.
  echo BUILD FAILED.
  echo Your previous Desktop app was NOT removed.
  echo If Access Denied: Exit Alarm Clock from tray, then retry.
  echo See log: %LOG%
  pause
  exit /b 1
)

if not exist "!PUBLISH!\AlarmClock.exe" (
  echo ERROR: !PUBLISH!\AlarmClock.exe missing after publish.>> "%LOG%"
  echo ERROR: AlarmClock.exe missing after publish. Desktop app left unchanged.
  pause
  exit /b 1
)

REM Keep a stable "publish" folder copy for convenience
if not exist "%ROOT%publish" mkdir "%ROOT%publish"
copy /Y "!PUBLISH!\AlarmClock.exe" "%ROOT%publish\AlarmClock.exe" >nul 2>&1

echo.
echo [2/3] Installing to Desktop ...
REM Re-use shared installer (safe swap, shortcut, never wipe on failure)
call "%ROOT%install-to-desktop.bat"
if errorlevel 1 (
  echo Install step failed; trying direct copy...
  if not exist "%INSTALL%" mkdir "%INSTALL%"
  copy /Y "!PUBLISH!\AlarmClock.exe" "%INSTALL%\AlarmClock.exe" >nul
  start "" "%INSTALL%\AlarmClock.exe"
)

echo SUCCESS_EXE=%INSTALL%\AlarmClock.exe>> "%LOG%"
echo PUBLISH_USED=!PUBLISH!>> "%LOG%"
echo.
echo SUCCESS - installed to Desktop\AlarmClock and opened.
echo.
timeout /t 3 >nul
exit /b 0


:UnlockExe
REM Try delete; if locked, rename aside so a new file can be written
if "%~1"=="" goto :eof
if not exist "%~1" goto :eof
del /F /Q "%~1" >nul 2>&1
if exist "%~1" (
  ren "%~1" "%~nx1.lock_%RANDOM%.old" >nul 2>&1
)
goto :eof
