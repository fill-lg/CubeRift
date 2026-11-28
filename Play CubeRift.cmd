@echo off
setlocal
cd /d "%~dp0"
set "GAME=%~dp0Builds\Windows\CubeRift.exe"
if not exist "%GAME%" (
    echo CubeRift.exe was not found. Extract the entire ZIP before playing.
    pause
    exit /b 1
)
start "" "%GAME%"
endlocal
