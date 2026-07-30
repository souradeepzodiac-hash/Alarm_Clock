@echo off
setlocal EnableExtensions
title Alarm Clock - Noninteractive Install
REM Pure CMD — no PowerShell required
call "%~dp0build-and-open-cmd.bat"
exit /b %ERRORLEVEL%
