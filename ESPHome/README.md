# TW Amp ESPHome bridge

This is an ESPHome external component (`components/twamp`) plus a device config (`tw-amp.yaml`) for a **Super Mini ESP32-C6**. It connects the amp to Home Assistant over the amp's 3.3 V serial port (9600 8N1).

It needs the **2026 amp firmware** (`Code/trunk`, flashed 2026-11-28 or later). Older firmware has no standby, no deferred save, no signal/music vars, and sends at most one event per boot.

## Wiring

| ESP32-C6 Super Mini | Amp serial jack (4P4C) |
|---|---|
| GND | pin 1, GND |
| GPIO17 (labelled RX on the board), UART **TX**, open-drain | amp **RX** pin |
| GPIO16 (labelled TX on the board), UART **RX** | amp **TX** pin |
| 5 V / 3.3 V in | pin 4, **only on an amp modified to supply power there** (as this one is); otherwise leave it unconnected and use USB-C |

These are the defaults in `tw-amp.yaml`, for the jack the bridge uses on this amp. The board's TX/RX silkscreen refers to UART0's default pins, so it reads backwards here.

- **Power:** on this amp, pin 4 was modified to power the ESP through the 4P4C lead, so ground is shared through pin 1. On an unmodified amp, pin 4 is ~3 V through a BAT54 diode and can't power an ESP32: use USB-C, and still connect GND to pin 1.
- **Which jack:** the two jacks have **pins 2 and 3 swapped**. A lead wired for one jack is crossed in the other, and the bridge then gets no reply at all.
  - On COMM1, the amp TX is pin 2 and RX is pin 3; on COMM2 they are swapped.
  - Measured on 2026-12-06: the amp firmware answers on both ports. In the other jack the bridge only worked with TX and RX swapped in the config; the alternative pins are commented in the `uart:` block.
  - On this unit, the jack names in the old notes didn't match the firmware's UART numbering, so check pins 2/3 with a meter rather than trusting labels.
  - Plain telephone cords are often reversed; identify wires with a continuity meter.
- **Open-drain TX:** the ESP only ever pulls the line low; the amp has 1 kΩ pull-ups. A wrong jack or crossed lead then means silence, never two outputs fighting.
- **Logic levels:** both sides are 3.3 V, so no level shifter is needed:
  - the amp's RX input is diode-isolated with a pull-up;
  - the amp's TX output is open-drain with a 1 kΩ pull-up.
- **Two hosts:** you can keep a PC on one jack and the ESP on the other. Both get replies, and events go to every port a host has used.
- GPIO16/17 aren't strapping pins on the C6. ESPHome logs over USB (`hardware_uart: USB_SERIAL_JTAG`), so those pins are free.

## Home Assistant entities

| Entity | Type | Notes |
|---|---|---|
| Input | select | Optical, Coax 1, Coax 2, Analog |
| Volume | number (dB) | Defaults to −60 … +6 dB in 0.5 dB steps; set in YAML (the amp can go to +17.75). Uses the amp's *deferred-save* command, so dragging the slider doesn't wear the flash: the amp saves 2 s after the last change. |
| Bass / Treble | number (dB) | −18 … +18 |
| Power | switch | The amp's standby (DSP power-down + reset). The amp itself always powers up running; if you switched it off in HA, the bridge re-applies standby after an amp reset. |
| Mute | switch | Sets volume to mute (−951) and restores the previous volume. If that's unknown (e.g. after an ESP reboot), it restores `unmute_volume`. Setting a volume also unmutes. |
| Signal present | binary sensor | The S/PDIF receiver is decoding a stream (optical/coax only; off on the analog input). |
| Music present | binary sensor | Non-silent PCM audio. The amp holds it on for 1.5 s; the example YAML adds `delayed_off: 5s`. Still reported in standby, so HA can wake the amp. |
| Clip | binary sensor | TAS5508 latched clip flag, read and cleared each poll. It only fires near full power. |
| Amp link, Amp state, Amp firmware | diagnostics | Link up/down; Run, Standby, Init, …, Disconnected or Bootloader; firmware CRC fingerprint. |

Changes made on the amp itself (front-panel knob, a PC tool) arrive instantly as events. A full poll runs every `update_interval` (5 s) as a backup.

### Example: wake on music, sleep when idle

```yaml
automation:
  - alias: TW Amp on when music starts
    trigger: { platform: state, entity_id: binary_sensor.tw_amp_music_present, to: "on" }
    action: { service: switch.turn_on, target: { entity_id: switch.tw_amp_power } }
  - alias: TW Amp off after 20 min of silence
    trigger: { platform: state, entity_id: binary_sensor.tw_amp_music_present, to: "off", for: "00:20:00" }
    action: { service: switch.turn_off, target: { entity_id: switch.tw_amp_power } }
```

## Installing

### Home Assistant ESPHome add-on (Device Builder)

`tw-amp.yaml` fetches the component from this public repository (`external_components`, git source `https://github.com/robertturner/tw-amp`, path `ESPHome/components`), so nothing needs copying except the YAML and its secrets.

1. **+ New device → Import from file** (or create a device named `tw-amp`, then **Edit** and paste in `tw-amp.yaml`).
2. Under **Secrets**, add `wifi_ssid`, `wifi_password`, `fallback_password`, `ota_password` and `api_encryption_key`; `secrets.example.yaml` is a template.
   - For a board that is already flashed, the values must match the ones it was built with. Otherwise HA can't connect and wireless updates are refused.
   - ESPHome OTA is encrypted with `api_encryption_key` (`ota: encryption: {}`). `ota_password` is now only the password for the amp update page (`update_password`).
   - **Switching over (untested):** boards built before 2026-12-06 used an OTA password. Their log says "Encryption: offered, plaintext accepted", so the first encrypted wireless install should be accepted. If it's refused, put `password: !secret ota_password` back under `ota:` for that one install, or flash once over USB.
3. Run **⋮ → Validate** ("Cloning https://github.com/robertturner/tw-amp@master", then "Configuration is valid").
4. Install:
   - first flash over USB-C, using web serial or "Plug into this computer";
   - after that, **Install → Wirelessly**.
   - If the add-on can't find `tw-amp.local`, add `use_address: <ip>` under `wifi:`.
5. **Settings → Devices & services → + Add integration → ESPHome**: host = the board's IP, port 6053, and the `api_encryption_key`. This step works even where mDNS discovery doesn't reach HA.

The component is refreshed from `master` at most once a day (`refresh: 1d`). To develop locally, switch to the commented-out `type: local` source in `tw-amp.yaml`.

### Command line (this PC)

```powershell
cd "Z:\TW Amp\ESPHome"
python -m venv .venv
.venv\Scripts\pip install esphome
copy secrets.example.yaml secrets.yaml   # then edit it
.venv\Scripts\esphome run tw-amp.yaml
```

ESPHome 2026.11 downloads its own ESP-IDF (5.5.6) into `%LOCALAPPDATA%\esphome\Cache\idf`. It does **not** use the ESP-IDF v6.0 in `C:\esp`.
- On Windows its first ESP32-C6 build stopped with "Missing ESP-IDF tools: xtensa-esp-elf, dfu-util", even though the C6 doesn't use them. Install them into ESPHome's cache once:

```powershell
$c = "$env:LOCALAPPDATA\esphome\Cache\idf"; $env:IDF_TOOLS_PATH = $c; $env:IDF_PATH = "$c\frameworks\5.5.6"
& "$c\penvs\5.5.6\Scripts\python.exe" "$c\frameworks\5.5.6\tools\idf_tools.py" install xtensa-esp-elf dfu-util
```

### Troubleshooting

- `[wifi] No networks found` means no network **matching `wifi_ssid`** was found. It doesn't mean the radio is dead; check the SSID in `secrets.yaml`. A good scan lists the networks it heard under "Found networks".
- `[twamp] No reply from the amp`: check the TX/RX crossover, the shared GND, that the amp is powered, and that nothing else (e.g. CommsServer) is holding the bus in a bad state.
- After about a minute without Wi-Fi, the ESP starts a `tw-amp fallback` hotspot (password: `fallback_password`) with a captive portal at http://192.168.4.1.

## Updating the amp firmware through the ESP

The bridge programs the amp itself, through the amp's serial bootloader. No PC cable is needed.

1. Build the amp firmware (`Code/trunk/build.sh gcc15`, giving `build/gcc15/nu-tiny-m051.bin`), or use a saved image from `Code/trunk/bin/`.
2. Open **http://tw-amp.local/twamp**. Choose the `.bin`, enter the update password (`update_password`; the example YAML uses `ota_password` from `secrets.yaml`), then press **Upload and flash**.
3. Keep the amp switched on until the status says **Update OK** (about 16 s). The status and progress also appear in Home Assistant as *Amp update status* and *Amp update progress*.

**Bootloader dry run** enters the bootloader, checks the app CRC and starts the app again, with nothing erased (about 2 s). Use it to check the path before a real update.

From a PC:

```powershell
$pw = "<update password>"
Invoke-WebRequest -Method Post http://tw-amp.local/twamp/update -Headers @{ 'X-TWAmp-Password' = $pw } `
  -ContentType 'application/octet-stream' -InFile nu-tiny-m051.bin
# or: curl -H "X-TWAmp-Password: $pw" -H "Content-Type: application/octet-stream" --data-binary @nu-tiny-m051.bin http://tw-amp.local/twamp/update
Invoke-WebRequest http://tw-amp.local/twamp/status   # JSON: busy, progress, link, amp_firmware, status
```

How it works (`components/twamp/twamp_flash.cpp`):
- **Upload and checks:** the whole image is uploaded into the ESP's RAM and checked before anything on the amp is touched: size 1–64 KB, padded to a multiple of 4, and a vector table with the stack pointer in RAM and an in-image reset vector.
- **Sequence:** it then runs the sequence proven with `Code/tools/twamp-flash.ps1`:
  1. Check the bootloader CRC, then `RUN [01]`.
  2. Confirm the bootloader answers (node type 0x49).
  3. Erase with 0x22.
  4. Write 240-byte chunks with 0x26.
  5. Verify the CRC with 0x2A, then `RUN [00]`.
  6. Confirm the app is back with the new fingerprint.
- **Retries:** a failed write restarts from the erase, up to 3 times.
- **Polling:** the bridge's normal polling pauses during the update and resumes afterwards.
- **Power:** this amp boots from APROM, so losing **power** between the erase and the final check leaves it with no app (recovery needs SWD). A failed *transfer* is recoverable: the amp waits in its bootloader, so upload again.

Measured on the amp on 2026-11-29: dry run 2.3 s; full update of an 11,080-byte image 16.1 s.

## Testing

`tools/e2e_test.py` drives the bridge through the ESPHome native API, the same interface Home Assistant uses. It changes treble, volume, mute and power, checks each one, and restores them:

```powershell
& "$env:USERPROFILE\.venvs\esphome\Scripts\python.exe" tools\e2e_test.py --host tw-amp.local --secrets secrets.yaml
```

## Living alongside PC firmware updates

- The bridge **never broadcasts Reset Address**. That would knock a PC flasher's session off the amp. It only sends Enumerate, which an already-addressed amp answers with "already enumerated".
- If the bridge finds the amp's **bootloader** (node type 0x49, or "unknown command" replies), it goes quiet and retries every 30 s, so `Code/tools/twamp-flash.ps1` on the other port isn't disturbed.
  - Set `bootloader_auto_run: true` to have the bridge restart the amp app instead. That's useful if the firmware's crash-to-bootloader safety net ever trips while nobody is at the PC.
- For a firmware update, unplugging the ESP is still the most conservative option.

## Protocol notes

The full reference is `TW Amp Serial Protocol.md`. The bridge:
- keeps one request outstanding at a time, with a 300 ms timeout after the frame has gone out;
- re-enumerates after 3 consecutive timeouts;
- subscribes to all six events (input, volume, bass, treble, signal, music) after every connect;
- coalesces volume changes to the latest value;
- reads the clip flag with an I²C pass-through of TAS5508 register 0x01 and clears it by writing the register.
