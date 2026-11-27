<#
  Is the main loop running? (a) raw bytes after a volume set with events on; (b) does a Set param
  reach data flash? Uses param 4 (UI_TONE_TIMEOUT_MS, 5000 -> 5001 -> back to 5000), read back
  from flash with Get user data (0x14, word 130 + index).
#>
param([string]$Port = 'COM4')
. "$PSScriptRoot\twamp-lib.ps1"
$script:TimeoutMs = 500
function Get-Flash($sp, [uint16]$word) { $r = Invoke-Cmd $sp 1 0x14 ([BitConverter]::GetBytes($word)); if ($r -and $r.Cmd -eq 0x94) { [BitConverter]::ToInt32($r.Data, 0) } else { "err" } }
function Set-Param($sp, [byte]$cmd, [int]$val, [uint16]$i) { Invoke-Cmd $sp 1 $cmd ([byte[]]([BitConverter]::GetBytes([int32]$val) + [BitConverter]::GetBytes($i))) }

$sp = New-Object System.IO.Ports.SerialPort $Port, 9600, 'None', 8, 'One'
$sp.ReadTimeout = 50
$sp.Open()
try {
    Connect-Node $sp | Out-Null
    $r = Invoke-Cmd $sp 1 0x15 ([BitConverter]::GetBytes([uint16]1)); $vol = [BitConverter]::ToInt32($r.Data, 0)
    Invoke-Cmd $sp 1 0x1E ([byte[]](2, 0, 0, 0)) | Out-Null
    $sp.DiscardInBuffer()
    $f = New-Frame 1 0x40 0x16 ([byte[]]([BitConverter]::GetBytes([int32]$vol) + [BitConverter]::GetBytes([uint16]1)))
    $sp.Write($f, 0, $f.Length)
    $sw = [Diagnostics.Stopwatch]::StartNew(); $rx = New-Object System.Collections.Generic.List[byte]
    while ($sw.ElapsedMilliseconds -lt 1500) { while ($sp.BytesToRead) { $rx.Add([byte]$sp.ReadByte()) }; Start-Sleep -Milliseconds 10 }
    "Raw bytes in 1.5 s after a volume set with events on: {0}`n  {1}" -f $rx.Count, (Hex $rx.ToArray())
    Invoke-Cmd $sp 1 0x1E ([byte[]](0, 0, 0, 0)) | Out-Null

    "Flash words 128 (count) / 129 (crc) / 134 (param 4): {0} / 0x{1:X8} / {2}" -f (Get-Flash $sp 128), (Get-Flash $sp 129), (Get-Flash $sp 134)
    $r = Set-Param $sp 0x16 5001 4; "Set param 4 = 5001 (0x16): {0}" -f $(if ($r) { 'cmd 0x{0:X2}' -f $r.Cmd } else { 'none' })
    Start-Sleep -Milliseconds 300
    "  flash word 134 after 300 ms: {0}" -f (Get-Flash $sp 134)
    $r = Set-Param $sp 0x1F 5000 4; "Set param 4 = 5000 (0x1F deferred): {0}" -f $(if ($r) { 'cmd 0x{0:X2}' -f $r.Cmd } else { 'none' })
    Start-Sleep -Milliseconds 300
    "  flash word 134 after 300 ms (deferred, expect still 5001): {0}" -f (Get-Flash $sp 134)
    Start-Sleep -Milliseconds 2500
    "  flash word 134 after 2.8 s (expect 5000): {0}" -f (Get-Flash $sp 134)
}
finally { $sp.Close() }
