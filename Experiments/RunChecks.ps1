param([Parameter(Mandatory)] [string]$Run, [string]$Cases, [switch]$Perf)
$ErrorActionPreference='Stop'
$exe=Join-Path $PSScriptRoot 'Players\Proof\Proof.exe'
$log=Join-Path $PSScriptRoot "QA\$Run.log"
$out=Join-Path $PSScriptRoot "QA\$Run"
$arguments=@('-screen-width','1440','-screen-height','900','-screen-fullscreen','0','-force-d3d11','-logFile',('"' + $log + '"'),'-proof',('"' + $out + '"'))
if($Cases){$arguments+=@('-cases',$Cases)}
if($Perf){$arguments[1]='1920';$arguments[3]='1080';$arguments+=@('-perf','run')}
$player=Start-Process -FilePath $exe -WorkingDirectory (Split-Path $exe -Parent) -ArgumentList $arguments -WindowStyle Hidden -PassThru
$null=$player.Handle
if(!$player.WaitForExit(265000)){
  $player.Refresh()
  if(!$player.HasExited -and $player.Path -eq $exe){$player.Kill();$player.WaitForExit(6000)|Out-Null}
  Write-Output 'Timeout, inspect QA log'
}
Get-Content -LiteralPath $log | Select-String 'CHECK END|CHECK COMPLETE|error|exception|corrupted|missing script' | Select-Object -First 23 -ExpandProperty Line
Write-Output "Proof exit $($player.ExitCode)"
