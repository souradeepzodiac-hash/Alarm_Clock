@echo off
setlocal
cd /d "%~dp0"

echo ==> Restoring packages...
dotnet restore AlarmClock.sln
if errorlevel 1 exit /b 1

echo ==> Publishing self-contained single-file executable...
dotnet publish AlarmClock\AlarmClock.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o publish
if errorlevel 1 exit /b 1

echo.
echo Build complete.
echo Executable: %cd%\publish\AlarmClock.exe
echo You can copy AlarmClock.exe anywhere and run it (no install required).
endlocal
