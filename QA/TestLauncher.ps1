$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$launcher = Join-Path $root 'Play CubeRift.cmd'
$expected = [IO.Path]::GetFullPath((Join-Path $root 'Builds\Windows\CubeRift.exe'))
$before = @(Get-Process CubeRift -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Id)
$launched = @()
try {
    & $launcher
    Start-Sleep -Seconds 5
    $launched = @(Get-Process CubeRift -ErrorAction SilentlyContinue | Where-Object { $before -notcontains $_.Id })
    if ($launched.Count -eq 0) { throw 'Launcher did not start CubeRift.' }
    foreach ($process in $launched) {
        if ([IO.Path]::GetFullPath($process.Path) -ne $expected) { throw "Unexpected executable: $($process.Path)" }
        Write-Output "LAUNCHER OK pid=$($process.Id) title=$($process.MainWindowTitle) path=$($process.Path)"
    }
}
finally {
    foreach ($process in $launched) { Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue }
}
