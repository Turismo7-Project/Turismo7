param([switch]$Last,[switch]$Hardware,[string]$Root=(Split-Path (Split-Path $PSScriptRoot)))
$ErrorActionPreference='Stop'
$Root=(Resolve-Path $Root).Path
$out=Join-Path $Root ('logs\Homologacao\'+(Get-Date -Format yyyyMMdd-HHmmss-fff))
New-Item -ItemType Directory -Path $out -Force|Out-Null
$since=[datetime]::MinValue
if(!$Last){
 Write-Host "Waiting for GT7 / Aguardando GT7 / Esperando GT7. Ctrl+C"
 do{
  $g=Get-Process 'Gran Turismo 7' -ErrorAction SilentlyContinue|Where-Object {$_.Path -eq (Join-Path $Root 'Gran Turismo 7.exe')}|Select-Object -First 1
  if(!$g){Start-Sleep 2}
 }until($g)
 $since=$g.StartTime.AddSeconds(-15)
 $null=$g.Handle
 $cpu=$g.TotalProcessorTime.TotalSeconds
 $clock=[Diagnostics.Stopwatch]::StartNew()
 $t=0
 while(!$g.HasExited){
  Start-Sleep 3
  if($g.HasExited){break}
  $g.Refresh()
  $now=$clock.Elapsed.TotalSeconds
  $used=$g.TotalProcessorTime.TotalSeconds
  $gpu=$null
  $dedicated=$null
  if($Hardware){
   try{
    $memory=Get-CimInstance Win32_PerfFormattedData_GPUPerformanceCounters_GPUProcessMemory -Filter "Name LIKE 'pid_$($g.Id)[_]%'" -ErrorAction SilentlyContinue
    if($memory){$dedicated=($memory|Measure-Object DedicatedUsage -Sum).Sum/1MB}
    $engines=Get-CimInstance Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine -Filter "Name LIKE 'pid_$($g.Id)[_]%'"
    $gpu=($engines|Measure-Object UtilizationPercentage -Maximum).Maximum
    Get-CimInstance Win32_PerfFormattedData_PerfOS_Processor|Select-Object @{Name='Seconds';Expression={$now}},Name,PercentProcessorTime|Export-Csv "$out\cores.csv" -NoTypeInformation -Append
   }catch{$_.Exception.Message|Add-Content "$out\counter-errors.txt";$Hardware=$false}
  }
  [pscustomobject]@{Seconds=$now;CpuPct=100*($used-$cpu)/($now-$t)/[Environment]::ProcessorCount;BusiestGpuEnginePct=$gpu;DedicatedGpuMiB=$dedicated;WorkingSetMiB=$g.WorkingSet64/1MB}|Export-Csv "$out\process.csv" -NoTypeInformation -Append
  $cpu=$used;$t=$now
 }
 "Exit=$($g.ExitCode)"|Set-Content "$out\exit.txt"
 Start-Sleep 6
}
foreach($id in 'CUSA24769','CUSA24767'){
 foreach($name in 'stdout.log','stderr.log','setup.log','foundation.log'){
  $f=Join-Path $Root "logs\$id\$name"
  if((Test-Path $f) -and (Get-Item $f).LastWriteTime -ge $since){
   Copy-Item $f "$out\$id-$name"
   Select-String -Path $f -Pattern 'device lost|device fault|access violation|<Error>|<Critical>|fatal|exception|crash|unresolved loads|failed|timeout|GAME-006|Rewards:|SAVEDATA|shader.*error|relay.*error|window.*closed'|ForEach-Object {$_.Line}|Add-Content "$out\events.txt"
  }
 }
}
$csv=Get-ChildItem "$Root\launcher\Benchmark" -Filter '*.csv' -File -ErrorAction SilentlyContinue|Where-Object {$_.LastWriteTime -ge $since}|Sort-Object LastWriteTime -Descending|Select-Object -First 1
if(!$csv){Write-Warning "No benchmark CSV. Logs: $out";return}
Copy-Item $csv.FullName $out
$txt=[IO.Path]::ChangeExtension($csv.FullName,'txt')
if(Test-Path $txt){Copy-Item $txt $out}
$all=New-Object 'Collections.Generic.List[int]'
$race=New-Object 'Collections.Generic.List[int]'
$amb=New-Object 'Collections.Generic.List[int]'
$prev='0'
foreach($line in [IO.File]::ReadLines($csv.FullName)){
 $prevInt=0
 $parts=$line.Split(',')
 if($parts.Count -eq 3 -and $line -match '^([0-9]+),[0-9]+,[0-9]+$'){
   $prev='0'
   if([int]::TryParse($Matches[1],[ref]$prevInt) -and $prevInt -gt 0){$all.Add([int]$Matches[1])}
   continue
 }
 if($line -notmatch '^([0-9]+),[0-9]+,[0-9]+,([012]),[0-9]+$'){$prev='0';continue}
 $ok=$true
 foreach($part in $parts){$tmp=0;if(![int]::TryParse($part,[ref]$tmp)){$ok=$false;break}}
 if(!$ok){$prev='0';continue}
 $us=[int]$Matches[1];$state=$Matches[2]
 if($us -le 0){$prev='0';continue}
 $all.Add($us)
 if($state -eq $prev -and $state -ne '0'){$race.Add($us);if($state -eq '2'){$amb.Add($us)}}
 $prev=$state
}
function SummarizeFrames($kind,$data){
 if(!$data.Count){return}
 $data.Sort();$n=$data.Count
 $sum=0.0;$a=0;$b=0;$c=0
 foreach($v in $data){$sum+=$v;if($v -gt 50000){$a++};if($v -gt 100000){$b++};if($v -gt 250000){$c++}}
 function LowRate($fraction){$k=[int][math]::Ceiling($n*$fraction);$s=0.0;for($i=$n-$k;$i -lt $n;$i++){$s+=$data[$i]};[math]::Round(1e6*$k/$s,2)}
 [pscustomobject]@{Segment=$kind;Frames=$n;AvgFPS=[math]::Round(1e6*$n/$sum,2);MinFPS=1e6/$data[$n-1];MaxFPS=1e6/$data[0];Low1=(LowRate 0.01);Low01=(LowRate 0.001);AvgMs=$sum/$n/1000;P50ms=$data[[math]::Ceiling(.5*$n)-1]/1000;P95ms=$data[[math]::Ceiling(.95*$n)-1]/1000;P99ms=$data[[math]::Ceiling(.99*$n)-1]/1000;PeakMs=$data[$n-1]/1000;Over50=$a;Over100=$b;Over250=$c}
}
@(SummarizeFrames session $all;SummarizeFrames raceIncludingAmbiguous $race;SummarizeFrames ambiguousSubset $amb)|Export-Csv "$out\stats.csv" -NoTypeInformation
Write-Host $out
