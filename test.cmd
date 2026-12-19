@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe /main:Tests /platform:x64 /win32icon:DialFlip.ico /out:Tests.exe Editor.cs Tablet.cs Tests.cs
if errorlevel 1 exit /b 1
Tests.exe %*

