@echo off
REM Permanent Desktop installer for Alarm Clock.
REM Safe: never deletes existing Desktop exe until a valid new file is ready.
setlocal EnableExtensions EnableDelayedExpansion
title Alarm Clock - Install to Desktop

set "SRC=C:\Users\KIIT0001\AlarmClock"
set "DESKTOP=%USERPROFILE%\OneDrive\Desktop"
if not exist "%DESKTOP%" set "DESKTOP=%USERPROFILE%\Desktop"
if not exist "%DESKTOP%" for /f "delims=" %%I in ('powershell -NoProfile -Command "[Environment]::GetFolderPath('Desktop')" 2^>nul') do set "DESKTOP=%%I"
set "INSTALL=%DESKTOP%\AlarmClock"
set "LOG=%SRC%\install-and-open-log.txt"
set "EXE_SRC="

echo === install-to-desktop %DATE% %TIME% ===>> "%LOG%"
echo Desktop=%DESKTOP%>> "%LOG%"

if not exist "%INSTALL%" mkdir "%INSTALL%"

REM 1) Prefer newest successful single-file publish_out_*
for /f "delims=" %%D in ('dir /b /ad /o-d "%SRC%\publish_out_*" 2^>nul') do (
  if exist "%SRC%\%%D\AlarmClock.exe" (
    set "EXE_SRC=%SRC%\%%D\AlarmClock.exe"
    goto :have_src
  )
)

REM 2) Stable publish folder
if exist "%SRC%\publish\AlarmClock.exe" (
  set "EXE_SRC=%SRC%\publish\AlarmClock.exe"
  goto :have_src
)

REM 3) Framework-dependent build (copy whole folder)
if exist "%SRC%\AlarmClock\bin\Release\net10.0-windows\win-x64\AlarmClock.exe" (
  echo Using bin\Release output (framework-dependent)...
  echo Using bin release>> "%LOG%"
  xcopy /E /Y /I /Q "%SRC%\AlarmClock\bin\Release\net10.0-windows\win-x64\*" "%INSTALL%\" >nul
  if exist "%INSTALL%\AlarmClock.exe" goto :shortcut
)

REM 4) Build if nothing found
echo No existing build found. Building...
call "%SRC%\build-and-open-cmd.bat"
exit /b %ERRORLEVEL%

:have_src
echo Source: !EXE_SRC!
echo Source: !EXE_SRC!>> "%LOG%"

REM Close running app (do not delete desktop first)
taskkill /IM AlarmClock.exe /F >nul 2>&1
timeout /t 1 /nobreak >nul

REM Write to temp name, then atomic-ish swap
copy /Y "!EXE_SRC!" "%INSTALL%\AlarmClock_new.exe" >nul
if not exist "%INSTALL%\AlarmClock_new.exe" (
  echo COPY_FAILED>> "%LOG%"
  echo Failed to copy to Desktop.
  pause
  exit /b 1
)

if exist "%INSTALL%\AlarmClock.exe" (
  ren "%INSTALL%\AlarmClock.exe" "AlarmClock_backup.exe" >nul 2>&1
)
ren "%INSTALL%\AlarmClock_new.exe" AlarmClock.exe >nul 2>&1
if not exist "%INSTALL%\AlarmClock.exe" (
  if exist "%INSTALL%\AlarmClock_backup.exe" ren "%INSTALL%\AlarmClock_backup.exe" AlarmClock.exe
  echo SWAP_FAILED>> "%LOG%"
  echo Install failed; previous app restored if available.
  pause
  exit /b 1
)

REM Keep one backup only if new works; remove zip clutter
if exist "%INSTALL%\AlarmClock_backup.exe" del /F /Q "%INSTALL%\AlarmClock_backup.exe" >nul 2>&1
if exist "%INSTALL%\AlarmClock.zip" del /F /Q "%INSTALL%\AlarmClock.zip" >nul 2>&1
del /F /Q "%INSTALL%\*.old" >nul 2>&1
del /F /Q "%INSTALL%\AlarmClock_prev_*.old" >nul 2>&1

:shortcut
REM Desktop shortcut
set "VBS=%TEMP%\ac_shortcut.vbs"
> "%VBS%" echo Set sh = CreateObject("WScript.Shell")
>>"%VBS%" echo Set sc = sh.CreateShortcut("%DESKTOP%\Alarm Clock.lnk")
>>"%VBS%" echo sc.TargetPath = "%INSTALL%\AlarmClock.exe"
>>"%VBS%" echo sc.WorkingDirectory = "%INSTALL%"
>>"%VBS%" echo sc.Description = "Native Windows Alarm Clock"
>>"%VBS%" echo sc.IconLocation = "%INSTALL%\AlarmClock.exe,0"
>>"%VBS%" echo sc.Save
cscript //nologo "%VBS%" >nul 2>&1
del "%VBS%" >nul 2>&1

echo INSTALLED=%INSTALL%\AlarmClock.exe>> "%LOG%"
echo.
echo Installed:
echo   %INSTALL%\AlarmClock.exe
echo Shortcut:
echo   %DESKTOP%\Alarm Clock.lnk
echo.
start "" "%INSTALL%\AlarmClock.exe"
echo PROCESS_STARTED=true>> "%LOG%"
timeout /t 2 >nul
exit /b 0
