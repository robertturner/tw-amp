<#
  Read-only TW Amp probe: enumerate, then report the app/bootloader CRCs and which image is running.
  Sends nothing that writes flash. Usage: powershell -File twamp-probe.ps1 [-Port COM4]
#>
param([string]$Port = 'COM4', [int]$TimeoutMs = 600)

function Get-Crc8([byte[]]$data) {
    $crc = 0
    foreach ($b in $data) {
        $crc = $crc -bxor $b
        for ($i = 0; $i -lt 8; $i++) {
            if ($crc -band 1) { $crc = ($crc -shr 1) -bxor 0x8C } else { $crc = $crc -shr 1 }
        }
    }
    return [byte]$crc
}

function New-Frame([byte]$dest, [byte]$id, [byte]$cmd, [byte[]]$data = @()) {
    $body = [byte[]](@($dest, 0, $id, $cmd) + $data)
    $body = [byte[]]($body + (Get-Crc8 $body))
    $out = New-Object System.Collections.Generic.List[byte]
    1..8 | ForEach-Object { $out.Add(0) }
    $out.Add(0x7D)
    foreach ($b in $body) { if ($b -ge 0x7D) { $out.Add(0x7F); $out.Add([byte]($b - 0x70)) } else { $out.Add($b) } }
    $out.Add(0x7E)
    return , $out.ToArray()
}

function Read-Frame($sp, [int]$timeoutMs) {
    $sw = [Diagnostics.Stopwatch]::StartNew(); $buf = $null; $esc = $false
    while ($sw.ElapsedMilliseconds -lt $timeoutMs) {
        if ($sp.BytesToRead -eq 0) { Start-Sleep -Milliseconds 5; continue }
        $b = [byte]$sp.ReadByte()
        if ($b -eq 0x7D) { $buf = New-Object System.Collections.Generic.List[byte]; $esc = $false; continue }
        if ($null -eq $buf) { continue }
        if ($b -eq 0x7E) {
            $f = $buf.ToArray()
            if ($f.Length -lt 5) { $buf = $null; continue }
            $crcOk = (Get-Crc8 $f[0..($f.Length - 2)]) -eq $f[-1]
            return [pscustomobject]@{ Dest = $f[0]; Src = $f[1]; Id = $f[2]; Cmd = $f[3]; Data = [byte[]]($(if ($f.Length -gt 5) { $f[4..($f.Length - 2)] } else { @() })); CrcOk = $crcOk }
        }
        if ($b -eq 0x7F) { $esc = $true; continue }
        if ($esc) { $b = [byte]($b + 0x70); $esc = $false }
        $buf.Add($b)
    }
    return $null
}

$script:id = 1
function Invoke-Cmd($sp, [byte]$dest, [byte]$cmd, [byte[]]$data = @(), [switch]$NoReply) {
    $myId = $script:id; $script:id = ($script:id % 0x7F) + 1
    $sp.DiscardInBuffer()
    $frame = New-Frame $dest $myId $cmd $data
    $sp.Write($frame, 0, $frame.Length)
    if ($NoReply) { Start-Sleep -Milliseconds 100; return $null }
    while ($true) {
        $r = Read-Frame $sp $TimeoutMs
        if ($null -eq $r) { return $null }
        if ($r.Id -eq ($myId -bor 0x80)) { return $r }
    }
}

function U32([byte[]]$d, [int]$o) { [BitConverter]::ToUInt32($d, $o) }

$sp = New-Object System.IO.Ports.SerialPort $Port, 9600, 'None', 8, 'One'
$sp.ReadTimeout = 50
$sp.Open()
try {
    Invoke-Cmd $sp 0xFF 0x02 -NoReply | Out-Null                     # Reset Address (broadcast)
    $r = Invoke-Cmd $sp 0xFE 0x01 @(0, 1)                             # Enumerate -> address 1
    if ($null -eq $r) { Write-Output "No reply to Enumerate on $Port (amp off, wrong port, or wiring)."; return }
    if ($r.Cmd -ne 0x81) { Write-Output ("Enumerate failed: cmd=0x{0:X2} data={1}" -f $r.Cmd, (($r.Data | ForEach-Object { '{0:X2}' -f $_ }) -join ' ')); return }
    $type = $r.Data[0]; $sig = U32 $r.Data 1
    $typeName = switch ($type) { 0x09 { 'TW Amp application' } 0x49 { 'TW Amp BOOTLOADER' } default { 'unknown' } }
    Write-Output ("Enumerated: node type 0x{0:X2} ({1}), sig32 = 0x{2:X8}" -f $type, $typeName, $sig)

    foreach ($c in @(@{Cmd = 0x2A; Name = 'App '}, @{Cmd = 0x29; Name = 'Boot'})) {
        $r = Invoke-Cmd $sp 1 $c.Cmd
        if ($null -eq $r) { Write-Output "$($c.Name) CRC: no reply"; continue }
        if ($r.Cmd -ne ($c.Cmd -bor 0x80)) { Write-Output ("{0} CRC: FAIL reply 0x{1:X2} {2}" -f $c.Name, $r.Cmd, (($r.Data | ForEach-Object { '{0:X2}' -f $_ }) -join ' ')); continue }
        $size = U32 $r.Data 0; $exp = U32 $r.Data 4; $act = U32 $r.Data 8
        Write-Output ("{0} CRC: size={1,6}  expected=0x{2:X8}  actual=0x{3:X8}  {4}" -f $c.Name, $size, $exp, $act, $(if ($size -and $exp -eq $act) { 'OK' } else { 'MISMATCH/EMPTY' }))
    }
    $r = Invoke-Cmd $sp 1 0x2B
    if ($r -and $r.Cmd -eq 0xAB) { Write-Output ("Running from: {0}" -f $(if ($r.Data[0] -eq 0) { 'APROM (app)' } else { 'LDROM (bootloader)' })) }
    foreach ($p in 0..3) {
        $r = Invoke-Cmd $sp 1 0x15 ([BitConverter]::GetBytes([uint16]$p))
        if ($r -and $r.Cmd -eq 0x95) { Write-Output ("Param {0}: {1}" -f $p, [BitConverter]::ToInt32($r.Data, 0)) }
    }
}
finally { $sp.Close() }
