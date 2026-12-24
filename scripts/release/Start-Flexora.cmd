@echo off
setlocal
powershell.exe -NoProfile -File "%~dp0Start-Flexora.ps1" %*
if errorlevel 1 pause
