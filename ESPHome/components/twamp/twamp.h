#pragma once

// TW Amp bridge: talks the amp's "BMS" serial protocol (9600 8N1, 3.3 V TTL) and exposes it to
// Home Assistant. Protocol reference: "TW Amp Serial Protocol.md" in the tw-amp repository.

#include <deque>
#include <string>
#include <vector>

#include "esphome/core/component.h"
#include "esphome/core/helpers.h"
#include "esphome/components/uart/uart.h"
#include "esphome/components/select/select.h"
#include "esphome/components/number/number.h"
#include "esphome/components/switch/switch.h"
#include "esphome/components/binary_sensor/binary_sensor.h"
#include "esphome/components/text_sensor/text_sensor.h"

namespace esphome {
namespace twamp {

class TWAmp;

enum class NumberKind : uint8_t { VOLUME, BASS, TREBLE };
enum class SwitchKind : uint8_t { POWER, MUTE };

class TWAmpInputSelect : public select::Select, public Parented<TWAmp> {
 protected:
  void control(const std::string &value) override;
};

class TWAmpNumber : public number::Number, public Parented<TWAmp> {
 public:
  void set_kind(NumberKind kind) { this->kind_ = kind; }

 protected:
  void control(float value) override;
  NumberKind kind_{NumberKind::VOLUME};
};

class TWAmpSwitch : public switch_::Switch, public Parented<TWAmp> {
 public:
  void set_kind(SwitchKind kind) { this->kind_ = kind; }

 protected:
  void write_state(bool state) override;
  SwitchKind kind_{SwitchKind::POWER};
};

class TWAmp : public PollingComponent, public uart::UARTDevice {
 public:
  void setup() override;
  void loop() override;
  void update() override;
  void dump_config() override;
  float get_setup_priority() const override { return setup_priority::DATA; }

  void set_input_select(TWAmpInputSelect *s) { this->input_select_ = s; }
  void set_volume_number(TWAmpNumber *n) { this->volume_number_ = n; }
  void set_bass_number(TWAmpNumber *n) { this->bass_number_ = n; }
  void set_treble_number(TWAmpNumber *n) { this->treble_number_ = n; }
  void set_power_switch(TWAmpSwitch *s) { this->power_switch_ = s; }
  void set_mute_switch(TWAmpSwitch *s) { this->mute_switch_ = s; }
  void set_connected_sensor(binary_sensor::BinarySensor *s) { this->connected_sensor_ = s; }
  void set_signal_sensor(binary_sensor::BinarySensor *s) { this->signal_sensor_ = s; }
  void set_music_sensor(binary_sensor::BinarySensor *s) { this->music_sensor_ = s; }
  void set_clip_sensor(binary_sensor::BinarySensor *s) { this->clip_sensor_ = s; }
  void set_state_sensor(text_sensor::TextSensor *s) { this->state_sensor_ = s; }
  void set_firmware_sensor(text_sensor::TextSensor *s) { this->firmware_sensor_ = s; }
  void set_bootloader_auto_run(bool v) { this->bootloader_auto_run_ = v; }
  void set_unmute_volume(float db) { this->unmute_quarter_db_ = (int32_t) lroundf(db * 4.0f); }

  // Called by the entities
  void set_input(int32_t input);
  void set_volume_db(float db);
  void set_tone(bool bass, int32_t db);
  void set_power(bool on);
  void set_mute(bool mute);

 protected:
  enum class LinkState : uint8_t { DISCONNECTED, CONNECTED, BOOTLOADER };

  struct Request {
    uint8_t cmd;
    std::vector<uint8_t> data;
    uint8_t dest;
  };

  // Protocol constants (see the protocol reference)
  static constexpr uint8_t ADDR = 1;
  static constexpr uint8_t CMD_ENUMERATE = 0x01;
  static constexpr uint8_t CMD_GET_PARAM = 0x15;
  static constexpr uint8_t CMD_SET_PARAM = 0x16;
  static constexpr uint8_t CMD_GET_VAR = 0x18;
  static constexpr uint8_t CMD_I2C = 0x1A;
  static constexpr uint8_t CMD_EVENTS = 0x1E;
  static constexpr uint8_t CMD_SET_PARAM_DEFERRED = 0x1F;
  static constexpr uint8_t CMD_STANDBY = 0x20;
  static constexpr uint8_t CMD_RUN = 0x2B;
  static constexpr uint8_t CMD_FAIL = 0xB0;
  static constexpr int32_t VOLUME_MUTE = -951;

  void queue_(uint8_t cmd, std::vector<uint8_t> data, bool front = false, uint8_t dest = ADDR);
  void queue_get_param_(uint16_t index);
  void queue_get_var_(uint16_t index);
  void queue_set_param_(uint16_t index, int32_t value, bool deferred);
  void send_next_();
  void send_frame_(uint8_t dest, uint8_t id, uint8_t cmd, const std::vector<uint8_t> &data);
  void on_byte_(uint8_t b);
  void on_frame_(const std::vector<uint8_t> &f);
  void on_response_(const Request &req, uint8_t cmd, const uint8_t *d, size_t len);
  void on_event_(uint16_t index, int32_t value);
  void on_timeout_();
  void set_link_(LinkState state);
  void after_connect_(bool amp_was_reset);
  void apply_param_(uint16_t index, int32_t value);
  void apply_amp_state_(int32_t state);
  static uint8_t crc8_(const uint8_t *d, size_t len);

  // Entities (all optional)
  TWAmpInputSelect *input_select_{nullptr};
  TWAmpNumber *volume_number_{nullptr};
  TWAmpNumber *bass_number_{nullptr};
  TWAmpNumber *treble_number_{nullptr};
  TWAmpSwitch *power_switch_{nullptr};
  TWAmpSwitch *mute_switch_{nullptr};
  binary_sensor::BinarySensor *connected_sensor_{nullptr};
  binary_sensor::BinarySensor *signal_sensor_{nullptr};
  binary_sensor::BinarySensor *music_sensor_{nullptr};
  binary_sensor::BinarySensor *clip_sensor_{nullptr};
  text_sensor::TextSensor *state_sensor_{nullptr};
  text_sensor::TextSensor *firmware_sensor_{nullptr};

  // Link / request engine
  LinkState link_{LinkState::DISCONNECTED};
  std::deque<Request> queue_list_;
  bool busy_{false};
  Request current_{};
  uint8_t current_id_{0};
  uint8_t next_id_{1};
  uint32_t sent_at_{0};
  uint32_t timeout_ms_{0};
  uint8_t failures_{0};
  uint32_t retry_at_{0};
  uint32_t last_silent_log_{0};
  bool bootloader_auto_run_{false};

  // RX parser
  std::vector<uint8_t> rx_;
  bool in_frame_{false};
  bool esc_{false};

  // Amp state as last seen
  int32_t volume_{VOLUME_MUTE};
  bool volume_known_{false};
  int32_t unmute_quarter_db_{-120};  // -30 dB if the pre-mute volume is unknown
  int32_t premute_volume_{0};
  bool premute_known_{false};
  bool desired_power_{true};
  bool power_commanded_{false};
  int32_t pending_volume_{0};
  bool pending_volume_set_{false};
};

}  // namespace twamp
}  // namespace esphome
