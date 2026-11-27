@echo off
setlocal
set "GAME=%~dp0Builds\Windows\CubeRift.exe"
if not exist "%GAME%" (
    echo CubeRift executable not found: "%GAME%"
    pause
    exit /b 1
)
start "" "%GAME%"
endlocal
