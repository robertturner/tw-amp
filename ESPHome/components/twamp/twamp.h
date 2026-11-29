#pragma once

// TW Amp bridge: talks the amp's "BMS" serial protocol (9600 8N1, 3.3 V TTL) and exposes it to
// Home Assistant. Protocol reference: "TW Amp Serial Protocol.md" in the tw-amp repository.
// Also programs the amp's application firmware through its LDROM serial bootloader, with the
// image uploaded to the ESP over HTTP (see twamp_web.cpp).

#include <atomic>
#include <deque>
#include <mutex>
#include <string>
#include <vector>

#include "esphome/core/component.h"
#include "esphome/core/helpers.h"
#include "esphome/components/uart/uart.h"
#include "esphome/components/select/select.h"
#include "esphome/components/number/number.h"
#include "esphome/components/switch/switch.h"
#include "esphome/components/sensor/sensor.h"
#include "esphome/components/binary_sensor/binary_sensor.h"
#include "esphome/components/text_sensor/text_sensor.h"
#include "esphome/components/web_server_base/web_server_base.h"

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

// HTTP endpoints under /twamp (runs on the web server's task; hands work to TWAmp::loop())
class TWAmpWebHandler : public AsyncWebHandler {
 public:
  explicit TWAmpWebHandler(TWAmp *parent) : parent_(parent) {}
  bool canHandle(AsyncWebServerRequest *request) const override;
  void handleRequest(AsyncWebServerRequest *request) override;
  void handleBody(AsyncWebServerRequest *request, uint8_t *data, size_t len, size_t index, size_t total) override;
  bool isRequestHandlerTrivial() const override { return false; }

 protected:
  TWAmp *parent_;
};

class TWAmp : public PollingComponent, public uart::UARTDevice {
 public:
  void setup() override;
  void loop() override;
  void update() override;
  void dump_config() override;
  float get_setup_priority() const override { return setup_priority::AFTER_WIFI; }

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
  void set_update_status_sensor(text_sensor::TextSensor *s) { this->update_status_sensor_ = s; }
  void set_update_progress_sensor(sensor::Sensor *s) { this->update_progress_sensor_ = s; }
  void set_bootloader_auto_run(bool v) { this->bootloader_auto_run_ = v; }
  void set_unmute_volume(float db) { this->unmute_quarter_db_ = (int32_t) lroundf(db * 4.0f); }
  void set_web_server_base(web_server_base::WebServerBase *base) { this->web_base_ = base; }
  void set_update_password(const char *pw) { this->update_password_ = pw; }

  // Called by the entities
  void set_input(int32_t input);
  void set_volume_db(float db);
  void set_tone(bool bass, int32_t db);
  void set_power(bool on);
  void set_mute(bool mute);

  // Called by the web handler (web server task). Thread-safe.
  bool web_password_ok(AsyncWebServerRequest *request) const;
  bool web_stage_begin(size_t total, std::string &error);
  void web_stage_data(size_t index, const uint8_t *data, size_t len);
  bool web_stage_end(std::string &message);  // validates the image and arms the update
  bool web_request_dry_run(std::string &message);
  std::string web_status_json();

 protected:
  enum class LinkState : uint8_t { DISCONNECTED, CONNECTED, BOOTLOADER, FLASHING };

  struct Request {
    uint8_t cmd;
    std::vector<uint8_t> data;
    uint8_t dest;
    uint16_t extra_ms;  // added to the reply timeout (erase, CRC, reset)
  };

  // Firmware update steps (same sequence as Code/tools/twamp-flash.ps1)
  enum class FlashStep : uint8_t {
    IDLE,
    DETECT,        // enumerate: who is answering, app (0x09) or bootloader (0x49)?
    BOOT_CRC,      // app: bootloader present and valid? (0x29)
    RUN_BOOT,      // app: RUN [01] -> resets into the bootloader
    START,         // bootloader: erase + record size/CRC (0x22)
    CHUNK,         // bootloader: write the next 240-byte chunk (0x26)
    VERIFY,        // bootloader: read back size/expected/actual CRC (0x2A)
    RUN_APP,       // bootloader: RUN [00] -> CRC check, start the app
    CONFIRM,       // enumerate: app running with the new fingerprint?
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
  static constexpr uint8_t CMD_PROG_START_APP = 0x22;
  static constexpr uint8_t CMD_PROG_APP = 0x26;
  static constexpr uint8_t CMD_CRC_BOOT = 0x29;
  static constexpr uint8_t CMD_CRC_APP = 0x2A;
  static constexpr uint8_t CMD_RUN = 0x2B;
  static constexpr uint8_t CMD_FAIL = 0xB0;
  static constexpr int32_t VOLUME_MUTE = -951;
  static constexpr size_t FLASH_CHUNK = 240;  // the original EVLib programmer's chunk size

  void queue_(uint8_t cmd, std::vector<uint8_t> data, bool front = false, uint8_t dest = ADDR, uint16_t extra_ms = 0);
  void queue_get_param_(uint16_t index);
  void queue_get_var_(uint16_t index);
  void queue_set_param_(uint16_t index, int32_t value, bool deferred);
  void send_next_();
  void send_frame_(uint8_t dest, uint8_t id, uint8_t cmd, const std::vector<uint8_t> &data, uint16_t extra_ms);
  void on_byte_(uint8_t b);
  void on_frame_(const std::vector<uint8_t> &f);
  void on_response_(const Request &req, uint8_t cmd, const uint8_t *d, size_t len);
  void on_event_(uint16_t index, int32_t value);
  void on_timeout_();
  void set_link_(LinkState state);
  void after_connect_(bool amp_was_reset);
  void apply_param_(uint16_t index, int32_t value);
  void apply_amp_state_(int32_t state);
  void pub_input_(int32_t input);
  void pub_number_(TWAmpNumber *n, float &last, float value);
  void pub_switch_(TWAmpSwitch *s, int8_t &last, bool value);
  void set_fingerprint_(uint32_t sig);
  static uint8_t crc8_(const uint8_t *d, size_t len);
  static uint32_t image_crc32_(const std::vector<uint8_t> &img);

  // Firmware update
  void flash_begin_(bool dry_run);
  void flash_tick_();
  void flash_on_response_(const Request &req, uint8_t cmd, const uint8_t *d, size_t len);
  void flash_on_timeout_();
  void flash_goto_(FlashStep step, uint32_t delay_ms = 0);
  void flash_restart_write_(const char *why);
  void flash_finish_(bool ok, const std::string &message);
  void flash_status_(const std::string &message, float progress = NAN);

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
  text_sensor::TextSensor *update_status_sensor_{nullptr};
  sensor::Sensor *update_progress_sensor_{nullptr};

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
  uint32_t amp_sig_{0};
  bool fingerprint_published_{false};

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

  // Last values published to HA (publish only on change)
  int32_t pub_input_val_{-1};
  float pub_volume_{NAN};
  float pub_bass_{NAN};
  float pub_treble_{NAN};
  int8_t pub_mute_{-1};
  int8_t pub_power_{-1};
  int32_t pub_amp_state_{-99};

  // Web upload (written on the web server task, guarded by web_mutex_)
  web_server_base::WebServerBase *web_base_{nullptr};
  TWAmpWebHandler *web_handler_{nullptr};
  const char *update_password_{nullptr};
  std::mutex web_mutex_;
  std::vector<uint8_t> staged_;
  bool staging_{false};
  std::atomic<uint8_t> armed_{0};  // 0 none, 1 = flash staged image, 2 = dry run
  std::string status_text_{"Idle"};
  float status_progress_{0};
  bool status_busy_{false};

  // Firmware update (loop() only)
  FlashStep flash_step_{FlashStep::IDLE};
  bool flash_dry_run_{false};
  std::vector<uint8_t> image_;
  uint32_t image_crc_{0};
  size_t flash_offset_{0};
  uint8_t flash_write_attempt_{0};  // erase+write+verify cycles (max 3)
  uint8_t flash_run_attempts_{0};   // RUN [01] / RUN [00] retries
  uint8_t flash_tries_{0};       // retries within the current step
  uint32_t flash_wait_until_{0};
  bool flash_expect_boot_{false};  // DETECT: we want the bootloader (after RUN [01])
  uint32_t flash_started_{0};
};

}  // namespace twamp
}  // namespace esphome
