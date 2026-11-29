@echo off
chcp 65001 >nul
setlocal
title Windscribe Reset

powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0WindscribeReset.ps1" %*
set "RC=%ERRORLEVEL%"

if not "%RC%"=="0" (
    echo Failed with exit code %RC%.
    pause
)
exit /b %RC%
