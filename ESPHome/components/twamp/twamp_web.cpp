// Web page and endpoints for amp firmware updates, served by ESPHome's built-in web server:
//   GET  /twamp          upload page
//   GET  /twamp/status   JSON status
//   POST /twamp/update   raw image body (Content-Type: application/octet-stream)
//   POST /twamp/dryrun   bootloader round trip, nothing erased
// If update_password is set, POSTs need header "X-TWAmp-Password: <password>".
// These run on the web server task: they only stage data under web_mutex_ and arm the update;
// all serial traffic happens in TWAmp::loop().

#include "twamp.h"

#include "esphome/core/log.h"

namespace esphome {
namespace twamp {

static const char *const TAG = "twamp.web";

static const char PAGE_HTML[] = R"HTML(<!doctype html>
<html><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>TW Amp firmware</title>
<style>
body{font-family:system-ui,sans-serif;max-width:640px;margin:2em auto;padding:0 1em;line-height:1.5}
input,button{font:inherit;margin:.25em 0}button{padding:.4em 1em}
progress{width:100%;height:1.2em}#st{font-weight:600}small{color:#666}
</style></head><body>
<h1>TW Amp firmware</h1>
<p id="fw">Amp firmware: &hellip;</p>
<p><input type="file" id="f" accept=".bin"><br>
<input type="password" id="pw" placeholder="Update password" autocomplete="off"></p>
<p><button id="up">Upload and flash</button> <button id="dry">Bootloader dry run</button></p>
<progress id="pr" max="100" value="0"></progress>
<p id="st">&hellip;</p>
<p><small>The image is checked and held on the bridge before anything is erased. Keep the amp
switched on until the status says the update is finished (about 20 seconds).</small></p>
<script>
const $=id=>document.getElementById(id);
async function post(url,body,type){
  const r=await fetch(url,{method:'POST',headers:{'Content-Type':type,'X-TWAmp-Password':$('pw').value},body});
  return (r.ok?'':'Error '+r.status+': ')+await r.text();
}
$('up').onclick=async()=>{
  const f=$('f').files[0];
  if(!f){alert('Choose the amp .bin file first');return;}
  if(!confirm('Flash '+f.name+' ('+f.size+' bytes) to the amp?'))return;
  $('st').textContent='Uploading…';
  $('st').textContent=await post('/twamp/update',await f.arrayBuffer(),'application/octet-stream');
};
$('dry').onclick=async()=>{$('st').textContent=await post('/twamp/dryrun','x','text/plain');};
async function poll(){
  try{
    const s=await (await fetch('/twamp/status')).json();
    $('st').textContent=s.status;$('pr').value=s.progress;
    $('fw').textContent='Amp firmware: '+s.amp_firmware+' ('+s.link+')';
    $('up').disabled=$('dry').disabled=s.busy;
  }catch(e){}
  setTimeout(poll,1000);
}
poll();
</script></body></html>
)HTML";

static std::string json_escape(const std::string &s) {
  std::string out;
  for (char c : s) {
    if (c == '"' || c == '\\') {
      out += '\\';
      out += c;
    } else if ((unsigned char) c >= 0x20) {
      out += c;
    }
  }
  return out;
}

// ---------------------------------------------------------------- handler

bool TWAmpWebHandler::canHandle(AsyncWebServerRequest *request) const {
  char buf[AsyncWebServerRequest::URL_BUF_SIZE];
  const StringRef url = request->url_to(buf);
  if (request->method() == HTTP_GET)
    return url == "/twamp" || url == "/twamp/" || url == "/twamp/status";
  if (request->method() == HTTP_POST)
    return url == "/twamp/update" || url == "/twamp/dryrun";
  return false;
}

void TWAmpWebHandler::handleBody(AsyncWebServerRequest *request, uint8_t *data, size_t len, size_t index,
                                 size_t total) {
  char buf[AsyncWebServerRequest::URL_BUF_SIZE];
  if (!(request->url_to(buf) == "/twamp/update"))
    return;
  if (index == 0) {
    std::string error;
    if (!this->parent_->web_password_ok(request) || !this->parent_->web_stage_begin(total, error))
      return;  // handleRequest reports the reason
  }
  this->parent_->web_stage_data(index, data, len);
}

void TWAmpWebHandler::handleRequest(AsyncWebServerRequest *request) {
  char buf[AsyncWebServerRequest::URL_BUF_SIZE];
  const StringRef url = request->url_to(buf);

  if (request->method() == HTTP_GET) {
    if (url == "/twamp/status") {
      const std::string json = this->parent_->web_status_json();
      request->send(200, "application/json", json.c_str());
    } else {
      request->send(200, "text/html", PAGE_HTML);
    }
    return;
  }

  if (!this->parent_->web_password_ok(request)) {
    request->send(401, "text/plain", "Wrong or missing update password");
    return;
  }
  std::string message;
  bool ok;
  if (url == "/twamp/update") {
    ok = this->parent_->web_stage_end(message);
  } else {
    ok = this->parent_->web_request_dry_run(message);
  }
  request->send(ok ? 200 : 400, "text/plain", message.c_str());
}

// ---------------------------------------------------------------- TWAmp side (thread-safe)

bool TWAmp::web_password_ok(AsyncWebServerRequest *request) const {
  if (this->update_password_ == nullptr || this->update_password_[0] == '\0')
    return true;
  auto hdr = request->get_header("X-TWAmp-Password");
  return hdr.has_value() && hdr.value() == this->update_password_;
}

bool TWAmp::web_stage_begin(size_t total, std::string &error) {
  std::lock_guard<std::mutex> lock(this->web_mutex_);
  this->staged_.clear();
  this->staging_ = false;
  if (this->status_busy_ || this->armed_.load() != 0) {
    error = "An update is already running";
    return false;
  }
  if (total < 1024 || total > 0xFFFF) {
    error = "Image size out of range";
    return false;
  }
  this->staged_.resize(total);
  this->staging_ = true;
  return true;
}

void TWAmp::web_stage_data(size_t index, const uint8_t *data, size_t len) {
  std::lock_guard<std::mutex> lock(this->web_mutex_);
  if (!this->staging_ || index + len > this->staged_.size())
    return;
  memcpy(this->staged_.data() + index, data, len);
}

bool TWAmp::web_stage_end(std::string &message) {
  std::lock_guard<std::mutex> lock(this->web_mutex_);
  if (this->status_busy_ || this->armed_.load() != 0) {
    message = "An update is already running";
    return false;
  }
  if (!this->staging_ || this->staged_.empty()) {
    this->staged_.clear();
    message = "No image received (size must be 1 KB to 64 KB, Content-Type application/octet-stream)";
    return false;
  }
  this->staging_ = false;
  std::vector<uint8_t> &img = this->staged_;
  while (img.size() % 4 != 0)
    img.push_back(0xFF);  // the bootloader writes whole words
  // Sanity check: an M0516 application starts with its vector table
  const uint32_t sp = img[0] | (img[1] << 8) | (img[2] << 16) | ((uint32_t) img[3] << 24);
  const uint32_t rv = img[4] | (img[5] << 8) | (img[6] << 16) | ((uint32_t) img[7] << 24);
  if ((sp & 0xFFFF0000) != 0x20000000 || (rv & 1) == 0 || rv >= img.size()) {
    img.clear();
    char m[96];
    snprintf(m, sizeof(m), "Not an M0516 app image (SP 0x%08X, reset 0x%08X)", (unsigned) sp, (unsigned) rv);
    message = m;
    return false;
  }
  const uint32_t crc = image_crc32_(img);
  char m[128];
  snprintf(m, sizeof(m), "Accepted %u bytes (CRC32 0x%08X); updating the amp now", (unsigned) img.size(),
           (unsigned) crc);
  message = m;
  ESP_LOGI(TAG, "%s", m);
  this->status_text_ = "Image accepted; starting";
  this->status_progress_ = 0;
  this->status_busy_ = true;
  this->armed_.store(1);
  return true;
}

bool TWAmp::web_request_dry_run(std::string &message) {
  std::lock_guard<std::mutex> lock(this->web_mutex_);
  if (this->status_busy_ || this->armed_.load() != 0) {
    message = "An update is already running";
    return false;
  }
  this->status_text_ = "Dry run requested";
  this->status_busy_ = true;
  this->armed_.store(2);
  message = "Dry run started";
  return true;
}

std::string TWAmp::web_status_json() {
  std::lock_guard<std::mutex> lock(this->web_mutex_);
  const char *link = this->link_ == LinkState::CONNECTED    ? "connected"
                     : this->link_ == LinkState::FLASHING   ? "updating"
                     : this->link_ == LinkState::BOOTLOADER ? "bootloader"
                                                            : "disconnected";
  char fw[12];
  snprintf(fw, sizeof(fw), "0x%08X", (unsigned) this->amp_sig_);
  char head[160];
  snprintf(head, sizeof(head), "{\"busy\":%s,\"progress\":%.0f,\"link\":\"%s\",\"amp_firmware\":\"%s\",\"status\":\"",
           this->status_busy_ ? "true" : "false", this->status_progress_, link,
           this->amp_sig_ ? fw : "unknown");
  return std::string(head) + json_escape(this->status_text_) + "\"}";
}

}  // namespace twamp
}  // namespace esphome
