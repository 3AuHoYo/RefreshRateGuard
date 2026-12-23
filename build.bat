@echo off
setlocal

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
)
if not exist "%CSC%" (
    echo [ERROR] .NET Framework 4.x compiler ^(csc.exe^) not found.
    exit /b 1
)

echo Compiling RefreshRateGuard.exe ...
"%CSC%" /nologo /target:winexe /optimize+ /codepage:65001 ^
    /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
    /out:"%~dp0RefreshRateGuard.exe" "%~dp0src\RefreshRateGuard.cs"

if errorlevel 1 (
    echo [ERROR] Compilation failed.
    exit /b 1
)

echo [OK] Built successfully: "%~dp0RefreshRateGuard.exe"
exit /b 0
