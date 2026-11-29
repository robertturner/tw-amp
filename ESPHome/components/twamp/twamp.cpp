#include "twamp.h"

#include <cmath>

#include "esphome/core/hal.h"
#include "esphome/core/log.h"

namespace esphome {
namespace twamp {

static const char *const TAG = "twamp";

static const char *const INPUT_NAMES[] = {"Optical", "Coax 1", "Coax 2", "Analog"};
static const char *const AMP_STATE_NAMES[] = {"Init", "Start", "Run", "Comm error", "Soft error", "Standby"};

static const uint32_t REPLY_TIMEOUT_MS = 300;    // after the request has left the wire
static const uint32_t RECONNECT_MS = 2000;       // enumerate retry while disconnected
static const uint32_t BOOTLOADER_BACKOFF_MS = 30000;  // stay quiet while the amp is in its bootloader
static const uint8_t MAX_FAILURES = 3;           // consecutive timeouts before re-enumerating
static const size_t MAX_QUEUE = 12;

static int32_t get_i32(const uint8_t *d) {
  return (int32_t) ((uint32_t) d[0] | ((uint32_t) d[1] << 8) | ((uint32_t) d[2] << 16) | ((uint32_t) d[3] << 24));
}
static uint16_t get_u16(const uint8_t *d) { return (uint16_t) (d[0] | (d[1] << 8)); }
static void put_i32(std::vector<uint8_t> &v, int32_t x) {
  for (int i = 0; i < 4; i++)
    v.push_back((uint8_t) ((uint32_t) x >> (8 * i)));
}
static void put_u16(std::vector<uint8_t> &v, uint16_t x) {
  v.push_back((uint8_t) x);
  v.push_back((uint8_t) (x >> 8));
}

// ---------------------------------------------------------------- entities

void TWAmpInputSelect::control(const std::string &value) {
  for (int32_t i = 0; i < 4; i++) {
    if (value == INPUT_NAMES[i]) {
      this->parent_->set_input(i);
      return;
    }
  }
  ESP_LOGW(TAG, "Unknown input option '%s'", value.c_str());
}

void TWAmpNumber::control(float value) {
  switch (this->kind_) {
    case NumberKind::VOLUME:
      this->parent_->set_volume_db(value);
      break;
    case NumberKind::BASS:
      this->parent_->set_tone(true, (int32_t) lroundf(value));
      break;
    case NumberKind::TREBLE:
      this->parent_->set_tone(false, (int32_t) lroundf(value));
      break;
  }
}

void TWAmpSwitch::write_state(bool state) {
  if (this->kind_ == SwitchKind::POWER) {
    this->parent_->set_power(state);
  } else {
    this->parent_->set_mute(state);
  }
}

// ---------------------------------------------------------------- component

void TWAmp::setup() {
  this->set_link_(LinkState::DISCONNECTED);
  this->retry_at_ = millis() + 500;
  if (this->web_base_ != nullptr) {
    this->web_handler_ = new TWAmpWebHandler(this);  // NOLINT(cppcoreguidelines-owning-memory)
    this->web_base_->init();
    this->web_base_->add_handler(this->web_handler_);
  }
  this->flash_status_("Idle", 0);
}

void TWAmp::dump_config() {
  ESP_LOGCONFIG(TAG, "TW Amp bridge:");
  ESP_LOGCONFIG(TAG, "  Bootloader auto-run: %s", YESNO(this->bootloader_auto_run_));
  ESP_LOGCONFIG(TAG, "  Amp firmware update page: %s%s", this->web_base_ != nullptr ? "/twamp" : "disabled",
                this->update_password_ != nullptr ? " (password protected)" : "");
  LOG_UPDATE_INTERVAL(this);
  // UART settings (9600 8N1) are enforced by final_validate_device_schema in __init__.py
}

void TWAmp::loop() {
  uint8_t b;
  while (this->available() && this->read_byte(&b))
    this->on_byte_(b);

  const uint32_t now = millis();
  if (this->busy_ && (now - this->sent_at_) > this->timeout_ms_)
    this->on_timeout_();
  if (this->busy_)
    return;

  // A firmware update (or dry run) requested from the web page
  if (this->link_ != LinkState::FLASHING) {
    const uint8_t armed = this->armed_.exchange(0);
    if (armed != 0)
      this->flash_begin_(armed == 2);
  }
  if (this->link_ == LinkState::FLASHING) {
    if (this->queue_list_.empty() && (int32_t) (now - this->flash_wait_until_) >= 0)
      this->flash_tick_();
    this->send_next_();
    return;
  }

  if (this->link_ != LinkState::CONNECTED) {
    if (this->queue_list_.empty() && (int32_t) (now - this->retry_at_) >= 0) {
      // Never broadcast Reset Address: a PC flashing the amp on its other port would lose its
      // session. Enumerate is harmless: an amp that already has an address replies FAIL 04.
      this->queue_(CMD_ENUMERATE, {0x00, ADDR}, false, 0xFE);
      this->retry_at_ = now + (this->link_ == LinkState::BOOTLOADER ? BOOTLOADER_BACKOFF_MS : RECONNECT_MS);
    }
  } else if (this->pending_volume_set_ && this->queue_list_.empty()) {
    // Slider moves are coalesced: only the latest value is sent. 0x1F = deferred flash save.
    this->pending_volume_set_ = false;
    this->queue_set_param_(1, this->pending_volume_, true);
  }
  this->send_next_();
}

void TWAmp::update() {
  if (this->link_ != LinkState::CONNECTED || this->queue_list_.size() > 4)
    return;
  for (uint16_t i = 0; i < 4; i++)
    this->queue_get_param_(i);  // input, volume, bass, treble
  this->queue_get_var_(2);      // amp state
  if (this->signal_sensor_ != nullptr)
    this->queue_get_var_(6);
  if (this->music_sensor_ != nullptr)
    this->queue_get_var_(7);
  if (this->clip_sensor_ != nullptr)
    this->queue_(CMD_I2C, {0x36, 1, 1, 0x01});  // TAS5508 General Status, D7 = latched clip
}

// ---------------------------------------------------------------- requests

void TWAmp::queue_(uint8_t cmd, std::vector<uint8_t> data, bool front, uint8_t dest, uint16_t extra_ms) {
  if (this->queue_list_.size() >= MAX_QUEUE) {
    ESP_LOGW(TAG, "Request queue full, dropping cmd 0x%02X", cmd);
    return;
  }
  Request r{cmd, std::move(data), dest, extra_ms};
  if (front) {
    this->queue_list_.push_front(std::move(r));
  } else {
    this->queue_list_.push_back(std::move(r));
  }
}

void TWAmp::queue_get_param_(uint16_t index) {
  std::vector<uint8_t> d;
  put_u16(d, index);
  this->queue_(CMD_GET_PARAM, d);
}

void TWAmp::queue_get_var_(uint16_t index) {
  std::vector<uint8_t> d;
  put_u16(d, index);
  this->queue_(CMD_GET_VAR, d);
}

void TWAmp::queue_set_param_(uint16_t index, int32_t value, bool deferred) {
  std::vector<uint8_t> d;
  put_i32(d, value);
  put_u16(d, index);
  // Settings go ahead of queued polls so the UI feels immediate
  this->queue_(deferred ? CMD_SET_PARAM_DEFERRED : CMD_SET_PARAM, d, true);
}

void TWAmp::send_next_() {
  if (this->busy_ || this->queue_list_.empty())
    return;
  this->current_ = std::move(this->queue_list_.front());
  this->queue_list_.pop_front();
  this->current_id_ = this->next_id_;
  this->next_id_ = (this->next_id_ >= 0x7F) ? 1 : this->next_id_ + 1;
  this->send_frame_(this->current_.dest, this->current_id_, this->current_.cmd, this->current_.data,
                    this->current_.extra_ms);
}

void TWAmp::send_frame_(uint8_t dest, uint8_t id, uint8_t cmd, const std::vector<uint8_t> &data, uint16_t extra_ms) {
  std::vector<uint8_t> body{dest, 0x00, id, cmd};
  body.insert(body.end(), data.begin(), data.end());
  body.push_back(crc8_(body.data(), body.size()));

  // 8 zero bytes of preamble: the bootloader wakes from deep sleep on the first edge and needs
  // the whole first frame within ~20 ms, so don't make it longer.
  std::vector<uint8_t> out(8, 0x00);
  out.push_back(0x7D);
  for (uint8_t c : body) {
    if (c >= 0x7D && c <= 0x7F) {  // escape only 0x7D..0x7F
      out.push_back(0x7F);
      out.push_back(c - 0x70);
    } else {
      out.push_back(c);
    }
  }
  out.push_back(0x7E);
  this->write_array(out.data(), out.size());

  this->busy_ = true;
  this->sent_at_ = millis();
  // ~1.04 ms per byte at 9600, plus the reply allowance
  this->timeout_ms_ = REPLY_TIMEOUT_MS + (uint32_t) (out.size() * 105 / 100) + extra_ms;
}

void TWAmp::on_timeout_() {
  this->busy_ = false;
  if (this->link_ == LinkState::FLASHING) {
    this->flash_on_timeout_();
    return;
  }
  if (this->link_ != LinkState::CONNECTED) {
    // Enumerate retries on its own timer; say so now and then (wiring, amp off, wrong pins)
    const uint32_t now = millis();
    if (now - this->last_silent_log_ > 30000 || this->last_silent_log_ == 0) {
      this->last_silent_log_ = now;
      ESP_LOGW(TAG, "No reply from the amp (check TX/RX wiring, GND, and that the amp is on)");
    }
    return;
  }
  this->failures_++;
  ESP_LOGW(TAG, "No reply to cmd 0x%02X (%u in a row)", this->current_.cmd, this->failures_);
  if (this->failures_ >= MAX_FAILURES) {
    this->set_link_(LinkState::DISCONNECTED);
    return;
  }
  const uint8_t c = this->current_.cmd;
  if (c == CMD_SET_PARAM || c == CMD_SET_PARAM_DEFERRED || c == CMD_STANDBY)
    this->queue_list_.push_front(this->current_);  // retry settings; polls just repeat
}

// ---------------------------------------------------------------- receive

uint8_t TWAmp::crc8_(const uint8_t *d, size_t len) {
  uint8_t crc = 0;  // CRC-8/MAXIM (reflected 0x8C, init 0)
  for (size_t i = 0; i < len; i++) {
    crc ^= d[i];
    for (int k = 0; k < 8; k++)
      crc = (crc & 1) ? (crc >> 1) ^ 0x8C : crc >> 1;
  }
  return crc;
}

void TWAmp::on_byte_(uint8_t b) {
  if (b == 0x7D) {
    this->rx_.clear();
    this->in_frame_ = true;
    this->esc_ = false;
    return;
  }
  if (!this->in_frame_)
    return;
  if (b == 0x7E) {
    this->in_frame_ = false;
    this->on_frame_(this->rx_);
    return;
  }
  if (b == 0x7F) {
    this->esc_ = true;
    return;
  }
  if (this->esc_) {
    b += 0x70;
    this->esc_ = false;
  }
  if (this->rx_.size() < 64) {
    this->rx_.push_back(b);
  } else {
    this->in_frame_ = false;  // too long for anything this bridge asks for
  }
}

void TWAmp::on_frame_(const std::vector<uint8_t> &f) {
  if (f.size() < 5 || crc8_(f.data(), f.size() - 1) != f.back())
    return;
  const uint8_t dest = f[0], id = f[2], cmd = f[3];
  const uint8_t *d = f.data() + 4;
  const size_t len = f.size() - 5;
  if (dest != 0x00)
    return;

  if (!(id & 0x80)) {
    // Unsolicited request from the amp: an event [u16 index][i32 value]
    if (cmd == CMD_EVENTS && len >= 6 && this->link_ == LinkState::CONNECTED)
      this->on_event_(get_u16(d), get_i32(d + 2));
    return;
  }
  if (!this->busy_ || (id & 0x7F) != this->current_id_)
    return;  // stale reply
  this->busy_ = false;
  this->failures_ = 0;
  if (this->link_ == LinkState::FLASHING) {
    this->flash_on_response_(this->current_, cmd, d, len);
    return;
  }
  this->on_response_(this->current_, cmd, d, len);
}

void TWAmp::on_response_(const Request &req, uint8_t cmd, const uint8_t *d, size_t len) {
  if (cmd == CMD_FAIL) {
    const uint8_t code = len ? d[0] : 0;
    if (req.cmd == CMD_ENUMERATE && code == 0x04) {
      // Already has an address (another host, or we enumerated it before an ESP reboot)
      if (this->link_ != LinkState::CONNECTED)
        this->after_connect_(false);
    } else if (code == 0x01 && this->link_ == LinkState::CONNECTED) {
      ESP_LOGW(TAG, "Amp says 'unknown command' to 0x%02X: assuming it is in its bootloader", req.cmd);
      this->set_link_(LinkState::BOOTLOADER);
    } else {
      ESP_LOGW(TAG, "Amp rejected cmd 0x%02X (code %u)", req.cmd, code);
    }
    return;
  }
  if (cmd != (req.cmd | 0x80))
    return;

  switch (req.cmd) {
    case CMD_ENUMERATE: {
      if (len < 5)
        return;
      const uint8_t type = d[0];
      const uint32_t sig = (uint32_t) get_i32(d + 1);
      if (type == 0x09) {
        ESP_LOGI(TAG, "Amp found (firmware 0x%08X)", (unsigned) sig);
        this->set_fingerprint_(sig);
        this->after_connect_(true);
      } else if (type == 0x49) {
        ESP_LOGW(TAG, "Amp is in its serial bootloader");
        this->set_link_(LinkState::BOOTLOADER);
        if (this->bootloader_auto_run_) {
          ESP_LOGI(TAG, "Asking the bootloader to start the app (RUN [00])");
          this->queue_(CMD_RUN, {0x00});
          this->retry_at_ = millis() + 3000;
        }
      } else {
        ESP_LOGW(TAG, "Unexpected node type 0x%02X", type);
      }
      break;
    }
    case CMD_GET_PARAM:
      if (len >= 6)
        this->apply_param_(get_u16(d + 4), get_i32(d));
      break;
    case CMD_CRC_APP:
      // [size][expected][actual]: "expected" is the fingerprint the amp reports in Enumerate
      if (len >= 12 && get_i32(d) != 0)
        this->set_fingerprint_((uint32_t) get_i32(d + 4));
      break;
    case CMD_GET_VAR: {
      if (len < 6)
        return;
      const int32_t v = get_i32(d);
      switch (get_u16(d + 4)) {
        case 2:
          this->apply_amp_state_(v);
          break;
        case 6:
          if (this->signal_sensor_ != nullptr)
            this->signal_sensor_->publish_state(v == 1);
          break;
        case 7:
          if (this->music_sensor_ != nullptr)
            this->music_sensor_->publish_state(v == 1);
          break;
        default:
          break;
      }
      break;
    }
    case CMD_I2C:
      // Clip read: [status][reg 0x01]. Status != 0 (e.g. NACK while the DSP is held in reset in
      // standby) is ignored. The clip bit latches until the register is written.
      if (this->clip_sensor_ != nullptr && req.data.size() >= 3 && req.data[2] == 1 && len >= 2 && d[0] == 0) {
        const bool clip = (d[1] & 0x80) != 0;
        this->clip_sensor_->publish_state(clip);
        if (clip)
          this->queue_(CMD_I2C, {0x36, 2, 0, 0x01, 0x00});  // write to clear
      }
      break;
    default:
      break;  // set param / standby / events / run acks
  }
}

void TWAmp::on_event_(uint16_t index, int32_t value) {
  ESP_LOGD(TAG, "Event %u = %d", index, (int) value);
  if (index <= 3) {
    this->apply_param_(index, value);
  } else if (index == 4 && this->signal_sensor_ != nullptr) {
    this->signal_sensor_->publish_state(value == 1);
  } else if (index == 5 && this->music_sensor_ != nullptr) {
    this->music_sensor_->publish_state(value == 1);
  }
}

// ---------------------------------------------------------------- state

void TWAmp::set_link_(LinkState state) {
  const bool was = this->link_ == LinkState::CONNECTED;
  this->link_ = state;
  if (state != LinkState::CONNECTED) {
    this->queue_list_.clear();
    this->retry_at_ = millis() + (state == LinkState::BOOTLOADER ? BOOTLOADER_BACKOFF_MS : 0);
    if (was)
      ESP_LOGW(TAG, "Lost contact with the amp");
    if (this->state_sensor_ != nullptr)
      this->state_sensor_->publish_state(state == LinkState::BOOTLOADER ? "Bootloader"
                                         : state == LinkState::FLASHING ? "Updating firmware"
                                                                        : "Disconnected");
    this->pub_amp_state_ = -99;  // republish the real state on reconnect
  }
  if (this->connected_sensor_ != nullptr)
    this->connected_sensor_->publish_state(state == LinkState::CONNECTED);
}

void TWAmp::after_connect_(bool amp_was_reset) {
  this->set_link_(LinkState::CONNECTED);
  this->failures_ = 0;
  // Event subscriptions live in the amp's RAM: (re)subscribe to all six after every connect.
  this->queue_(CMD_EVENTS, {0x3F, 0x00, 0x00, 0x00});
  // Standby is not persisted by the amp; if HA switched it off, re-apply after a reset.
  if (amp_was_reset && this->power_commanded_ && !this->desired_power_)
    this->queue_(CMD_STANDBY, {0x01});
  // An amp that was already enumerated answers Enumerate with FAIL 04 (no fingerprint): read it
  if (this->amp_sig_ == 0)
    this->queue_(CMD_CRC_APP, {}, false, ADDR, 1500);
  this->update();
}

void TWAmp::set_fingerprint_(uint32_t sig) {
  if (sig == this->amp_sig_ && this->fingerprint_published_)
    return;
  this->amp_sig_ = sig;
  if (this->firmware_sensor_ != nullptr) {
    char buf[12];
    snprintf(buf, sizeof(buf), "0x%08X", (unsigned) sig);
    this->firmware_sensor_->publish_state(buf);
    this->fingerprint_published_ = true;
  }
}

// Publish helpers: only send a state to Home Assistant when it differs from the last one sent
// (polls repeat every value every update_interval).
void TWAmp::pub_input_(int32_t input) {
  if (this->input_select_ == nullptr || input < 0 || input > 3 || input == this->pub_input_val_)
    return;
  this->pub_input_val_ = input;
  this->input_select_->publish_state(INPUT_NAMES[input]);
}

void TWAmp::pub_number_(TWAmpNumber *n, float &last, float value) {
  if (n == nullptr || value == last)
    return;
  last = value;
  n->publish_state(value);
}

void TWAmp::pub_switch_(TWAmpSwitch *s, int8_t &last, bool value) {
  if (s == nullptr || last == (int8_t) value)
    return;
  last = (int8_t) value;
  s->publish_state(value);
}

void TWAmp::apply_param_(uint16_t index, int32_t value) {
  switch (index) {
    case 0:
      this->pub_input_(value);
      break;
    case 1: {
      this->volume_ = value;
      this->volume_known_ = true;
      const bool muted = value <= VOLUME_MUTE;
      this->pub_switch_(this->mute_switch_, this->pub_mute_, muted);
      if (!muted) {
        this->premute_volume_ = value;
        this->premute_known_ = true;
        if (!this->pending_volume_set_)
          this->pub_number_(this->volume_number_, this->pub_volume_, value / 4.0f);
      }
      break;
    }
    case 2:
      this->pub_number_(this->bass_number_, this->pub_bass_, (float) value);
      break;
    case 3:
      this->pub_number_(this->treble_number_, this->pub_treble_, (float) value);
      break;
    default:
      break;
  }
}

void TWAmp::apply_amp_state_(int32_t state) {
  if (this->state_sensor_ != nullptr && state != this->pub_amp_state_) {
    this->pub_amp_state_ = state;
    this->state_sensor_->publish_state(state >= 0 && state <= 5 ? AMP_STATE_NAMES[state] : "Unknown");
  }
  this->pub_switch_(this->power_switch_, this->pub_power_, state != 5);
}

// ---------------------------------------------------------------- commands from HA

void TWAmp::set_input(int32_t input) {
  this->queue_set_param_(0, input, false);
  this->pub_input_(input);
}

void TWAmp::set_volume_db(float db) {
  int32_t q = (int32_t) lroundf(db * 4.0f);
  if (q > 71)
    q = 71;  // amp maximum, +17.75 dB
  if (q < VOLUME_MUTE)
    q = VOLUME_MUTE;
  this->pending_volume_ = q;
  this->pending_volume_set_ = true;
  this->pub_number_(this->volume_number_, this->pub_volume_, q / 4.0f);
  if (q > VOLUME_MUTE)
    this->pub_switch_(this->mute_switch_, this->pub_mute_, false);  // setting a volume unmutes
}

void TWAmp::set_tone(bool bass, int32_t db) {
  if (db > 18)
    db = 18;
  if (db < -18)
    db = -18;
  this->queue_set_param_(bass ? 2 : 3, db, true);
  if (bass) {
    this->pub_number_(this->bass_number_, this->pub_bass_, (float) db);
  } else {
    this->pub_number_(this->treble_number_, this->pub_treble_, (float) db);
  }
}

void TWAmp::set_power(bool on) {
  this->desired_power_ = on;
  this->power_commanded_ = true;
  this->queue_(CMD_STANDBY, {(uint8_t) (on ? 0x00 : 0x01)}, true);
  this->pub_switch_(this->power_switch_, this->pub_power_, on);
  // The amp state has no event: re-read it soon instead of waiting for the next poll
  // (standby takes ~0.1 s, waking ~0.35 s)
  for (uint32_t ms : {600u, 1500u}) {
    this->set_timeout(ms == 600 ? "twamp_pwr_a" : "twamp_pwr_b", ms, [this]() {
      if (this->link_ == LinkState::CONNECTED)
        this->queue_get_var_(2);
    });
  }
}

void TWAmp::set_mute(bool mute) {
  this->pending_volume_set_ = false;
  if (mute) {
    if (this->volume_known_ && this->volume_ > VOLUME_MUTE) {
      this->premute_volume_ = this->volume_;
      this->premute_known_ = true;
    }
    this->queue_set_param_(1, VOLUME_MUTE, true);
  } else {
    this->queue_set_param_(1, this->premute_known_ ? this->premute_volume_ : this->unmute_quarter_db_, true);
  }
  this->pub_switch_(this->mute_switch_, this->pub_mute_, mute);
}

}  // namespace twamp
}  // namespace esphome
