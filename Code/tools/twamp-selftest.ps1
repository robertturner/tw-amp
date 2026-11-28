<#
  Functional self-test for the 2026 firmware. Keeps the amp's settings: volume is only re-set to
  its current value. Toggles standby once (amp goes quiet for ~1 s).
#>
param([string]$Port = 'COM4', [string]$Image = "$PSScriptRoot\..\trunk\build\gcc15\nu-tiny-m051.bin")
. "$PSScriptRoot\twamp-lib.ps1"
$script:TimeoutMs = 500
$fail = 0
function Check($name, [bool]$ok, $detail = '') { if (-not $ok) { $script:fail++ }; Write-Output ("{0}  {1,-48} {2}" -f $(if ($ok) { 'PASS' } else { 'FAIL' }), $name, $detail) }
function I32([byte[]]$d) { [BitConverter]::ToInt32($d, 0) }
function Get-Param($sp, [uint16]$i) { $r = Invoke-Cmd $sp 1 0x15 ([BitConverter]::GetBytes($i)); if ($r -and $r.Cmd -eq 0x95) { I32 $r.Data } else { $null } }
function Get-Var($sp, [uint16]$i) { $r = Invoke-Cmd $sp 1 0x18 ([BitConverter]::GetBytes($i)); if ($r -and $r.Cmd -eq 0x98) { I32 $r.Data } else { $null } }
function Set-Param($sp, [byte]$cmd, [int]$val, [uint16]$i) { Invoke-Cmd $sp 1 $cmd ([byte[]]([BitConverter]::GetBytes([int32]$val) + [BitConverter]::GetBytes($i))) }
function Read-Events($sp, [int]$ms) {
    $n = 0; $sw = [Diagnostics.Stopwatch]::StartNew()
    while ($sw.ElapsedMilliseconds -lt $ms) { $f = Read-Frame $sp 100; if ($f -and $f.Cmd -eq 0x1E -and $f.Dest -eq 0 -and $f.CrcOk) { $n++ } }
    return $n
}

$sp = New-Object System.IO.Ports.SerialPort $Port, 9600, 'None', 8, 'One'
$sp.ReadTimeout = 50
$sp.Open()
try {
    $n = Connect-Node $sp
    $want = Get-ImageCrc ([IO.File]::ReadAllBytes((Resolve-Path $Image)))
    Check 'Enumerate: app with expected fingerprint' ($n.Type -eq 9 -and $n.Sig -eq $want) ('type 0x{0:X2} sig 0x{1:X8} (image 0x{2:X8})' -f $n.Type, $n.Sig, $want)

    $vals = 0..9 | ForEach-Object { Get-Param $sp $_ }
    Check 'Params 0-9 readable (settings kept)' (($vals | Where-Object { $null -eq $_ }).Count -eq 0) ("[{0}]" -f ($vals -join ', '))
    $vol = $vals[1]
    $r = Invoke-Cmd $sp 1 0x17; Check 'Get number of params = 10' ($r -and [BitConverter]::ToUInt16($r.Data, 0) -eq 10)
    $r = Invoke-Cmd $sp 1 0x15 ([BitConverter]::GetBytes([uint16]10)); Check 'B4: get param 10 rejected' ($r -and $r.Cmd -eq 0xB0 -and $r.Data[0] -eq 2)
    $r = Set-Param $sp 0x16 0 10;                                       Check 'B4: set param 10 rejected (FAIL 02)' ($r -and $r.Cmd -eq 0xB0 -and $r.Data[0] -eq 2)
    Check 'Amp still running after index 10' ((Get-Var $sp 2) -eq 2) ("state {0}" -f (Get-Var $sp 2))

    $r = Set-Param $sp 0x16 $vol 1; Check 'Set param (0x16) volume to current value' ($r -and $r.Cmd -eq 0x96)
    $r = Set-Param $sp 0x1F $vol 1; Check 'Set param deferred (0x1F) acked' ($r -and $r.Cmd -eq 0x9F)
    Check 'Get param reflects value' ((Get-Param $sp 1) -eq $vol)

    # B2: events every time, not once per boot
    $r = Invoke-Cmd $sp 1 0x1E ([byte[]](2, 0, 0, 0))                   # mask = volume, delay 0
    Check 'Subscribe to volume events' ($r -and $r.Cmd -eq 0x9E)
    $ev = 0
    for ($k = 0; $k -lt 3; $k++) { $r = Set-Param $sp 0x16 $vol 1; $ev += Read-Events $sp 600 }
    Check 'B2: three volume sets give three events' ($ev -eq 3) "$ev events"
    Invoke-Cmd $sp 1 0x1E ([byte[]](0, 0, 0, 0)) | Out-Null           # unsubscribe

    # I2C pass-through limit and a normal read (CS8416 reg 0x0B, format detect)
    $r = Invoke-Cmd $sp 1 0x1A ([byte[]](0x2A, 1, 33, 0x0B)); Check 'I2C rxLen 33 rejected' ($r -and $r.Cmd -eq 0xB0 -and $r.Data[0] -eq 2)
    $r = Invoke-Cmd $sp 1 0x1A ([byte[]](0x2A, 1, 1, 0x0B));  Check 'I2C read CS8416 reg 0x0B' ($r -and $r.Cmd -eq 0x9A -and $r.Data[0] -eq 0) $(if ($r) { 'status {0} data 0x{1:X2}' -f $r.Data[0], $r.Data[1] })

    # B5: standby and wake
    $r = Invoke-Cmd $sp 1 0x20;           Check 'Standby query = 0' ($r -and $r.Cmd -eq 0xA0 -and $r.Data[0] -eq 0)
    $r = Invoke-Cmd $sp 1 0x20 @(1);      Check 'Standby request acked' ($r -and $r.Cmd -eq 0xA0 -and $r.Data[0] -eq 1)
    Start-Sleep -Milliseconds 400
    $st = Get-Var $sp 2;                  Check 'Amp state = 5 (Standby)' ($st -eq 5) "state $st"
    $r = Invoke-Cmd $sp 1 0x20 @(0);      Check 'Wake request acked' ($r -and $r.Cmd -eq 0xA0 -and $r.Data[0] -eq 0)
    $sw = [Diagnostics.Stopwatch]::StartNew(); do { Start-Sleep -Milliseconds 100; $st = Get-Var $sp 2 } while ($st -ne 2 -and $sw.ElapsedMilliseconds -lt 3000)
    Check 'Amp back in Run after wake' ($st -eq 2) ("state {0} after {1} ms" -f $st, $sw.ElapsedMilliseconds)
    Check 'Volume unchanged after wake' ((Get-Param $sp 1) -eq $vol)
    Check 'No I2C/soft errors' ((Get-Var $sp 0) -eq 0 -and (Get-Var $sp 1) -eq 0) ("comms {0}, soft {1}" -f (Get-Var $sp 0), (Get-Var $sp 1))

    # Signal monitor (vars 6-8). Values depend on what the source is doing, so only sanity-check them.
    $r = Invoke-Cmd $sp 1 0x19; Check 'Get number of vars = 9' ($r -and [BitConverter]::ToUInt16($r.Data, 0) -eq 9)
    Start-Sleep -Milliseconds 600
    $sig = Get-Var $sp 6; $mus = Get-Var $sp 7; $fmt = Get-Var $sp 8
    $digital = $vals[0] -ne 3
    Check 'Signal/music vars valid for the input' ($(if ($digital) { $sig -in 0, 1 -and $mus -in 0, 1 -and $fmt -ge 0 } else { $sig -eq -1 -and $mus -eq -1 })) ("input {0}: signal {1}, music {2}, CS8416 0x0B = {3}" -f $vals[0], $sig, $mus, $(if ($fmt -ge 0) { '0x{0:X2}' -f $fmt } else { $fmt }))
    if ($digital -and $fmt -ge 0) {
        $expSig = [int](($fmt -band 0x78) -ne 0); $expMus = [int](($fmt -band 0x40) -and -not ($fmt -band 0x02))
        Check 'Signal/music agree with the raw format byte' ($sig -eq $expSig -and $mus -eq $expMus)
    }
}
finally { $sp.Close() }
Write-Output $(if ($fail) { "$fail check(s) FAILED" } else { 'ALL CHECKS PASSED' })
