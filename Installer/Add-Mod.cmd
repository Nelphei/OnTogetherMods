@echo off
rem Installs On-Together mods from Thunderstore links, straight into the game folder (no mod manager).
rem   Add-Mod https://thunderstore.io/c/on-together/p/Awe/Dawn/
rem   Add-Mod -List      Add-Mod -Update      Add-Mod -Remove Awe-Dawn      Add-Mod Awe-Dawn -LookOnly
rem Double-click it to be asked for the links. Needs Add-Mod.ps1 beside it.
setlocal
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Add-Mod.ps1" %*
set "CODE=%ERRORLEVEL%"
if "%~1"=="" echo.
if "%~1"=="" pause
exit /b %CODE%
