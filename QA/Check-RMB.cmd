@echo off
setlocal
cd /d "%~dp0.."
set "GAME=%CD%\Builds\Windows\CubeRift.exe"
if not exist "%GAME%" (
    echo Extract the full CubeRift ZIP before running this check.
    pause
    exit /b 1
)
set "OUT=%TEMP%\CubeRift-RMB-%RANDOM%-%RANDOM%"
mkdir "%OUT%" || exit /b 1
echo Running a short muted test with an isolated profile...
start "" /wait "%GAME%" -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -runSeed 2357 -qaTrack Player -qaTimeout 25 -qaOut "%OUT%" -logFile "%OUT%\player.log" -qaSteps "wait 1; key Enter; wait .43; rmbcheck; quit"
if not exist "%OUT%\RMB.txt" (
    echo No result. Log file: "%OUT%\player.log"
    pause
    exit /b 1
)
echo Result saved to "%OUT%\RMB.txt"
type "%OUT%\RMB.txt"
pause
