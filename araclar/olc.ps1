# Çalışan panelin belleğini (Görev Yöneticisi ölçüsü) ve işlemci kullanımını ölçer.
param([int]$Saniye = 40, [string]$Ad = 'MasaustuPaneli')
$p = Get-Process $Ad -ErrorAction Stop | Select-Object -First 1
$cekirdek = [Environment]::ProcessorCount
$a = $p.TotalProcessorTime.TotalMilliseconds; $t = [Diagnostics.Stopwatch]::StartNew(); $b = @()
while ($t.Elapsed.TotalSeconds -lt $Saniye) {
  Start-Sleep 5
  $b += (Get-CimInstance Win32_PerfRawData_PerfProc_Process -Filter "IDProcess=$($p.Id)").WorkingSetPrivate / 1MB
}
$p.Refresh(); $i = ($p.TotalProcessorTime.TotalMilliseconds - $a) / $t.Elapsed.TotalMilliseconds * 100
'{0}: bellek {1:0} MB (en çok {2:0}), işlemci %{3:0.00} (bütün işlemcinin), tek çekirdeğin %{4:0.0}''i, tutamaç {5}' -f $Ad, ($b | Measure-Object -Average).Average, ($b | Measure-Object -Maximum).Maximum, ($i / $cekirdek), $i, $p.HandleCount
