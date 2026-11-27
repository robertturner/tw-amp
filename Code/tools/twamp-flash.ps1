<#
  TW Amp application updater, through the LDROM serial bootloader.

    -DryRun            App -> bootloader -> read CRCs -> back to app. Erases nothing.
    -Image <file.bin>  Program a new application image (asks for confirmation).

  Sequence (see "TW Amp Serial Protocol.md" section 5):
    app:  enumerate, check bootloader CRC (0x29), RUN [01] (0x2B) -> resets into bootloader
    boot: enumerate (type 0x49), PROG_START_APP (0x22 [size][crc]) erases + records size/CRC,
          PROG_APP (0x26 chunk) x N (sequential, no address: on any error restart at 0x22),
          read CRC (0x2A) must match, RUN [00] -> bootloader re-checks CRC and starts the app
    app:  enumerate, sig32 must equal the new image CRC

  This unit boots from APROM (CONFIG0): between the erase and the final CRC check, losing
  power leaves no runnable app (recovery needs SWD/ICP). A serial error is recoverable: the
  bootloader stays resident and the script restarts from the erase.
  Never uses the bootloader self-update commands (0x21/0x25).

  Usage: powershell -File twamp-flash.ps1 [-Port COM4] (-DryRun | -Image path [-Yes])
#>
param([string]$Port = 'COM4', [switch]$DryRun, [string]$Image, [switch]$Yes, [int]$Chunk = 240)
. "$PSScriptRoot\twamp-lib.ps1"
$script:TimeoutMs = 400
$script:Preamble = 8   # must stay 8: the first frame after entering the bootloader has ~20 ms to complete (see twamp-lib.ps1)
$ErrorActionPreference = 'Stop'

$sp = New-Object System.IO.Ports.SerialPort $Port, 9600, 'None', 8, 'One'
$sp.ReadTimeout = 50
$sp.Open()
try {
    if ($DryRun) {
        Enter-Bootloader $sp
        $a = Get-Crcs $sp 0x2A
        Write-Log ("App (seen by bootloader): size {0}, expected 0x{1:X8}, actual 0x{2:X8}" -f $a.Size, $a.Expected, $a.Actual)
        Exit-Bootloader $sp $a.Expected
        Write-Log "DRY RUN OK: entered and left the bootloader, nothing erased."
        return
    }

    if (-not $Image) { throw "Specify -DryRun or -Image <file.bin>" }
    [byte[]]$img = [IO.File]::ReadAllBytes((Resolve-Path $Image))
    $pad = (4 - ($img.Length % 4)) % 4
    if ($pad) { $img = [byte[]]($img + (,[byte]0xFF * $pad)) }
    if ($img.Length -lt 1024 -or $img.Length -gt 0xFFFF) { throw "Image size $($img.Length) out of range" }
    $sp0 = [BitConverter]::ToUInt32($img, 0); $rv = [BitConverter]::ToUInt32($img, 4)
    if (($sp0 -band 0xFFFF0000) -ne 0x20000000 -or ($rv -band 1) -eq 0 -or $rv -ge $img.Length) { throw ("Image does not look like an M0516 app (SP 0x{0:X8}, reset 0x{1:X8})" -f $sp0, $rv) }
    $crc = Get-ImageCrc $img
    Write-Log ("Image {0}: {1} bytes (padded), CRC32 0x{2:X8}" -f $Image, $img.Length, $crc)
    if (-not $Yes) {
        $ans = Read-Host "Program this image? Do NOT switch the amp off for the next ~20 s. Type YES"
        if ($ans -ne 'YES') { Write-Log "Aborted."; return }
    }

    Enter-Bootloader $sp
    for ($attempt = 1; $attempt -le 3; $attempt++) {
        try {
            Write-Log "Attempt ${attempt}: erasing and recording size/CRC (0x22)"
            $r = Invoke-Cmd $sp 1 0x22 ([byte[]]([BitConverter]::GetBytes([uint32]$img.Length) + [BitConverter]::GetBytes([uint32]$crc))) -ExtraMs 6000
            if (-not $r -or $r.Cmd -ne 0xA2) { throw "PROG_START_APP failed: $(if ($r) { 'cmd 0x{0:X2} {1}' -f $r.Cmd, (Hex $r.Data) } else { 'no reply' })" }
            $sw = [Diagnostics.Stopwatch]::StartNew()
            for ($off = 0; $off -lt $img.Length; $off += $Chunk) {
                $len = [Math]::Min($Chunk, $img.Length - $off)
                $part = New-Object byte[] $len; [Array]::Copy($img, $off, $part, 0, $len)
                $r = Invoke-Cmd $sp 1 0x26 $part -ExtraMs 800
                if (-not $r -or $r.Cmd -ne 0xA6) { throw "PROG_APP at offset $off failed: $(if ($r) { 'cmd 0x{0:X2} {1}' -f $r.Cmd, (Hex $r.Data) } else { 'no reply' })" }
                Write-Progress -Activity "Programming" -Status "$($off + $len) / $($img.Length) bytes" -PercentComplete (100 * ($off + $len) / $img.Length)
            }
            Write-Log ("Wrote {0} bytes in {1:N1} s" -f $img.Length, $sw.Elapsed.TotalSeconds)
            $a = Get-Crcs $sp 0x2A
            Write-Log ("Verify: size {0}, expected 0x{1:X8}, actual 0x{2:X8}" -f $a.Size, $a.Expected, $a.Actual)
            if ($a.Size -ne $img.Length -or $a.Expected -ne $crc -or $a.Actual -ne $crc) { throw "Verify failed" }
            break
        }
        catch {
            Write-Log "ERROR: $($_.Exception.Message)"
            if ($attempt -eq 3) { throw "Programming failed 3 times. The amp is still in the bootloader: do NOT power it off; re-run this script." }
            Start-Sleep -Milliseconds 500
            Connect-Node $sp | Out-Null
        }
    }
    Exit-Bootloader $sp $crc
    Write-Log "UPDATE OK."
}
finally { $sp.Close() }
