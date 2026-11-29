@echo off
chcp 65001 >nul
echo Compiling WindscribeResetApp.exe (WPF)...
set "CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "WPF=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"

"%CSC%" /nologo /target:winexe /win32icon:"%~dp0app.ico" /resource:"%~dp0app.ico",app.ico /out:"%~dp0..\WindscribeResetApp.exe" ^
    /r:System.dll,System.Core.dll,System.ServiceProcess.dll,System.Xml.dll,System.Xaml.dll ^
    /r:"%WPF%\PresentationFramework.dll","%WPF%\PresentationCore.dll","%WPF%\WindowsBase.dll" ^
    "%~dp0WindscribeResetApp.cs"

if %ERRORLEVEL% EQU 0 (
    echo [OK] Compilation successful!
) else (
    echo [X] Compilation failed!
    exit /b 1
)
