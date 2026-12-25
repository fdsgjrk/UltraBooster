@echo off
chcp 65001 >nul
taskkill /f /im UltraBooster.exe >nul 2>&1
set "CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
"%CSC%" /target:winexe /win32icon:app.ico /out:UltraBooster.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Management.dll /utf8output Part1.cs Part2.cs
if %errorlevel% equ 0 echo [OK] UltraBooster.exe with UB icon created!
pause
