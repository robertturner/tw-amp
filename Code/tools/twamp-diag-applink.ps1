<#
  Same big-frame test against the APP (no bootloader, no flash writes):
  unknown command 0x3F with random payloads -> app answers FAIL "unknown command".
#>
param([string]$Port = 'COM4')
. "$PSScriptRoot\twamp-lib.ps1"
$script:TimeoutMs = 400
$script:Preamble = 8

$sp = New-Object System.IO.Ports.SerialPort $Port, 9600, 'None', 8, 'One'
$sp.ReadTimeout = 50
$sp.Open()
try {
    $n = Connect-Node $sp; Write-Log ("Node type 0x{0:X2}" -f $n.Type)
    $rnd = New-Object System.Random 1234
    foreach ($test in @(@{Size = 16; N = 20}, @{Size = 64; N = 20}, @{Size = 128; N = 20}, @{Size = 240; N = 10})) {
        $ok = 0; $lost = @()
        for ($i = 0; $i -lt $test.N; $i++) {
            $buf = New-Object byte[] $test.Size; $rnd.NextBytes($buf)
            $r = Invoke-Cmd $sp 1 0x3F $buf -ExtraMs 800
            if ($r -and $r.Cmd -eq 0xB0) { $ok++ } else { $lost += $i }
        }
        Write-Log ("APP {0,3}-byte frames: {1}/{2} answered; lost at {3}" -f $test.Size, $ok, $test.N, ($(if ($lost) { $lost -join ',' } else { '-' })))
    }
    # Same sizes with all-zero payloads (no escaped bytes, no 0x7D-0x7F in data)
    foreach ($size in 128, 240) {
        $ok = 0
        for ($i = 0; $i -lt 10; $i++) { $r = Invoke-Cmd $sp 1 0x3F (New-Object byte[] $size) -ExtraMs 800; if ($r -and $r.Cmd -eq 0xB0) { $ok++ } }
        Write-Log ("APP {0,3}-byte ZERO frames: {1}/10 answered" -f $size, $ok)
    }
}
finally { $sp.Close() }
