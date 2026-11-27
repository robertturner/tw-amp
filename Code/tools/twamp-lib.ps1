$script:TimeoutMs = 600
$script:Preamble = 8
# Shared TW Amp serial protocol helpers (dot-source this file).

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
    # Preamble zeros wake the bootloader from deep sleep (it loses the first byte on wake-up).
    # Keep it at 8: on entry the bootloader deep-sleeps after ~20 ms and each wake-up gives it only
    # ~20 ms to complete a frame (8 zeros + Enumerate = 17 bytes = 18 ms). After any complete
    # packet it stays awake ~400 ms, so long frames (240-byte chunks) are fine once talking.
    1..$script:Preamble | ForEach-Object { $out.Add(0) }
    $out.Add(0x7D)
    # Escape ONLY 0x7D-0x7F (as 0x7F, b-0x70)
    foreach ($b in $body) { if ($b -ge 0x7D -and $b -le 0x7F) { $out.Add(0x7F); $out.Add([byte]($b - 0x70)) } else { $out.Add($b) } }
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
function Invoke-Cmd($sp, [byte]$dest, [byte]$cmd, [byte[]]$data = @(), [switch]$NoReply, [int]$ExtraMs = 0) {
    $myId = $script:id; $script:id = ($script:id % 0x7F) + 1
    $sp.DiscardInBuffer()
    $frame = New-Frame $dest $myId $cmd $data
    $sp.Write($frame, 0, $frame.Length)
    # Write() returns once bytes are queued, so allow ~1.05 ms per byte at 9600 baud
    $txMs = [int]($frame.Length * 1.05)
    if ($NoReply) { Start-Sleep -Milliseconds (100 + $txMs); return $null }
    while ($true) {
        $r = Read-Frame $sp ($script:TimeoutMs + $txMs + $ExtraMs)
        if ($null -eq $r) { return $null }
        if ($r.Id -eq ($myId -bor 0x80)) { return $r }
    }
}

function U32([byte[]]$d, [int]$o) { [BitConverter]::ToUInt32($d, $o) }

# --- Bootloader helpers (shared by twamp-flash.ps1 and diagnostics) ---

function Write-Log($msg) { Write-Output ("[{0:HH:mm:ss.fff}] {1}" -f (Get-Date), $msg) }
function Hex([byte[]]$d) { ($d | ForEach-Object { '{0:X2}' -f $_ }) -join ' ' }

function Get-ImageCrc([byte[]]$img) {
    # CRC32 poly 0xEDB88320, init 0xFFFFFFFF, no final XOR (FirmwareManager::getCRC)
    # Done in [int64]: Windows PowerShell 5 parses 0xEDB88320 / 0xFFFFFFFF as negative Int32.
    $poly = [int64]3988292384   # 0xEDB88320
    $table = New-Object 'int64[]' 256
    for ($n = 0; $n -lt 256; $n++) {
        $c = [int64]$n
        for ($k = 0; $k -lt 8; $k++) { if ($c -band 1) { $c = $poly -bxor ($c -shr 1) } else { $c = $c -shr 1 } }
        $table[$n] = $c
    }
    $crc = [int64]4294967295    # 0xFFFFFFFF
    foreach ($b in $img) { $crc = $table[($crc -bxor $b) -band 0xFF] -bxor ($crc -shr 8) }
    return [uint32]$crc
}

function Connect-Node($sp, [int]$tries = 10) {
    for ($t = 0; $t -lt $tries; $t++) {
        Invoke-Cmd $sp 0xFF 0x02 -NoReply | Out-Null                 # Reset Address (also wakes the bootloader)
        $r = Invoke-Cmd $sp 0xFE 0x01 @(0, 1)
        if ($r -and $r.Cmd -eq 0x81) { return [pscustomobject]@{ Type = $r.Data[0]; Sig = (U32 $r.Data 1) } }
        Start-Sleep -Milliseconds 200
    }
    throw "No node answered Enumerate on $Port"
}

function Get-Crcs($sp, [byte]$cmd) {
    $r = Invoke-Cmd $sp 1 $cmd -ExtraMs 1500
    if (-not $r -or $r.Cmd -ne ($cmd -bor 0x80)) { throw ("CRC read 0x{0:X2} failed: {1}" -f $cmd, $(if ($r) { 'cmd 0x{0:X2} {1}' -f $r.Cmd, (Hex $r.Data) } else { 'no reply' })) }
    return [pscustomobject]@{ Size = (U32 $r.Data 0); Expected = (U32 $r.Data 4); Actual = (U32 $r.Data 8) }
}

function Enter-Bootloader($sp) {
    $n = Connect-Node $sp
    if ($n.Type -eq 0x49) { Write-Log "Already in the bootloader."; return }
    if ($n.Type -ne 0x09) { throw ("Unexpected node type 0x{0:X2}" -f $n.Type) }
    Write-Log ("App running, sig32 0x{0:X8}" -f $n.Sig)
    $b = Get-Crcs $sp 0x29
    Write-Log ("Bootloader: size {0}, expected 0x{1:X8}, actual 0x{2:X8}" -f $b.Size, $b.Expected, $b.Actual)
    if ($b.Size -eq 0 -or $b.Expected -ne $b.Actual) { throw "Bootloader CRC not valid; refusing to continue" }
    # Confirm by enumerating rather than trusting the reply alone (the app resets right after it)
    for ($t = 1; $t -le 3; $t++) {
        Start-Sleep -Milliseconds 500
        $r = Invoke-Cmd $sp 1 0x2B @(1) -ExtraMs 1500
        Write-Log ("RUN [01] attempt {0}: reply {1}" -f $t, $(if ($r) { 'cmd 0x{0:X2} {1}' -f $r.Cmd, (Hex $r.Data) } else { 'none' }))
        if ($r -and $r.Cmd -eq 0xAB -and $r.Data[0] -eq 0) { throw "App reports the bootloader CRC is bad; refusing to continue" }
        Start-Sleep -Milliseconds 500
        $n = Connect-Node $sp
        if ($n.Type -eq 0x49) { Write-Log "Bootloader answering (type 0x49)."; return }
    }
    throw "App did not enter the bootloader after 3 RUN [01] attempts"
}

function Exit-Bootloader($sp, [uint32]$expectSig) {
    # Confirm by enumerating rather than trusting the reply alone (the bootloader jumps right after it)
    $n = $null
    for ($t = 1; $t -le 3; $t++) {
        $r = Invoke-Cmd $sp 1 0x2B @(0) -ExtraMs 2000
        Write-Log ("RUN [00] attempt {0}: reply {1}" -f $t, $(if ($r) { 'cmd 0x{0:X2} {1}' -f $r.Cmd, (Hex $r.Data) } else { 'none' }))
        if ($r -and $r.Cmd -eq 0xAB -and $r.Data[0] -eq 0) { throw "Bootloader says the app CRC is bad; it stays in the bootloader. Do NOT power off; re-flash." }
        Start-Sleep -Milliseconds 700
        $n = Connect-Node $sp
        if ($n.Type -eq 0x09) { break }
    }
    if ($n.Type -ne 0x09) { throw ("Expected app (0x09) after RUN [00], got 0x{0:X2}" -f $n.Type) }
    Write-Log ("App running again, sig32 0x{0:X8}" -f $n.Sig)
    if ($expectSig -and $n.Sig -ne $expectSig) { throw ("sig32 0x{0:X8} != expected 0x{1:X8}" -f $n.Sig, $expectSig) }
}

