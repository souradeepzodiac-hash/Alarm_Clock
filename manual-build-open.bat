@echo off
setlocal EnableExtensions EnableDelayedExpansion
cd /d "C:\Users\KIIT0001\AlarmClock"

set "LOG=C:\Users\KIIT0001\AlarmClock\install-and-open-log.txt"
set "PROJ=C:\Users\KIIT0001\AlarmClock\AlarmClock\AlarmClock.csproj"
set "OUT=C:\Users\KIIT0001\AlarmClock\publish_out_manual"
set "DESKTOP=C:\Users\KIIT0001\OneDrive\Desktop"
if not exist "%DESKTOP%" set "DESKTOP=C:\Users\KIIT0001\Desktop"
set "INSTALL=%DESKTOP%\AlarmClock"
set "DOTNET=C:\Program Files\dotnet\dotnet.exe"
set "PS=C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe"
set "TASKKILL=C:\Windows\System32\taskkill.exe"

echo === MANUAL BUILD %DATE% %TIME% ===> "%LOG%"
echo OUT=%OUT%>> "%LOG%"
echo INSTALL=%INSTALL%>> "%LOG%"

REM 1. Kill running app
"%TASKKILL%" /IM AlarmClock.exe /F >> "%LOG%" 2>&1
"%TASKKILL%" /IM AlarmClock.exe /F >> "%LOG%" 2>&1
timeout /t 2 /nobreak >nul

REM 2. Unlock locked files
if exist "C:\Users\KIIT0001\AlarmClock\publish\AlarmClock.exe" (
  ren "C:\Users\KIIT0001\AlarmClock\publish\AlarmClock.exe" "AlarmClock.exe.lock_%RANDOM%.old" >> "%LOG%" 2>&1
)
if exist "%INSTALL%\AlarmClock.exe" (
  ren "%INSTALL%\AlarmClock.exe" "AlarmClock.exe.lock_%RANDOM%.old" >> "%LOG%" 2>&1
)

REM 3. Generate icon
if exist "%PS%" (
  "%PS%" -NoProfile -ExecutionPolicy Bypass -File "C:\Users\KIIT0001\AlarmClock\create-app-icon.ps1" >> "%LOG%" 2>&1
)

REM 4. Publish to unique folder
if exist "%OUT%" rmdir /s /q "%OUT%" 2>nul
mkdir "%OUT%" 2>nul
echo Publishing...>> "%LOG%"
"%DOTNET%" publish "%PROJ%" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o "%OUT%" >> "%LOG%" 2>&1
if errorlevel 1 (
  echo BUILD_FAILED>> "%LOG%"
  exit /b 1
)
if not exist "%OUT%\AlarmClock.exe" (
  echo ERROR_EXE_MISSING>> "%LOG%"
  exit /b 1
)

REM 5. Copy to Desktop install
if not exist "%INSTALL%" mkdir "%INSTALL%"
xcopy /E /Y /I /Q "%OUT%\*" "%INSTALL%\" >> "%LOG%" 2>&1
if not exist "%INSTALL%\AlarmClock.exe" (
  copy /Y "%OUT%\AlarmClock.exe" "%INSTALL%\AlarmClock.exe" >> "%LOG%" 2>&1
)

REM 6. Start
C:\Windows\System32\cmd.exe /c start "" "%INSTALL%\AlarmClock.exe"
timeout /t 2 /nobreak >nul

REM Check if running
"%TASKKILL%" /IM AlarmClock.exe /FI "IMAGENAME eq AlarmClock.exe" 2>nul
tasklist /FI "IMAGENAME eq AlarmClock.exe" >> "%LOG%" 2>&1

echo SUCCESS_EXE=%INSTALL%\AlarmClock.exe>> "%LOG%"
echo PROCESS_STARTED=true>> "%LOG%"
echo PUBLISH_USED=%OUT%>> "%LOG%"
echo DONE %DATE% %TIME%>> "%LOG%"
exit /b 0
