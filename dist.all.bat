@echo off
powershell -ExecutionPolicy Bypass -File release.ps1
if errorlevel 1 exit /b %errorlevel%
powershell -ExecutionPolicy Bypass -File sign.ps1
if errorlevel 1 exit /b %errorlevel%
