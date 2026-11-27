<#
  Which requests get no reply? Harmless commands only (ping 0x12, get param 0x15, CRC read 0x2A).
#>
param([string]$Port = 'COM4')
. "$PSScriptRoot\twamp-lib.ps1"
$script:TimeoutMs = 1500

$sp = New-Object System.IO.Ports.SerialPort $Port, 9600, 'None', 8, 'One'
$sp.ReadTimeout = 50
$sp.Open()
function T($label, [byte]$cmd, [byte[]]$data = @(), [int]$sleepBefore = 0) {
    if ($sleepBefore) { Start-Sleep -Milliseconds $sleepBefore }
    $sw = [Diagnostics.Stopwatch]::StartNew()
    $r = Invoke-Cmd $sp 1 $cmd $data
    "{0,-34} {1,-6} {2,5} ms" -f $label, $(if ($r) { 'reply' } else { 'NONE' }), $sw.ElapsedMilliseconds
}
try {
    Invoke-Cmd $sp 0xFF 0x02 -NoReply | Out-Null
    Invoke-Cmd $sp 0xFE 0x01 @(0, 1) | Out-Null
    T 'ping' 0x12; T 'ping' 0x12; T 'ping' 0x12
    T 'get param 1' 0x15 @(1, 0); T 'ping' 0x12
    T 'CRC app 0x2A' 0x2A; T 'ping right after' 0x12; T 'ping' 0x12
    T 'CRC app 0x2A' 0x2A; T 'ping after 1000 ms' 0x12 @() 1000; T 'ping' 0x12
    T 'CRC boot 0x29' 0x29; T 'ping right after' 0x12; T 'ping' 0x12
    T 'RUN query 0x2B' 0x2B; T 'ping right after' 0x12
}
finally { $sp.Close() }
