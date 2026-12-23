@echo off
rem Opens ITACHI. If it is already open, this brings its cockpit back.
cd /d "%~dp0"
if not exist "dist\v2\ItachiSpatial.exe" (echo ITACHI todavia no esta compilado. Ejecuta primero setup.ps1. & pause & exit /b 1)
tasklist /fi "imagename eq Itachi.exe" | find /i "Itachi.exe" >nul && "dist\app\itachi-cli.exe" quit >nul
start "" "dist\v2\ItachiSpatial.exe"
