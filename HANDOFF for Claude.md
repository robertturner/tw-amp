# TW Amp – handoff for Claude Code

Project root: `Z:\TW Amp`. Start by reading `Z:\TW Amp\TW Amp Serial Protocol.md`. It is the full protocol reference, reverse-documented from the firmware source; trust the code over the source comments.

## What this is
A home-built class-D amplifier with no front panel. It is controlled over a 3.3 V TTL serial port.
- MCU: Nuvoton M0516 (Cortex-M0). Firmware is in `Code\trunk`, built with arm-none-eabi-gcc and make. The latest source (Sep 2013) matches `bin\nu-tiny-m051 11.09.2013.bin`.
- DSP: TAS5508 (I²C 0x36, 8-bit address). S/PDIF receiver: CS8416 (0x2A). ADC: PCM1802. Power stage: TAS5624.
- Serial bootloader in LDROM: `Code\trunk\Bootloader`.
- Schematics and PCBs (Altium) are in `PCBs\`. `PCBs\DAmp3_rear.pdf` has the COMM jacks.

## Confirmed working (on the real amp)
- A USB-TTL UART on the rear **COMM1** jack (4P4C/RJ11-style; pin 1 = GND, 2 = amp TX, 3 = amp RX, 4 = ~3 V out, do not use) at **9600 8N1**.
- The original Windows tools in `Code\PC apps` (C#, .NET 4.5, x86):
  - `CommsServer\bin\Debug\CommsServer.exe` owns the COM port. Run it as admin, because it stores the port and baud in `HKLM\SOFTWARE\TWAmp`.
  - `TWAmpRemote\bin\Debug\TWAmpRemote.exe` is the GUI client. Its Comms Config dialog connects to the server and runs Enumerate; File → Dev Cmds has get/set param, vars, I²C, events.
  - The protocol and app-programmer code are in `Code\PC apps\EVLib` (`Bms\BmsProc.cs`, `BmsMaster.cs`, `Transports\EscapingTransport.cs`).

## Protocol in one paragraph
Frame: 8×`00` preamble, then `7D | DEST SRC ID CMD DATA… | CRC8 | 7E`. Bytes 7D–7F are escaped as `7F, b-0x70`. CRC is CRC-8/MAXIM (poly 0x8C reflected, init 0) over the unescaped DEST..DATA. Values are little-endian. A reply has ID|0x80 and CMD|0x80; FAIL = CMD 0xB0. The amp boots **unaddressed** and ignores commands until it is enumerated: `7D FE 00 01 01 00 01 1B 7E` gives it address 1. Main commands: 0x15 Get param / 0x16 Set param (persisted to flash). Params: 0 = input (0 optical, 1/2 coax, 3 analog), 1 = volume in ¼ dB (−951 = mute … +71), 2/3 = bass/treble ±18 dB. 0x18 = get var (amp state), 0x1A = raw I²C pass-through, 0x1E = event subscribe. Firmware update goes through the bootloader (node type 0x49), with CRC32 and no final XOR. Details are in the protocol doc.

## Known firmware bugs (see section 6 of the protocol doc)
- B1: the default volume after a param reset is +17.75 dB.
- B2: only the first push event per boot is sent, so poll instead.
- B3: every Set param erases a flash page, so debounce volume writes.
- B4: Set param with index 10 corrupts memory.
- B5: there is no power/standby command.

## Goals
1. A host app on the PC (replacing the old WCF tools) to control input, volume, bass and treble over serial.
2. Then an ESP32 bridge (ESPHome custom UART component, or native firmware) to expose the amp to **Home Assistant**. Send one request at a time, use a ~300 ms timeout, re-enumerate on timeout, poll params every 1–2 s, debounce volume.
3. Later, firmware fixes for B1–B5 and a "set without save" volume command, flashed through the serial bootloader once its presence is confirmed (cmd 0x29 reports bootloader size and CRC). The Nu-Link ICP tool is in `Code\Programming` as a fallback.

## Cautions
- Never expose Force IO (0x1C) in a UI. Pin 4 switches the BTL/PBTL relay.
- Don't use the bootloader self-update (0x21/0x25). It can brick the amp.
- Plain telephone cords are often reversed (pin 1↔4). Use straight-through cords between amps.
