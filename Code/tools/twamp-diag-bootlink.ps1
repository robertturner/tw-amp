<#
  Link-reliability test inside the bootloader, with no flash writes. Each big frame uses an
  unknown command (0x3F): the bootloader receives and parses the whole frame, then answers
  FAIL "unknown command".
  Then returns to the app.
#>
param([string]$Port = 'COM4')
. "$PSScriptRoot\twamp-lib.ps1"
$script:TimeoutMs = 400
$script:Preamble = 8
$ErrorActionPreference = 'Stop'

$sp = New-Object System.IO.Ports.SerialPort $Port, 9600, 'None', 8, 'One'
$sp.ReadTimeout = 50
$sp.Open()
try {
    Enter-Bootloader $sp
    $rnd = New-Object System.Random 1234
    foreach ($test in @(@{Size = 240; N = 46; Wake = $false})) {
        $ok = 0; $lost = @(); $sw = [Diagnostics.Stopwatch]::StartNew()
        for ($i = 0; $i -lt $test.N; $i++) {
            $buf = New-Object byte[] $test.Size; $rnd.NextBytes($buf)
            $r = Invoke-Cmd $sp 1 0x3F $buf -ExtraMs 800
            if ($r -and $r.Cmd -eq 0xB0) { $ok++ } else { $lost += $i }
        }
        Write-Log ("{0}-byte frames: {1}/{2} answered in {3:N1} s; lost at {4}" -f $test.Size, $ok, $test.N, $sw.Elapsed.TotalSeconds, ($(if ($lost) { $lost -join ',' } else { '-' })))
    }
    $a = Get-Crcs $sp 0x2A
    Exit-Bootloader $sp $a.Expected
}
finally { $sp.Close() }
