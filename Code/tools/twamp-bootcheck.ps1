<#
  Boot-source test (read-only). Sends Enumerate every ~100 ms while the amp is power-cycled.
  - If the BOOTLOADER (type 0x49) answers after power-up, CONFIG0 boots from LDROM: updates are recoverable.
    The script then sends RUN [00] so the bootloader starts the app, and confirms the app enumerates.
  - If only the APP (type 0x09) answers after a power loss, CONFIG0 boots from APROM.
  Usage: powershell -File twamp-bootcheck.ps1 [-Port COM4] [-Seconds 120]
#>
param([string]$Port = 'COM4', [int]$Seconds = 120)
. "$PSScriptRoot\twamp-lib.ps1"
$script:TimeoutMs = 80

function Write-Log($msg) { Write-Output ("[{0:HH:mm:ss.fff}] {1}" -f (Get-Date), $msg) }

$sp = New-Object System.IO.Ports.SerialPort $Port, 9600, 'None', 8, 'One'
$sp.ReadTimeout = 50
$sp.Open()
try {
    $deadline = (Get-Date).AddSeconds($Seconds)
    $last = $null; $silentSince = $null; $sawPowerLoss = $false
    Write-Log "Listening on $Port for $Seconds s. Power-cycle the amp now."
    while ((Get-Date) -lt $deadline) {
        $r = Invoke-Cmd $sp 0xFE 0x01 @(0, 1)
        if ($null -eq $r) {
            if ($null -eq $silentSince) { $silentSince = Get-Date }
            if (((Get-Date) - $silentSince).TotalMilliseconds -gt 1500 -and -not $sawPowerLoss) {
                $sawPowerLoss = $true; Write-Log "Amp silent (power off?)"
            }
            continue
        }
        $silentSince = $null
        if ($r.Cmd -eq 0xB0 -and $r.Data[0] -eq 4) {            # already addressed: reset and retry
            Invoke-Cmd $sp 0xFF 0x02 -NoReply | Out-Null; continue
        }
        if ($r.Cmd -ne 0x81) { continue }
        $type = $r.Data[0]
        if ($type -ne $last) { Write-Log ("Answered: node type 0x{0:X2} ({1})" -f $type, $(if ($type -eq 0x49) { 'BOOTLOADER' } else { 'app' })) ; $last = $type }
        if ($sawPowerLoss) {
            if ($type -eq 0x49) {
                Write-Log "RESULT: after power-up the BOOTLOADER answered -> CONFIG0 boots from LDROM (recoverable updates)."
                $run = Invoke-Cmd $sp 1 0x2B @(0)
                Write-Log ("Sent RUN [00]: reply {0}" -f $(if ($run) { ($run.Data | ForEach-Object { '{0:X2}' -f $_ }) -join ' ' } else { 'none' }))
                Start-Sleep -Milliseconds 500
                Invoke-Cmd $sp 0xFF 0x02 -NoReply | Out-Null
                $app = Invoke-Cmd $sp 0xFE 0x01 @(0, 1)
                Write-Log ("After RUN: {0}" -f $(if ($app -and $app.Cmd -eq 0x81) { 'node type 0x{0:X2}, sig32 0x{1:X8}' -f $app.Data[0], [BitConverter]::ToUInt32($app.Data, 1) } else { 'no answer' }))
            } else {
                Write-Log "RESULT: after power-up only the APP answered -> CONFIG0 most likely boots from APROM (or the bootloader window was missed)."
            }
            return
        }
        # Before the power cycle: reset our address so the next Enumerate is fresh
        Invoke-Cmd $sp 0xFF 0x02 -NoReply | Out-Null
    }
    Write-Log "Timed out without seeing a power cycle."
}
finally { $sp.Close() }
