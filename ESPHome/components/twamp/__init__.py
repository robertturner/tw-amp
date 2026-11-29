"""TW Amp: ESPHome bridge for the home-built TW Amp (Nuvoton M0516 + TAS5508) over 3.3 V TTL serial.

All entities are optional and configured under the hub:

    twamp:
      uart_id: amp_uart
      input:   {name: Input}
      volume:  {name: Volume}
      ...
"""

import esphome.codegen as cg
from esphome.components import binary_sensor, number, select, sensor, switch, text_sensor, uart, web_server_base
from esphome.components.web_server_base import CONF_WEB_SERVER_BASE_ID
import esphome.config_validation as cv
from esphome.const import (
    CONF_ID,
    CONF_MAX_VALUE,
    CONF_MIN_VALUE,
    CONF_STEP,
    DEVICE_CLASS_CONNECTIVITY,
    DEVICE_CLASS_PROBLEM,
    DEVICE_CLASS_RUNNING,
    DEVICE_CLASS_SOUND,
    ENTITY_CATEGORY_DIAGNOSTIC,
    STATE_CLASS_MEASUREMENT,
    UNIT_DECIBEL,
    UNIT_PERCENT,
)

CODEOWNERS = []
DEPENDENCIES = ["uart", "network"]
AUTO_LOAD = ["binary_sensor", "number", "select", "sensor", "switch", "text_sensor", "web_server_base"]

CONF_INPUT = "input"
CONF_VOLUME = "volume"
CONF_BASS = "bass"
CONF_TREBLE = "treble"
CONF_POWER = "power"
CONF_MUTE = "mute"
CONF_CONNECTED = "connected"
CONF_SIGNAL_PRESENT = "signal_present"
CONF_MUSIC_PRESENT = "music_present"
CONF_CLIP = "clip"
CONF_AMP_STATE = "amp_state"
CONF_FIRMWARE = "firmware"
CONF_BOOTLOADER_AUTO_RUN = "bootloader_auto_run"
CONF_UNMUTE_VOLUME = "unmute_volume"
CONF_UPDATE_PAGE = "update_page"
CONF_UPDATE_PASSWORD = "update_password"
CONF_UPDATE_STATUS = "update_status"
CONF_UPDATE_PROGRESS = "update_progress"

INPUT_OPTIONS = ["Optical", "Coax 1", "Coax 2", "Analog"]

twamp_ns = cg.esphome_ns.namespace("twamp")
TWAmp = twamp_ns.class_("TWAmp", cg.PollingComponent, uart.UARTDevice)
TWAmpInputSelect = twamp_ns.class_("TWAmpInputSelect", select.Select)
TWAmpNumber = twamp_ns.class_("TWAmpNumber", number.Number)
TWAmpSwitch = twamp_ns.class_("TWAmpSwitch", switch.Switch)
NumberKind = twamp_ns.enum("NumberKind", is_class=True)
SwitchKind = twamp_ns.enum("SwitchKind", is_class=True)


def _validate_range(config):
    if config[CONF_MIN_VALUE] >= config[CONF_MAX_VALUE]:
        raise cv.Invalid("min_value must be below max_value")
    return config


VOLUME_SCHEMA = cv.All(
    number.number_schema(TWAmpNumber, unit_of_measurement=UNIT_DECIBEL, icon="mdi:volume-high").extend(
        {
            # The amp accepts -237.5 .. +17.75 dB (1/4 dB steps). Keep the top end modest by default.
            cv.Optional(CONF_MIN_VALUE, default=-60.0): cv.float_range(min=-237.5, max=17.75),
            cv.Optional(CONF_MAX_VALUE, default=6.0): cv.float_range(min=-237.5, max=17.75),
            cv.Optional(CONF_STEP, default=0.5): cv.float_range(min=0.25, max=10.0),
        }
    ),
    _validate_range,
)

TONE_SCHEMA = number.number_schema(TWAmpNumber, unit_of_measurement=UNIT_DECIBEL, icon="mdi:tune-vertical")

CONFIG_SCHEMA = (
    cv.Schema(
        {
            cv.GenerateID(): cv.declare_id(TWAmp),
            cv.Optional(CONF_INPUT): select.select_schema(TWAmpInputSelect, icon="mdi:import"),
            cv.Optional(CONF_VOLUME): VOLUME_SCHEMA,
            cv.Optional(CONF_BASS): TONE_SCHEMA,
            cv.Optional(CONF_TREBLE): TONE_SCHEMA,
            cv.Optional(CONF_POWER): switch.switch_schema(TWAmpSwitch, icon="mdi:power"),
            cv.Optional(CONF_MUTE): switch.switch_schema(TWAmpSwitch, icon="mdi:volume-off"),
            cv.Optional(CONF_CONNECTED): binary_sensor.binary_sensor_schema(
                device_class=DEVICE_CLASS_CONNECTIVITY, entity_category=ENTITY_CATEGORY_DIAGNOSTIC
            ),
            cv.Optional(CONF_SIGNAL_PRESENT): binary_sensor.binary_sensor_schema(
                device_class=DEVICE_CLASS_RUNNING, icon="mdi:waveform"
            ),
            cv.Optional(CONF_MUSIC_PRESENT): binary_sensor.binary_sensor_schema(
                device_class=DEVICE_CLASS_SOUND, icon="mdi:music"
            ),
            cv.Optional(CONF_CLIP): binary_sensor.binary_sensor_schema(
                device_class=DEVICE_CLASS_PROBLEM, icon="mdi:waveform"
            ),
            cv.Optional(CONF_AMP_STATE): text_sensor.text_sensor_schema(
                icon="mdi:amplifier", entity_category=ENTITY_CATEGORY_DIAGNOSTIC
            ),
            cv.Optional(CONF_FIRMWARE): text_sensor.text_sensor_schema(
                icon="mdi:chip", entity_category=ENTITY_CATEGORY_DIAGNOSTIC
            ),
            # Restart the amp app automatically if the bridge finds the serial bootloader. Off by
            # default so the bridge never interferes with a firmware update from a PC.
            cv.Optional(CONF_BOOTLOADER_AUTO_RUN, default=False): cv.boolean,
            # Volume restored by "unmute" if the pre-mute volume is unknown (e.g. after an ESP reboot).
            cv.Optional(CONF_UNMUTE_VOLUME, default=-30.0): cv.float_range(min=-237.5, max=17.75),
            # Amp firmware update page at http://<device>/twamp (served by ESPHome's web server)
            cv.GenerateID(CONF_WEB_SERVER_BASE_ID): cv.use_id(web_server_base.WebServerBase),
            cv.Optional(CONF_UPDATE_PAGE, default=True): cv.boolean,
            cv.Optional(CONF_UPDATE_PASSWORD): cv.string_strict,
            cv.Optional(CONF_UPDATE_STATUS): text_sensor.text_sensor_schema(
                icon="mdi:update", entity_category=ENTITY_CATEGORY_DIAGNOSTIC
            ),
            cv.Optional(CONF_UPDATE_PROGRESS): sensor.sensor_schema(
                unit_of_measurement=UNIT_PERCENT,
                accuracy_decimals=0,
                icon="mdi:progress-upload",
                state_class=STATE_CLASS_MEASUREMENT,
                entity_category=ENTITY_CATEGORY_DIAGNOSTIC,
            ),
        }
    )
    .extend(cv.polling_component_schema("5s"))
    .extend(uart.UART_DEVICE_SCHEMA)
)

FINAL_VALIDATE_SCHEMA = uart.final_validate_device_schema(
    "twamp", baud_rate=9600, require_tx=True, require_rx=True, data_bits=8, parity="NONE", stop_bits=1
)


async def to_code(config):
    var = cg.new_Pvariable(config[CONF_ID])
    await cg.register_component(var, config)
    await uart.register_uart_device(var, config)

    cg.add(var.set_bootloader_auto_run(config[CONF_BOOTLOADER_AUTO_RUN]))
    cg.add(var.set_unmute_volume(config[CONF_UNMUTE_VOLUME]))

    if config[CONF_UPDATE_PAGE]:
        base = await cg.get_variable(config[CONF_WEB_SERVER_BASE_ID])
        cg.add(var.set_web_server_base(base))
        if pw := config.get(CONF_UPDATE_PASSWORD):
            cg.add(var.set_update_password(pw))

    if conf := config.get(CONF_INPUT):
        sel = await select.new_select(conf, options=INPUT_OPTIONS)
        await cg.register_parented(sel, var)
        cg.add(var.set_input_select(sel))

    if conf := config.get(CONF_VOLUME):
        num = await number.new_number(
            conf, min_value=conf[CONF_MIN_VALUE], max_value=conf[CONF_MAX_VALUE], step=conf[CONF_STEP]
        )
        await cg.register_parented(num, var)
        cg.add(num.set_kind(NumberKind.VOLUME))
        cg.add(var.set_volume_number(num))

    for key, kind, setter in ((CONF_BASS, NumberKind.BASS, "set_bass_number"),
                              (CONF_TREBLE, NumberKind.TREBLE, "set_treble_number")):
        if conf := config.get(key):
            num = await number.new_number(conf, min_value=-18, max_value=18, step=1)
            await cg.register_parented(num, var)
            cg.add(num.set_kind(kind))
            cg.add(getattr(var, setter)(num))

    for key, kind, setter in ((CONF_POWER, SwitchKind.POWER, "set_power_switch"),
                              (CONF_MUTE, SwitchKind.MUTE, "set_mute_switch")):
        if conf := config.get(key):
            sw = await switch.new_switch(conf)
            await cg.register_parented(sw, var)
            cg.add(sw.set_kind(kind))
            cg.add(getattr(var, setter)(sw))

    for key, setter in ((CONF_CONNECTED, "set_connected_sensor"),
                        (CONF_SIGNAL_PRESENT, "set_signal_sensor"),
                        (CONF_MUSIC_PRESENT, "set_music_sensor"),
                        (CONF_CLIP, "set_clip_sensor")):
        if conf := config.get(key):
            sens = await binary_sensor.new_binary_sensor(conf)
            cg.add(getattr(var, setter)(sens))

    if conf := config.get(CONF_UPDATE_PROGRESS):
        sens = await sensor.new_sensor(conf)
        cg.add(var.set_update_progress_sensor(sens))

    for key, setter in ((CONF_AMP_STATE, "set_state_sensor"), (CONF_FIRMWARE, "set_firmware_sensor"),
                        (CONF_UPDATE_STATUS, "set_update_status_sensor")):
        if conf := config.get(key):
            ts = await text_sensor.new_text_sensor(conf)
            cg.add(getattr(var, setter)(ts))
