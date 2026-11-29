// Amp application firmware update through the amp's LDROM serial bootloader.
// Same sequence and retry rules as Code/tools/twamp-flash.ps1, which was proven on the amp:
//   app:  enumerate, bootloader CRC valid (0x29), RUN [01] -> the app resets into the bootloader
//   boot: enumerate (type 0x49), 0x22 [size][crc] erases and records size/CRC,
//         0x26 chunks (sequential, no address field: on any error restart from 0x22),
//         0x2A must report actual == expected, RUN [00] -> the bootloader re-checks and starts the app
//   app:  enumerate, fingerprint must equal the new image CRC
// The amp boots from APROM (CONFIG0), so between the erase and the final CRC check it has no
// runnable app: if power is lost then, recovery needs SWD. A serial error is recoverable (the
// bootloader stays resident and we restart from the erase), which is why the whole image is
// held in RAM here before anything is erased.

#include "twamp.h"

#include <cmath>

#include "esphome/core/hal.h"
#include "esphome/core/log.h"

namespace esphome {
namespace twamp {

static const char *const TAG = "twamp.flash";

static const uint8_t MAX_WRITE_ATTEMPTS = 3;  // erase+write+verify cycles
static const uint8_t MAX_STEP_TRIES = 3;      // retries of a single non-write step
static const uint8_t MAX_DETECT_TRIES = 12;

static uint32_t get_u32(const uint8_t *d) {
  return (uint32_t) d[0] | ((uint32_t) d[1] << 8) | ((uint32_t) d[2] << 16) | ((uint32_t) d[3] << 24);
}
static void put_u32(std::vector<uint8_t> &v, uint32_t x) {
  for (int i = 0; i < 4; i++)
    v.push_back((uint8_t) (x >> (8 * i)));
}

uint32_t TWAmp::image_crc32_(const std::vector<uint8_t> &img) {
  // CRC32 poly 0xEDB88320, init 0xFFFFFFFF, no final XOR (FirmwareManager::getCRC in the amp)
  uint32_t crc = 0xFFFFFFFF;
  for (uint8_t b : img) {
    crc ^= b;
    for (int k = 0; k < 8; k++)
      crc = (crc & 1) ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
  }
  return crc;
}

void TWAmp::flash_status_(const std::string &message, float progress) {
  {
    std::lock_guard<std::mutex> lock(this->web_mutex_);
    this->status_text_ = message;
    if (!std::isnan(progress))
      this->status_progress_ = progress;
    this->status_busy_ = this->link_ == LinkState::FLASHING;
  }
  if (this->update_status_sensor_ != nullptr)
    this->update_status_sensor_->publish_state(message);
  if (this->update_progress_sensor_ != nullptr && !std::isnan(progress))
    this->update_progress_sensor_->publish_state(progress);
}

void TWAmp::flash_begin_(bool dry_run) {
  if (!dry_run) {
    std::lock_guard<std::mutex> lock(this->web_mutex_);
    this->image_ = std::move(this->staged_);
    this->staged_.clear();
  }
  if (!dry_run && this->image_.empty()) {
    this->flash_status_("Update failed: no image", 0);
    return;
  }
  this->flash_dry_run_ = dry_run;
  this->image_crc_ = dry_run ? 0 : image_crc32_(this->image_);
  this->flash_offset_ = 0;
  this->flash_write_attempt_ = 0;
  this->flash_run_attempts_ = 0;
  this->flash_expect_boot_ = false;
  this->flash_started_ = millis();
  this->set_link_(LinkState::FLASHING);
  if (dry_run) {
    ESP_LOGI(TAG, "Bootloader dry run: app -> bootloader -> app, nothing erased");
    this->flash_status_("Dry run: entering the bootloader", 0);
  } else {
    ESP_LOGI(TAG, "Amp firmware update: %u bytes, CRC32 0x%08X", (unsigned) this->image_.size(),
             (unsigned) this->image_crc_);
    this->flash_status_("Updating: entering the bootloader", 0);
  }
  this->flash_goto_(FlashStep::DETECT);
}

void TWAmp::flash_goto_(FlashStep step, uint32_t delay_ms) {
  if (step != this->flash_step_)
    this->flash_tries_ = 0;
  this->flash_step_ = step;
  this->flash_wait_until_ = millis() + delay_ms;
}

void TWAmp::flash_tick_() {
  switch (this->flash_step_) {
    case FlashStep::DETECT:
    case FlashStep::CONFIRM:
      // Alternate: Enumerate (works when the node is unaddressed, e.g. just after a reset) and a
      // RUN query (works when it is already addressed: an addressed node answers Enumerate FAIL 04).
      if (this->flash_tries_ % 2 == 0) {
        this->queue_(CMD_ENUMERATE, {0x00, ADDR}, false, 0xFE);
      } else {
        this->queue_(CMD_RUN, {});
      }
      break;
    case FlashStep::BOOT_CRC:
      this->queue_(CMD_CRC_BOOT, {}, false, ADDR, 1500);
      break;
    case FlashStep::RUN_BOOT:
      this->queue_(CMD_RUN, {0x01}, false, ADDR, 1500);
      break;
    case FlashStep::START: {
      std::vector<uint8_t> d;
      put_u32(d, (uint32_t) this->image_.size());
      put_u32(d, this->image_crc_);
      this->queue_(CMD_PROG_START_APP, d, false, ADDR, 6000);
      break;
    }
    case FlashStep::CHUNK: {
      const size_t len = std::min(FLASH_CHUNK, this->image_.size() - this->flash_offset_);
      std::vector<uint8_t> d(this->image_.begin() + this->flash_offset_,
                             this->image_.begin() + this->flash_offset_ + len);
      this->queue_(CMD_PROG_APP, d, false, ADDR, 800);
      break;
    }
    case FlashStep::VERIFY:
      this->queue_(CMD_CRC_APP, {}, false, ADDR, 1500);
      break;
    case FlashStep::RUN_APP:
      this->queue_(CMD_RUN, {0x00}, false, ADDR, 2000);
      break;
    case FlashStep::IDLE:
      break;
  }
  // Wait for the reply (or timeout) before the next tick
  this->flash_wait_until_ = millis() + 0x7FFFFFFF;
}

// Where are we? 0x09 = app, 0x49 = bootloader (from Enumerate or a RUN query)
static int node_kind(uint8_t req_cmd, uint8_t cmd, const uint8_t *d, size_t len) {
  if (req_cmd == 0x01 && cmd == 0x81 && len >= 1)
    return d[0];
  if (req_cmd == 0x2B && cmd == 0xAB && len >= 1)
    return d[0] == 0 ? 0x09 : 0x49;  // RUN query: 0 = running the app, 1 = the bootloader
  return -1;
}

void TWAmp::flash_on_response_(const Request &req, uint8_t cmd, const uint8_t *d, size_t len) {
  const bool fail = cmd == CMD_FAIL;
  switch (this->flash_step_) {
    case FlashStep::DETECT: {
      const int kind = node_kind(req.cmd, cmd, d, len);
      if (kind == 0x09) {
        if (this->flash_expect_boot_) {
          // Still the app after RUN [01]: try again (the reply can be lost as the app resets)
          if (++this->flash_run_attempts_ > MAX_STEP_TRIES) {
            this->flash_finish_(false, "The amp did not enter its bootloader (nothing was changed)");
            return;
          }
          this->flash_goto_(FlashStep::RUN_BOOT, 500);
        } else {
          this->flash_status_("App running; checking the bootloader", 2);
          this->flash_goto_(FlashStep::BOOT_CRC);
        }
      } else if (kind == 0x49) {
        this->flash_run_attempts_ = 0;
        if (this->flash_dry_run_) {
          this->flash_status_("Dry run: in the bootloader, reading the app CRC", 50);
          this->flash_goto_(FlashStep::VERIFY);
        } else {
          this->flash_status_("In the bootloader: erasing", 5);
          this->flash_goto_(FlashStep::START);
        }
      } else {
        // FAIL 04 (already addressed) or unexpected: try the other probe
        this->flash_tries_++;
        this->flash_wait_until_ = millis() + 50;
      }
      return;
    }
    case FlashStep::BOOT_CRC: {
      if (!fail && cmd == (CMD_CRC_BOOT | 0x80) && len >= 12) {
        const uint32_t size = get_u32(d), expected = get_u32(d + 4), actual = get_u32(d + 8);
        ESP_LOGI(TAG, "Bootloader: size %u, expected 0x%08X, actual 0x%08X", (unsigned) size, (unsigned) expected,
                 (unsigned) actual);
        if (size == 0 || size == 0xFFFFFFFF || expected != actual) {
          this->flash_finish_(false, "The amp's bootloader CRC is not valid; refusing to update (nothing was changed)");
          return;
        }
        this->flash_expect_boot_ = true;
        this->flash_run_attempts_ = 0;
        this->flash_goto_(FlashStep::RUN_BOOT, 300);
        return;
      }
      if (++this->flash_tries_ > MAX_STEP_TRIES) {
        this->flash_finish_(false, "Could not read the amp's bootloader CRC (nothing was changed)");
        return;
      }
      this->flash_wait_until_ = millis() + 300;
      return;
    }
    case FlashStep::RUN_BOOT:
      if (!fail && cmd == (CMD_RUN | 0x80) && len >= 1 && d[0] == 0) {
        this->flash_finish_(false, "The amp refused to start its bootloader (bootloader CRC bad); nothing was changed");
        return;
      }
      // Reply [1] (or FAIL / no reply, handled on timeout): the app is resetting into the bootloader
      this->flash_goto_(FlashStep::DETECT, 700);
      return;
    case FlashStep::START:
      if (!fail && cmd == (CMD_PROG_START_APP | 0x80)) {
        this->flash_offset_ = 0;
        this->flash_status_("Writing", 8);
        this->flash_goto_(FlashStep::CHUNK);
      } else {
        this->flash_restart_write_("erase command rejected");
      }
      return;
    case FlashStep::CHUNK:
      if (!fail && cmd == (CMD_PROG_APP | 0x80)) {
        this->flash_offset_ += std::min(FLASH_CHUNK, this->image_.size() - this->flash_offset_);
        const float pct = 8.0f + 82.0f * this->flash_offset_ / this->image_.size();
        if (this->flash_offset_ >= this->image_.size()) {
          this->flash_status_("Verifying", 90);
          this->flash_goto_(FlashStep::VERIFY);
        } else {
          // Status every ~10 chunks keeps the HA/API traffic down
          if ((this->flash_offset_ / FLASH_CHUNK) % 10 == 0)
            this->flash_status_("Writing", pct);
          this->flash_goto_(FlashStep::CHUNK);
        }
      } else {
        this->flash_restart_write_("chunk rejected");
      }
      return;
    case FlashStep::VERIFY: {
      if (!fail && cmd == (CMD_CRC_APP | 0x80) && len >= 12) {
        const uint32_t size = get_u32(d), expected = get_u32(d + 4), actual = get_u32(d + 8);
        ESP_LOGI(TAG, "App image: size %u, expected 0x%08X, actual 0x%08X", (unsigned) size, (unsigned) expected,
                 (unsigned) actual);
        if (this->flash_dry_run_) {
          if (size == 0 || expected != actual) {
            this->flash_finish_(false, "Dry run: the amp's app CRC is NOT valid; it is waiting in its bootloader");
            return;
          }
          this->image_crc_ = expected;  // CONFIRM expects the existing app back
          this->flash_status_("Dry run: app CRC OK, returning to the app", 75);
          this->flash_run_attempts_ = 0;
          this->flash_goto_(FlashStep::RUN_APP);
          return;
        }
        if (size != this->image_.size() || expected != this->image_crc_ || actual != this->image_crc_) {
          this->flash_restart_write_("verify mismatch");
          return;
        }
        this->flash_status_("Verified; starting the new firmware", 95);
        this->flash_run_attempts_ = 0;
        this->flash_goto_(FlashStep::RUN_APP);
        return;
      }
      if (this->flash_dry_run_) {
        if (++this->flash_tries_ > MAX_STEP_TRIES) {
          this->flash_finish_(false, "Dry run: could not read the app CRC; the amp may be waiting in its bootloader");
          return;
        }
        this->flash_wait_until_ = millis() + 300;
      } else {
        this->flash_restart_write_("verify failed");
      }
      return;
    }
    case FlashStep::RUN_APP:
      if (!fail && cmd == (CMD_RUN | 0x80) && len >= 1 && d[0] == 0) {
        if (this->flash_dry_run_) {
          this->flash_finish_(false, "The bootloader says the app CRC is bad; the amp is waiting in its bootloader");
        } else {
          this->flash_restart_write_("bootloader rejected the image");
        }
        return;
      }
      this->flash_goto_(FlashStep::CONFIRM, 700);
      return;
    case FlashStep::CONFIRM: {
      const int kind = node_kind(req.cmd, cmd, d, len);
      if (kind == 0x09 && req.cmd == CMD_ENUMERATE && len >= 5) {
        const uint32_t sig = get_u32(d + 1);
        this->set_fingerprint_(sig);
        if (this->image_crc_ != 0 && sig != this->image_crc_) {
          char msg[96];
          snprintf(msg, sizeof(msg), "App running, but its fingerprint 0x%08X is not the expected 0x%08X",
                   (unsigned) sig, (unsigned) this->image_crc_);
          this->flash_finish_(false, msg);
          return;
        }
        char msg[96];
        snprintf(msg, sizeof(msg), "%s (firmware 0x%08X, %.1f s)",
                 this->flash_dry_run_ ? "Dry run OK: bootloader round trip works, nothing erased" : "Update OK",
                 (unsigned) sig, (millis() - this->flash_started_) / 1000.0f);
        this->flash_finish_(true, msg);
      } else if (kind == 0x09) {
        // App answered a RUN query but is already addressed: enumerate again for the fingerprint
        this->flash_tries_ = 0;
        this->flash_wait_until_ = millis() + 50;
      } else if (kind == 0x49) {
        if (++this->flash_run_attempts_ > MAX_STEP_TRIES) {
          this->flash_finish_(false, "The bootloader will not start the app; it is waiting in its bootloader");
          return;
        }
        this->flash_goto_(FlashStep::RUN_APP, 300);
      } else {
        this->flash_tries_++;
        this->flash_wait_until_ = millis() + 50;
      }
      return;
    }
    case FlashStep::IDLE:
      return;
  }
}

void TWAmp::flash_on_timeout_() {
  ESP_LOGD(TAG, "No reply in step %u (cmd 0x%02X)", (unsigned) this->flash_step_, this->current_.cmd);
  switch (this->flash_step_) {
    case FlashStep::DETECT:
    case FlashStep::CONFIRM:
      if (++this->flash_tries_ > MAX_DETECT_TRIES) {
        if (this->flash_step_ == FlashStep::CONFIRM) {
          this->flash_finish_(false, "The amp did not come back after the update; check it, then retry");
        } else if (this->flash_expect_boot_) {
          this->flash_finish_(false, "The amp stopped answering while entering its bootloader (nothing was erased)");
        } else {
          this->flash_finish_(false, "The amp is not answering (check the wiring); nothing was changed");
        }
        return;
      }
      this->flash_wait_until_ = millis() + 300;
      return;
    case FlashStep::BOOT_CRC:
    case FlashStep::VERIFY:
      if (this->flash_step_ == FlashStep::VERIFY && !this->flash_dry_run_) {
        this->flash_restart_write_("no reply to verify");
        return;
      }
      if (++this->flash_tries_ > MAX_STEP_TRIES) {
        this->flash_finish_(false, "The amp stopped answering");
        return;
      }
      this->flash_wait_until_ = millis() + 300;
      return;
    case FlashStep::RUN_BOOT:
      this->flash_goto_(FlashStep::DETECT, 500);  // the reply is often lost as the app resets
      return;
    case FlashStep::RUN_APP:
      this->flash_goto_(FlashStep::CONFIRM, 500);
      return;
    case FlashStep::START:
    case FlashStep::CHUNK:
      this->flash_restart_write_("no reply");
      return;
    case FlashStep::IDLE:
      return;
  }
}

void TWAmp::flash_restart_write_(const char *why) {
  ESP_LOGW(TAG, "Write attempt %u failed: %s", this->flash_write_attempt_ + 1, why);
  if (++this->flash_write_attempt_ >= MAX_WRITE_ATTEMPTS) {
    this->flash_finish_(false,
                        "Programming failed 3 times. The amp is waiting in its bootloader: do NOT switch it off, "
                        "upload the image again.");
    return;
  }
  char msg[64];
  snprintf(msg, sizeof(msg), "Retrying (attempt %u of %u): %s", this->flash_write_attempt_ + 1, MAX_WRITE_ATTEMPTS,
           why);
  this->flash_status_(msg, 5);
  // Back to the erase; DETECT finds the bootloader (addressed or not) and continues to START
  this->flash_expect_boot_ = true;
  this->flash_goto_(FlashStep::DETECT, 500);
  this->flash_tries_ = 0;
}

void TWAmp::flash_finish_(bool ok, const std::string &message) {
  if (ok) {
    ESP_LOGI(TAG, "%s", message.c_str());
  } else {
    ESP_LOGE(TAG, "%s", message.c_str());
  }
  this->flash_step_ = FlashStep::IDLE;
  this->image_.clear();
  this->image_.shrink_to_fit();
  // Back to normal operation: reconnect, resubscribe to events, poll
  this->set_link_(LinkState::DISCONNECTED);
  this->flash_status_(message, ok ? 100.0f : 0.0f);
}

}  // namespace twamp
}  // namespace esphome
