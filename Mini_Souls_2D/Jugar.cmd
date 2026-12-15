@echo off
setlocal
cd /d "%~dp0"
"%~dp0Mini_Souls_2D.exe"
if errorlevel 1 pause
