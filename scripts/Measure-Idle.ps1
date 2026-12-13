param([ValidateRange(60,3600)][int]$Seconds=300)
$ErrorActionPreference='Stop'
$process=Get-Process -Name PULSE
if (@($process).Count -ne 1) { throw 'Run one instance of PULSE.' }
$cpu=$process.TotalProcessorTime.TotalSeconds
$watch=[Diagnostics.Stopwatch]::StartNew()
$memory=while ($watch.Elapsed.TotalSeconds -lt $Seconds) {
    Start-Sleep -Seconds 5
    $process.Refresh()
    if ($process.HasExited) { throw 'PULSE exited.' }
    $process.WorkingSet64 / 1MB
}
$watch.Stop()
[pscustomobject]@{
    ElapsedSeconds=[math]::Round($watch.Elapsed.TotalSeconds,1)
    MeanTotalCpuPercent=[math]::Round(100*($process.TotalProcessorTime.TotalSeconds-$cpu)/$watch.Elapsed.TotalSeconds/[Environment]::ProcessorCount,3)
    MeanWorkingSetMiB=[math]::Round(($memory | Measure-Object -Average).Average,2)
    PeakSampledWorkingSetMiB=[math]::Round(($memory | Measure-Object -Maximum).Maximum,2)
}
