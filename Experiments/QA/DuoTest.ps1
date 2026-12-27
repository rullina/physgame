[CmdletBinding()]
param([switch]$Stall)

$ErrorActionPreference = 'Stop'
$work = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $work 'Players\Proof\Proof.exe'
if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) { throw "Missing player $exe" }

$run = [guid]::NewGuid().ToString('N')
$roles = 'host', 'guest'
$logs = @{}
$players = @{}
$common = @('-batchmode', '-screen-fullscreen', '0', '-screen-width', '960', '-screen-height', '600',
            '-force-d3d11', '-trial', 'network', '-multicheck')
if($Stall){$common=@('-stall','test')+$common}
$limitMs = 50000
$timer = [System.Diagnostics.Stopwatch]::StartNew()
try {
    foreach ($role in $roles) {
        if ($role -eq 'guest') {
            if ($limitMs - $timer.ElapsedMilliseconds -le 1800) { throw 'Too little time to start guest' }
            Start-Sleep -Milliseconds 1800
        }
        if ($timer.ElapsedMilliseconds -ge $limitMs) { throw "50 s timeout before $role launch" }
        $logs[$role] = Join-Path $PSScriptRoot "Duo-$run-$role.log"
        Write-Output "$role log $($logs[$role])"
        $arguments = $common + @($role, '-logFile', ('"' + $logs[$role] + '"'))
        $players[$role] = Start-Process -FilePath $exe -WorkingDirectory (Split-Path -Parent $exe) `
            -ArgumentList $arguments -WindowStyle Hidden -PassThru
        $null = $players[$role].Handle
    }

    foreach ($role in $roles) {
        $remaining = $limitMs - $timer.ElapsedMilliseconds
        if ($remaining -le 0 -or -not $players[$role].WaitForExit([int]$remaining)) {
            throw "50 s timeout waiting for $role"
        }
        $code = $players[$role].ExitCode
        Write-Output "$role exit $code"
        if ($code -ne 0) { throw "$role failed with exit code $code" }
    }
    foreach ($role in $roles) {
        $log = Get-Content -LiteralPath $logs[$role] -Raw
        if ($log -cmatch '(?m)^\s*\[Duo\] FAIL\b') { throw "$role reported failure" }
        if (-not ($log -cmatch '(?m)^\s*\[Duo\] PASS(?:\s|$)')) { throw "$role missing [Duo] PASS" }
    }
    Write-Output 'Duo proof passed for both players.'
}
finally {
    foreach ($player in $players.Values) {
        try {
            if (-not $player.HasExited) { $player.Kill() }
        }
        catch {
            Write-Warning "Could not stop child $($player.Id). $_"
        }
        finally { $player.Dispose() }
    }
}
