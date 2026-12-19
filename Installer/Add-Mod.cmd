@echo off
rem Installs On-Together mods from Thunderstore links, straight into the game folder (no mod manager).
rem   Add-Mod https://thunderstore.io/c/on-together/p/Awe/Dawn/
rem   Add-Mod -List      Add-Mod -Update      Add-Mod -UpdateAll      Add-Mod -Remove Awe-Dawn      Add-Mod Awe-Dawn -LookOnly
rem Double-click it to be asked for the links.
rem Uses Add-Mod.ps1 from this folder, or the newest one from GitHub if it isn't here.
setlocal
set "LOCAL=%~dp0Add-Mod.ps1"
set "SCRIPT=%LOCAL%"
set "URL=https://raw.githubusercontent.com/Nelphei/OnTogetherMods/master/Installer/Add-Mod.ps1"
if not exist "%LOCAL%" set "SCRIPT=%TEMP%\OnTogether-Add-Mod.ps1"
if not exist "%LOCAL%" del "%SCRIPT%" 2>nul
if not exist "%LOCAL%" powershell -NoProfile -ExecutionPolicy Bypass -Command "[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12; (New-Object Net.WebClient).DownloadFile('%URL%', '%SCRIPT%')"
set "CODE=1"
if not exist "%SCRIPT%" echo Couldn't get Add-Mod.ps1 from GitHub. Check your internet connection and try again.
if exist "%SCRIPT%" powershell -NoProfile -ExecutionPolicy Bypass -File "%SCRIPT%" %*
if exist "%SCRIPT%" set "CODE=%ERRORLEVEL%"
if "%~1"=="" echo.
if "%~1"=="" pause
exit /b %CODE%
