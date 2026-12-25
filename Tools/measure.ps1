# Builds a release Windows player of the Meadow scene, records frame times and prints the report.
# Usage, from the repository root:  powershell -ExecutionPolicy Bypass -File Tools\measure.ps1
param([string]$UnityPath)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$version = '6000.7.0f1'
if (-not $UnityPath) {
    $hubs = @("$env:ProgramFiles\Unity\Hub\Editor")
    $custom = "$env:APPDATA\UnityHub\secondaryInstallPath.json"
    if (Test-Path $custom) {
        $dir = Get-Content $custom -Raw | ConvertFrom-Json
        if ($dir) { $hubs += $dir }
    }
    $UnityPath = $hubs | ForEach-Object { Join-Path $_ "$version\Editor\Unity.exe" } |
        Where-Object { Test-Path $_ } | Select-Object -First 1
}
if (-not $UnityPath -or -not (Test-Path $UnityPath)) {
    throw "Unity $version not found. Pass -UnityPath 'C:\path\to\Unity.exe'."
}

$out = Join-Path $root 'Builds\Benchmark'
New-Item -ItemType Directory -Force $out | Out-Null
$exe = Join-Path $out 'PhysicsMeadow.exe'
$log = Join-Path $out 'build.log'
$report = Join-Path $out 'report.txt'
Remove-Item $exe, $report -ErrorAction SilentlyContinue

# Read the revision before the build, which may rewrite project files.
$commit = 'unknown'
if (Get-Command git -ErrorAction SilentlyContinue) {
    $commit = git -C $root rev-parse --short HEAD
    if (git -C $root status --porcelain) { $commit = "$commit+local-changes" }
}

Write-Host 'Building the player. A first import can take several minutes. Close the Unity editor first.'
$build = Start-Process $UnityPath -PassThru -ArgumentList @(
    '-batchmode', '-quit', '-projectPath', "`"$root`"", '-buildTarget', 'Win64',
    '-executeMethod', 'MeadowBenchmarkBuild.Build', '-logFile', "`"$log`"")
$null = $build.Handle
$build.WaitForExit()
if ($build.ExitCode -ne 0 -or -not (Test-Path $exe)) {
    if (Test-Path $log) { Select-String -Path $log -Pattern 'error CS|Error building|Aborting|another Unity instance' | Select-Object -First 20 }
    throw "Build failed (exit $($build.ExitCode)). Full log: $log"
}

Write-Host 'Measuring. A full-screen window runs for 2 to 4 minutes. Do not click elsewhere or use the PC.'
$player = Start-Process $exe -PassThru -ArgumentList @(
    '-benchOut', "`"$report`"", '-benchCommit', $commit, '-logFile', "`"$(Join-Path $out 'player.log')`"")
if (-not $player.WaitForExit(600000)) { $player.Kill(); throw 'The player did not finish within 10 minutes.' }
if (-not (Test-Path $report)) { throw "No report written. See $out\player.log" }

Write-Host ''
Get-Content $report
if (Get-Command Set-Clipboard -ErrorAction SilentlyContinue) {
    Get-Content $report -Raw | Set-Clipboard
    Write-Host 'Report copied to the clipboard. Paste it into the chat.'
}
