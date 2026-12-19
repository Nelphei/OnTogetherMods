@echo off
rem Updates every On-Together mod in the game folder from Thunderstore, each where it is: the ones
rem Add-Mod or a mod manager put there, and the ones put in by hand or unzipped from a download.
rem Mods Thunderstore doesn't have, or has only an older version of, stay as they are.
rem   Update-Mods            Update-Mods -LookOnly (look inside the updates, install nothing)
rem   Update-Mods -Yes       (don't ask before installing an update whose look turned something up)
rem Runs Add-Mod -UpdateAll: Add-Mod.ps1 from this folder, or the newest one from GitHub if it isn't here.
setlocal
set "LOCAL=%~dp0Add-Mod.ps1"
set "SCRIPT=%LOCAL%"
set "URL=https://raw.githubusercontent.com/Nelphei/OnTogetherMods/master/Installer/Add-Mod.ps1"
if not exist "%LOCAL%" set "SCRIPT=%TEMP%\OnTogether-Add-Mod.ps1"
if not exist "%LOCAL%" del "%SCRIPT%" 2>nul
if not exist "%LOCAL%" powershell -NoProfile -ExecutionPolicy Bypass -Command "[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12; (New-Object Net.WebClient).DownloadFile('%URL%', '%SCRIPT%')"
set "CODE=1"
if not exist "%SCRIPT%" echo Couldn't get Add-Mod.ps1 from GitHub. Check your internet connection and try again.
if exist "%SCRIPT%" powershell -NoProfile -ExecutionPolicy Bypass -File "%SCRIPT%" -UpdateAll %*
if exist "%SCRIPT%" set "CODE=%ERRORLEVEL%"
if "%~1"=="" echo.
if "%~1"=="" pause
exit /b %CODE%
