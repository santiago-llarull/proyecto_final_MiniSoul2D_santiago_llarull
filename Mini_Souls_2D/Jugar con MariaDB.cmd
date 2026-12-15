@echo off
setlocal
cd /d "%~dp0"
"%~dp0Mini_Souls_2D.exe" --mariadb
if errorlevel 1 pause
