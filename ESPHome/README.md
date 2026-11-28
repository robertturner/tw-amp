# TW Amp ESPHome bridge

This is an ESPHome external component (`components/twamp`) plus a device config (`tw-amp.yaml`) for a **Super Mini ESP32-C6**. It connects the amp to Home Assistant over the amp's 3.3 V serial port (9600 8N1).

It needs the **2026 amp firmware** (`Code/trunk`, flashed 2026-11-28 or later). Older firmware has no standby, no deferred save, no signal/music vars, and sends at most one event per boot.

## Wiring

| ESP32-C6 Super Mini | Amp serial jack (4P4C) |
|---|---|
| GND | pin 1, GND |
| GPIO16 (labelled TX) | amp **RX** pin |
| GPIO17 (labelled RX) | amp **TX** pin |
| — | pin 4 (~3 V out): **leave unconnected**; it can't power an ESP32 |

- Power the ESP32 from its own USB-C supply.
- Both sides are 3.3 V logic, so no level shifter is needed:
  - the amp's RX input is diode-isolated with a pull-up, so the ESP can only pull it low;
  - the amp's TX output is open-drain with a 1 kΩ pull-up.
- **Which jack:** on COMM1 the amp TX is pin 2 and RX is pin 3. On COMM2 they are swapped (pin 3 TX, pin 2 RX). The bridge works on either port.
  - On this unit, the USB-TTL cable that was "on COMM1" turned out to be on the firmware's UART1, so check pin 2/3 with a meter rather than trusting the jack names.
  - Plain telephone cords are often reversed; identify wires with a continuity meter.
- You can keep a PC on one port and the ESP on the other. Both get replies, and events go to whichever host spoke last. Note that the bridge's polling makes it the host that "spoke last" most of the time.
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

### Home Assistant ESPHome add-on

1. Copy `ESPHome/components/` to `/config/esphome/components/`, so you end up with `/config/esphome/components/twamp/__init__.py` and the rest.
2. Copy `tw-amp.yaml` to `/config/esphome/`. Put its secrets (`wifi_ssid`, `wifi_password`, `fallback_password`, `ota_password`, `api_encryption_key`) in the add-on's `secrets.yaml`; `secrets.example.yaml` is a template.
3. Install. The first flash goes over USB-C (web serial or the add-on's "Plug into this computer"); after that, use OTA.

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
