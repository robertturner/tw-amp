# TW Amp – Serial Control Protocol Reference

Reverse-documented from the firmware source in `Code/trunk` (Nuvoton M0516, Cortex-M0). The latest app source (11 Sep 2013) matches the newest binary, `bin/nu-tiny-m051 11.09.2013.bin`.
Key files: `bms_comms.cpp/.h` (framing and addressing), `cmdProc.cpp` (commands), `params.h` (parameter table), `ampCtrl.cpp` (how parameters reach the TAS5508/CS8416), `Bootloader/bootMain.cpp`, `arm_cm0/m051/firmware_updater.*`.

The protocol is a reused "BMS" (battery-management) daisy-chain protocol: a master at address 0, slaves get addresses by enumeration, and packets not meant for a node are forwarded out its other UART.

---

## 1. Physical layer

| Item | Value |
|---|---|
| Ports | **COMM1** = UART0 (upstream/master side), **COMM2** = UART1 (downstream/daisy-chain). Both ports accept commands. |
| Format | **9600 baud, 8N1**, no flow control. Hard-coded in both the app and the bootloader. The clock is the internal 22.1184 MHz RC, so the baud divisor is exact; RC tolerance is about ±1–3 %. |
| Levels | **3.3 V TTL**, *not* RS-232. |
| Connector | Rear board P005/P006: **4P4C modular jacks (RJ11-style)**. The PCB footprint is `JACK1.27-2H4E`, and the BOM lists a "4P4C modular jack and plugs". Footprint pins 1–4 are the jack contacts 1–4. |

**COMM1 (P005) pinout** (from `PCBs/DAmp3_rear.pdf`):

| Pin | Signal | Circuit |
|---|---|---|
| 1 | GND | |
| 2 | **TX out** (amp → host) | Open-drain style: the MCU pulls low through a BAT54; high is a 1 kΩ pull-up to 3.3 V |
| 3 | **RX in** (host → amp) | The host can only pull low, through a BAT54; the line idles high on a 1 kΩ pull-up. Driving it high just reverse-biases the diode, so a 5 V TTL driver is safe. |
| 4 | +3.3 V out | Through a BAT54, so about 3.0 V. Use it for logic reference or pull-ups only. **Don't power an ESP32 from it.** |

**Cables:** ordinary telephone cords are usually *reversed* (pin 1↔4, 2↔3). A reversed cord between two amps would put GND against +3.3 V, so use straight-through 4P4C cords. When cutting a cord for a breakout, identify the wires with a continuity meter, not by colour.

> **Measured 2026-11-28:** the USB-TTL cable that the handoff describes as being on COMM1 is actually decoded by the firmware's **UART1**: requests reach `TxDecode`, and replies go back out of UART1. Either the cable is in COMM2, or the jack-to-UART mapping above is swapped. Commands and replies work on either port, and the 2026 firmware sends events to whichever port the host uses. Check this against the schematic before relying on the jack names.

**COMM2 (P006)** has the same parts but **pins 2 and 3 are swapped** (2 = RX in, 3 = TX out), so a straight 1:1 cable runs COMM1 of one amp to COMM2 of the next.

Compatibility:
- ESP32, or a 3.3 V USB-UART: wire straight across (host TX → pin 3, host RX ← pin 2, GND ↔ pin 1). The amp's low level is about 0.3–0.4 V because of the Schottky drop, which is fine.
- 5 V USB-UART: works. The amp's high level is 3.3 V, which meets 5 V TTL V_IH.
- **RS-232 (±12 V): never connect directly.** A negative voltage forward-biases the input diode and drives the MCU pin below ground.

---

## 2. Framing

```
[0x00 ×8]  0x7D  DEST SRC ID CMD  DATA…  CRC8  0x7E
 preamble  START  <-------- escaped -------->  END
```

| Field | Meaning |
|---|---|
| preamble | The firmware always sends 8 × `0x00` first. The parser ignores bytes outside a frame. The zeros wake the bootloader from deep sleep (it wakes on an RX falling edge and loses the first byte), so **always send the preamble**. |
| `0x7D` | START. Any `0x7D` seen resets the parser. |
| DEST | Destination address. `0x00` = master (host), `0xFF` = broadcast, `0xFE` = "next node" (used only for enumeration), `0xFD` = unaddressed |
| SRC | Sender address. **App commands are only processed when SRC = 0x00.** |
| ID | Packet ID, `0x01–0x7F` for requests. A response echoes `ID | 0x80`. |
| CMD | Command. A response echoes `CMD | 0x80`. Bit `0x40` = "forward flag" (chain use only, leave it clear). |
| DATA | 0…~635 bytes (the RX buffer is 640 bytes). **All multi-byte values are little-endian.** |
| CRC8 | CRC-8/MAXIM (Dallas 1-Wire): reflected poly `0x8C`, init `0x00`, no final XOR. Computed over DEST…last DATA byte, *unescaped*. |
| `0x7E` | END |

**Escaping:** any byte `0x7D`–`0x7F` between START and END (CRC included) is sent as `0x7F, (byte − 0x70)`. So `0x7D→7F 0D`, `0x7E→7F 0E`, `0x7F→7F 0F`.

> The header comment in `bms_comms.cpp` says START = 0x55 and leaves out SRC. That comment is out of date; the code uses 0x7D and includes SRC.

**Error reply:** `CMD = 0xB0` (FAIL | 0x80) with 1 data byte:
`0x01` unknown command, `0x02` wrong usage (bad length or value), `0x03` out of memory (frame too long), `0x04` enumeration address fail.
Bad CRCs and malformed frames are **silently dropped**, so the host needs a timeout and retry.

---

## 3. Addressing / session start (mandatory)

On every reset the amp starts **unaddressed (0xFD) and ignores all app commands**. A frame sent to address 1 while the amp is unaddressed gets no reply; it is forwarded out COMM2. The host must enumerate first:

| Step | Frame (hex, preamble omitted) |
|---|---|
| Enumerate → take address 1: `DEST=FE, CMD=01, DATA=[00, 01]` | `7D FE 00 01 01 00 01 1B 7E` |
| Reply: `CMD=81, DATA=[nodeType, sig32]` | e.g. `7D 00 01 81 81 09 78 56 34 12 EE 7E` |

- nodeType `0x09` = TW Amp application, `0x49` = TW Amp **bootloader**.
- sig32 = the expected CRC32 of the running app image. It works as a firmware-version fingerprint.
- If the amp already has an address ≥ the one requested, it replies FAIL `0x04`. Treat that as "already enumerated", or send **Reset Address** first: `CMD=02` to `DEST=FF`, no data, no reply: `7D FF 00 07 02 39 7E`.

**Recommended host strategy:** send Reset Address (broadcast), then Enumerate. Repeat this whenever a request times out, because a watchdog reset or power blip silently drops the address.

---

## 4. Application commands (node type 0x09)

All commands are addressed (not broadcast) and are request/response. Only send the next request after the response or a timeout: the firmware processes commands *inside the UART interrupt*, and flash writes stall it for tens of milliseconds.

| CMD | Name | Request data | Response data |
|---|---|---|---|
| `0x01` | Enumerate | `[hop, newAddr]` (use `[00, addr]`) | `[type u8][sig u32]` |
| `0x02` | Reset address | none | none (no reply if broadcast) |
| `0x12` | Get incrementing value (ping) | none | `[u8]` (increments each call) |
| `0x13` | Set incrementing value | `[u8]` | `[u8]` |
| `0x14` | Get user data | `[u16 wordAddr]` 0–1023 | `[u32]` from data flash at 0x1F000 + 4·addr (0 = app size, 1 = app CRC, 2 = boot size, 3 = boot CRC, 128 = param count, 129 = param CRC, 130+ = raw params) |
| `0x15` | **Get param** | `[u16 index]` | `[i32 value][u16 index][u16 qType]` |
| `0x16` | **Set param** (persists to flash) | `[i32 value][u16 index]` | none (empty ack). The value may be clamped, so read it back with Get. |
| `0x17` | Get number of params | none | `[u16]` (10) |
| `0x18` | Get var (live status) | `[u16 index]` | `[i32 value][u16 index][u16 qType]` |
| `0x19` | Get number of vars | none | `[u16]` (6) |
| `0x1A` | **I²C pass-through** | `[addr8][txLen][rxLen][tx…]` | `[status][rx…]` |
| `0x1B` | Clear error counters | none | none |
| `0x1C` | Force IO (debug) | `[pin][0/1]` | none |
| `0x1D` | Force UI event | `[eventMask u8]` | `[pending u8]` |
| `0x1E` | **Event subscription** | `[u16 mask][u16 delayMs]`, or empty to read | `[u16 mask][u16 delayMs]` |
| `0x1F` | **Set param, deferred save** *(2026 firmware)* | `[i32 value][u16 index]`, as 0x16 | none (empty ack). Applied at once; flash is written after 2 s with no further change. Use it for sliders. |
| `0x20` | **Standby** *(2026 firmware)* | none = query; `[01]` = standby; `[00]` = run | `[u8 requested]`. Var 2 (amp state) reads 5 once standby has been reached. Not persisted, so the amp always powers up running. |
| `0x21` | Start bootloader update | `[u32 size][u32 crc32]` | none |
| `0x25` | Bootloader data chunk | data (multiple of 4) | none |
| `0x29` / `0x2A` | Read CRC boot / app | none | `[u32 size][u32 expectedCrc][u32 actualCrc]` |
| `0x2B` | Run | none = query → `[0=app, 1=boot]`; `[01]` = jump to bootloader (reply `[1]` if the bootloader CRC is OK, then resets); `[00]` = no-op | `[u8]` |

### 4.1 Parameters (persistent, in data flash)

`value` is an `i32`. `qType` is the fixed-point scale: q0 = integer, q2 = units of 0.25.

| Idx | Name | q | Range / meaning | Default |
|---|---|---|---|---|
| 0 | `INPUT_SRC` | 0 | 0 = optical (TORX173, rxp0), 1 = coax SPDIF1 (rxp1), 2 = coax SPDIF2 (rxp2), 3 = analog Aux (PCM1802). Clamped to 0–3. | 0 |
| 1 | `VOLUME_DB` | 2 | **¼ dB units**, 0 = 0 dB. Range −951…+71, i.e. mute…+17.75 dB. The TAS5508 master register gets `0x48 − value`, and −951 = register 0x3FF = mute. | see bug B1 |
| 2 | `AMP_BASS` | 0 | dB, −18…+18 (TAS5508 tone index = 0x12 − value) | 0 |
| 3 | `AMP_TREBLE` | 0 | dB, −18…+18 | 0 |
| 4 | `UI_TONE_TIMEOUT_MS` | 0 | how long the front-panel bass/treble edit mode lasts | 5000 |
| 5 | `DEBOUNCE_MS` | 0 | encoder/button debounce | 4 |
| 6 | `VOL_DB_STEP` | 2 | encoder step size (¼ dB units, min 1 = 0.25 dB) | 8 (2 dB) |
| 7 | `VOL_STEP_OFFSET` | 0 | number of encoder steps above 0 dB | 2 |
| 8 | `AUTOMUTE_SPDIF_INPUT` | 0 | TAS5508 reg 0x14 value used for digital inputs | 0x0F |
| 9 | `AUTOMUTE_ANALOG_INPUT` | 0 | reg 0x14 value used for the analog input | 0xDF |

The encoder volume table has 15 steps: mute, then −22 … +4 dB in 2 dB steps (with the defaults).

Example, set the volume to −20 dB (value −80):
`7D 01 00 03 16 B0 FF FF FF 01 00 4D 7E`. Get the volume: `7D 01 00 02 15 01 00 8B 7E` → reply `… 95 B0 FF FF FF 01 00 02 00 FA 7E`.
Select analog: `7D 01 00 04 16 03 00 00 00 00 00 F7 7E`.

### 4.2 Vars (read-only, live)

| Idx | Var | Meaning |
|---|---|---|
| 0 | I²C comms error count | increments each time the amp re-initialises after an I²C failure |
| 1 | soft error count | |
| 2 | amp state | 0 Init, 1 Start, 2 **Run**, 3 CommError, 4 SoftError, 5 Standby *(2026 firmware)* |
| 3 | UI state | 0 Init, 1 Normal, 2 BassEdit, 3 TrebleEdit, 4 SoftError |
| 4 | amp FSM timer (ms) | |
| 5 | UI FSM timer (ms) | |
| 6 | **signal present** *(2026 firmware)* | 1 = the CS8416 decodes a coherent S/PDIF stream (the PCM, IEC61937 or DTS bit is set in reg 0x0B); 0 = none; −1 = unknown (analog input selected, or amp not in Run/Standby). Changes need 300 ms. |
| 7 | **music present** *(2026 firmware)* | 1 = PCM and not digital silence (DGTL_SIL: ≥ 2047 identical samples ≈ 43 ms); 0 = silent or no stream; −1 = unknown. Goes on after 200 ms, off after 1.5 s of silence. |
| 8 | CS8416 format byte *(2026 firmware)* | raw reg 0x0B from the last 100 ms poll, −1 if not polled |

Vars 6–8 are polled from the CS8416 every 100 ms in **Run and Standby**. The CS8416 keeps running in standby, so a host can wake the amp when music starts. Get number of vars (0x19) returns 9.

### 4.3 Events (amp → host, unsolicited)

`0x1E` with `[mask][delayMs]` turns on push notifications. Mask bits: 0 = input, 1 = volume, 2 = bass, 3 = treble, plus in the 2026 firmware 4 = signal present and 5 = music present (value 1/0/−1, sent on each debounced change). The amp then sends a *request* frame to the host: `DEST=00, CMD=1E, DATA=[u16 eventIdx][i32 value]`, coalesced by `delayMs`. The subscription is held in RAM only and must be re-sent after every reset. Example: `7D 01 00 05 1E 0F 00 32 00 50 7E` (all four events, 50 ms).
**Only the first event after boot is delivered. See bug B2.**

### 4.4 I²C pass-through (0x1A)

Addresses are in 8-bit (write) form, as the firmware uses them: **TAS5508 = 0x36**, **CS8416 = 0x2A**. Response status byte: 0 OK, 1 busy, 2 not initialised, 3 timeout, 4 arbitration lost, 5 bus error, 6 NACK, 7 bad arguments.
This gives full access to the DSP and the receiver:
- CS8416 reg 0x0B (format detect: PCM / DTS / digital silence / 96 kHz) and 0x0C (receiver errors / unlock) give "signal present" and "lock" status. Example read of 0x0B: `7D 01 00 08 1A 2A 01 01 0B 07 7E`.
- TAS5508 reg 0x02 (error status), 0x0F (soft mute), 0xD9 (master volume, 4 bytes `00 00 hi lo`), plus loudness, biquad EQ, DRC and per-channel volume.
- Changes made this way are **not persisted** and **don't wear the flash**. They are lost whenever the amp re-initialises (CommError → Init re-applies the stored params), and Get param won't show them.
- Keep `rxLen` small (≤ 32). The response buffer sits on a 280-byte stack inside an interrupt.

### 4.5 Force IO (0x1C), debug only, never expose in a UI

pin 0 = TAS5508 RESET, 1 = AMP_PDN, 2 = analog ADC PDN, 3 = input mux select, 4 = **PBTL relay**. Switching BTL↔PBTL with speakers connected can damage the output stage or the speakers.

### 4.6 Force UI event (0x1D)

Simulates front-panel input: `0x10` = encoder forward (one volume step up the table), `0x20` = back, `0x08` = button (cycles bass → treble edit), `0x01/02/04` = refresh. Each step is a Set param, so it writes flash.

---

## 5. Bootloader and firmware update

**Yes, there is a serial bootloader.** It lives in **LDROM** (4 KB at 0x100000; binary `Code/trunk/Bootloader/bin/twamp_boot1.bin`, 3984 bytes). It speaks the same framing on both COMM ports at 9600 and enumerates as node type **0x49**.

Memory map: app (APROM) at 0x0000–0xFFFF; data flash page 0x1F000 holds app/boot size+CRC; page 0x1F200 holds the parameters. An app update does **not** erase the parameters.

**Boot behaviour**
- If CONFIG0 is set to boot from LDROM: at power-on the bootloader waits about 1 s. A valid frame in that window (for example an Enumerate) keeps it resident. Otherwise, if the app CRC is valid, it jumps to the app. **If the app CRC is bad, it stays in the bootloader**, so a failed update can be recovered.
- From the running app: `RUN [01]` (`CMD=2B`) → the app checks the bootloader CRC, replies `[1]`, and resets into the bootloader. The bootloader then stays put until told `RUN [00]`.
- **Measured on this unit (2026-11-28):** LDROM holds the bootloader (3984 bytes, CRC `0x2B9C145C`, valid). After a power cycle the **app** answers first, so CONFIG0 boots from **APROM**. App → bootloader (`RUN [01]`) → app (`RUN [00]`) round trips work. The 2026 firmware's HardFault handler restarts into the bootloader, so a crashing build stays recoverable over serial.
- **Originally unknown:** whether this unit's CONFIG0 boots from LDROM, and whether LDROM was ever programmed. Check with `CMD=29` (read boot CRC) from the app: size ≈ 3984 with expected = actual means the bootloader is present. CONFIG0 itself can only be read with the Nu-Link ICP tool (`Code/Programming/Nuvoton ICP_Programming_Tool_V1.22.6040.zip`). If CONFIG0 boots from APROM, updates still work through `RUN [01]`, but an interrupted update leaves the amp unbootable until it is reflashed over SWD.

**App update sequence (talking to the bootloader, type 0x49)**
1. (From the app) `2B [01]` → wait for the reset → Reset Address + Enumerate → confirm type `0x49`.
2. `22 [u32 size][u32 crc32]` (PROG_START_APP). The bootloader erases the APROM pages that cover `size` and records size and CRC. Allow a few seconds for the reply.
3. `26 [chunk]` (PROG_APP), repeated. **Chunks are written sequentially with no address field.** Never resend a chunk: on any lost reply or error, restart from step 2. Chunks must be a multiple of 4 bytes. Use 240 bytes, the original EVLib `ChunkSize`; this was verified at 46/46 frames on the real bootloader. `Code/tools/twamp-flash.ps1` implements the whole sequence and has a `-DryRun` mode.
4. `2A` → check that `actualCrc == expectedCrc`.
5. `2B [00]` → the bootloader re-checks the CRC, replies `[1]`, and starts the app.

Image rules: the `.bin` file starts at 0x0. Pad it to a multiple of 4 with `0xFF` and use the padded length as `size`. CRC32 = poly 0xEDB88320, init 0xFFFFFFFF, **no final XOR** (= `zlib.crc32(data) ^ 0xFFFFFFFF`). A 9 KB image takes about 10–15 s at 9600 baud.

The app also implements a bootloader self-update (`21`/`25`). If it is interrupted, the bootloader is lost, and with CONFIG0 booting from LDROM the amp is bricked until ICP. Avoid it.

There is no authentication: anything on the serial line can reflash the amp.

The original Windows tools (`Code/PC apps`, C# .NET 4.5, x86) are:
- **CommsServer.exe**, a console app that owns the COM port. It reads the port and baud from `HKLM\SOFTWARE\TWAmp` (default COM1 / 9600) and exposes a WCF service at `net.tcp://localhost/TWCommsServer`.
- **TWAmpRemote.exe**, a WinForms client that connects to CommsServer. Its Comms Config dialog sets the COM port and baud and runs Enumerate. Its "Dev Cmds" window does get/set param, get var, user data, I²C transfer, events and force UI event.

The protocol and the app programmer (`BmsProc.StartProgApp`) are in the **EVLib** source folder (`EVLib/Bms/BmsProc.cs`, `BmsMaster.cs`, `Transports/EscapingTransport.cs`). Neither app exposes the firmware-update function in its UI.

---

## 6. Firmware bugs and limitations that matter for remote control

| # | Issue | Impact | Workaround / fix |
|---|---|---|---|
| B1 | `paramDefaults[VOLUME_DB] = 0x3FF` (a register value, not dB). On first boot or after parameter corruption it clamps to **+71 = +17.75 dB, maximum gain**. | Very loud start after a param reset. | Fix: set the default to e.g. −80 (−20 dB) in `params.h`. |
| B2 | Events use `SendCmd()`, which refuses to send while `txId_m != 0`. Nothing ever clears it on the slave (`ResetMaster()` is never called). | **Only one event per boot.** Later events are silently dropped. | Poll with Get param (e.g. every 1–2 s), or fix in firmware by sending events with `RxRespond`-style framing, or clear `txId_m` after sending. |
| B3 | Every Set param erases and rewrites a whole flash page. | Flash wear (M051 data-flash endurance is finite; check the datasheet). A volume slider dragged in Home Assistant can send dozens of writes. | Debounce on the host (send only the final value after ~0.5 s idle). For live slider tracking, write TAS5508 reg 0xD9 through I²C pass-through and persist with Set param later. Firmware fix: a "set without save" command plus a deferred save. |
| B4 | `setParam32` checks `index > numParams` instead of `>=`. | Set param with **index 10** reads past the handler table (it can call a garbage function pointer) and overwrites the stack. | Never send index ≥ 10. Fix: use `>=`. |
| B5 | No power or standby command. `PSU_CTRL` (P1.1) is defined in `hardware.h` but never driven. | HA can't switch the amp on or off. | Mute (volume −951, or TAS5508 soft-mute reg 0x0F through I²C), or a firmware addition. |
| B6 | Commands, I²C transfers and flash writes all run inside the UART ISR. The encoder path does the same from SysTick. | Lockstep request/response is required. A front panel and serial used at the same moment could race. | Host: one outstanding request at a time, timeout of about 300 ms. |
| B7 | The front-panel LED code is stubbed (`// Update LEDs`). The encoder and button on IO1–IO3 *are* implemented. | | |

### 6.1 Fixed in the 2026 firmware (GCC 15 build)

The fingerprint (`sig32`) changes with every build, so read it from Enumerate to tell which firmware is running.

| # | Fix |
|---|---|
| B1 | The default volume is −20 dB (−80). This only applies after a parameter reset; stored values are kept. |
| B2 | Every event is delivered, not only the first per boot. Events go out of **every port a host has sent a request on**, so a PC on one jack and the ESP bridge on the other both see changes. The old firmware always used UART0, so a host on the other port never saw any. Events are sent from the main loop only while no request is half received, with that port's UART interrupt masked for the ~20 ms of the frame. The event flags are updated atomically. A host request that arrives during an event waits in the 16-byte RX FIFO. |
| B3 | Parameters live in a RAM copy. Flash is written from the main loop only, never from an interrupt: `0x16` writes on the next 1 ms tick, while `0x1F` and the front-panel encoder write after 2 s idle. A Set to the value already stored writes nothing. Get param reads the RAM copy, so it reflects a deferred value straight away. |
| B4 | Indexes ≥ 10 are rejected with FAIL `02`. Get param's `qType` lookup is bounded too. |
| B5 | Standby (`0x20`): TAS5508 power-down (soft mute), then after 100 ms the TAS5508 reset and the ADC power-down. Waking re-runs Init → Start → Run, which re-applies input, tone and volume. `PSU_CTRL` (P1.1) is still not driven. |
| — | I²C pass-through: `rxLen` > 32 is rejected with FAIL `02` (it sized a VLA on the ISR stack). |
| — | The flash command word (`FMC->ISPCMD`) is built from zero, where it used to come from uninitialised stack. |
| — | If flash holds more params than the firmware knows, the load no longer overruns a stack array. |
| — | Button debounce: the debounce time was being stored in the encoder's counter (a typo). |
