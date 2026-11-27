<#
  Diagnostic for RUN [01]: does the app reset, and what (if anything) does it send?
  Sets the incrementing value to 0x55, sends RUN [01] while logging raw RX bytes, then reads it back.
  Writes no flash.
#>
param([string]$Port = 'COM4')
. "$PSScriptRoot\twamp-lib.ps1"
$script:TimeoutMs = 400
function Hex([byte[]]$d) { ($d | ForEach-Object { '{0:X2}' -f $_ }) -join ' ' }

$sp = New-Object System.IO.Ports.SerialPort $Port, 9600, 'None', 8, 'One'
$sp.ReadTimeout = 50
$sp.Open()
try {
    Invoke-Cmd $sp 0xFF 0x02 -NoReply | Out-Null
    $e = Invoke-Cmd $sp 0xFE 0x01 @(0, 1); "Enumerate: type 0x{0:X2}" -f $e.Data[0]
    $r = Invoke-Cmd $sp 1 0x13 @(0x55); "Set incrementing value: reply {0}" -f $(if ($r) { Hex $r.Data } else { 'none' })
    $r = Invoke-Cmd $sp 1 0x2B;       "RUN query (0x2B, no data): reply cmd 0x{0:X2} data {1}" -f $r.Cmd, (Hex $r.Data)

    $sp.DiscardInBuffer()
    $frame = New-Frame 1 0x33 0x2B @(1)
    $sp.Write($frame, 0, $frame.Length)
    $sw = [Diagnostics.Stopwatch]::StartNew(); $rx = New-Object System.Collections.Generic.List[byte]
    while ($sw.ElapsedMilliseconds -lt 3000) { while ($sp.BytesToRead) { $rx.Add([byte]$sp.ReadByte()) }; Start-Sleep -Milliseconds 10 }
    "Raw bytes in 3 s after RUN [01]: {0} -> {1}" -f $rx.Count, (Hex $rx.ToArray())

    Invoke-Cmd $sp 0xFF 0x02 -NoReply | Out-Null
    $e = Invoke-Cmd $sp 0xFE 0x01 @(0, 1)
    "Enumerate after: {0}" -f $(if ($e) { if ($e.Cmd -eq 0x81) { 'type 0x{0:X2} sig 0x{1:X8}' -f $e.Data[0], (U32 $e.Data 1) } else { 'cmd 0x{0:X2} {1} (FAIL 04 = still had its address, i.e. no reset)' -f $e.Cmd, (Hex $e.Data) } } else { 'none' })
    $r = Invoke-Cmd $sp 1 0x12;       "Incrementing value now: {0}  (0x56 = no reset, 0x01 = reset)" -f $(if ($r) { Hex $r.Data } else { 'none' })
}
finally { $sp.Close() }
