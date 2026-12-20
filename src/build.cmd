@echo off
cd /d "%~dp0"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
"%CSC%" /nologo /codepage:65001 /optimize+ /target:winexe /win32icon:app.ico /out:BeyondHeadTracker.exe /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll Tracking.cs Device.cs Window.cs
if errorlevel 1 exit /b 1
"%CSC%" /nologo /codepage:65001 /optimize+ /out:Tests.exe Tracking.cs Tests.cs
if errorlevel 1 exit /b 1
Tests.exe
