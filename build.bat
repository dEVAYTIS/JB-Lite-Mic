@echo off
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
taskkill /im "JB-Lite Mic.exe" /f >nul 2>&1
taskkill /im JB-Lite-Mic.exe /f >nul 2>&1
timeout /t 1 >nul
"%CSC%" /nologo /target:winexe /codepage:65001 /win32icon:JB-Lite-Mic.ico /out:JB-Lite-Mic.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll JB-Lite-Mic.cs
if errorlevel 1 (pause & exit /b 1)
start "" JB-Lite-Mic.exe
