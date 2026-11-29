"""End-to-end test of the TW Amp bridge through the ESPHome native API (what Home Assistant uses).

Changes treble, volume, mute and power, checks each takes effect, and restores everything.
Usage (ESPHome's venv has aioesphomeapi):
    python e2e_test.py --host 10.1.1.122 --secrets ../secrets.yaml
"""
import argparse
import asyncio
import inspect
import re
import sys
import time

from aioesphomeapi import APIClient


def read_secret(path, key):
    for line in open(path, encoding="utf-8"):
        m = re.match(rf'^{key}:\s*"?([^"\n]*)"?', line)
        if m:
            return m.group(1).strip()
    raise SystemExit(f"{key} not found in {path}")


async def call(fn, *args, **kwargs):
    r = fn(*args, **kwargs)
    if inspect.isawaitable(r):
        await r


async def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--host", default="tw-amp.local")
    ap.add_argument("--secrets", default="secrets.yaml")
    args = ap.parse_args()

    cli = APIClient(args.host, 6053, None, noise_psk=read_secret(args.secrets, "api_encryption_key"),
                    client_info="twamp-e2e")
    await cli.connect(login=True)
    entities, _ = await cli.list_entities_services()
    by_name = {e.name: e for e in entities}
    states = {}
    changed = asyncio.Event()

    def on_state(s):
        states[s.key] = s
        changed.set()

    cli.subscribe_states(on_state)
    await asyncio.sleep(2.0)

    def st(name):
        s = states.get(by_name[name].key)
        return None if s is None else s.state

    fails = 0

    def check(label, ok, detail=""):
        nonlocal fails
        fails += 0 if ok else 1
        print(f"{'PASS' if ok else 'FAIL'}  {label:46s} {detail}")

    async def wait_for(name, pred, timeout=4.0):
        t0 = time.monotonic()
        while time.monotonic() - t0 < timeout:
            v = st(name)
            if v is not None and pred(v):
                return True, v, time.monotonic() - t0
            changed.clear()
            try:
                await asyncio.wait_for(changed.wait(), 0.25)
            except asyncio.TimeoutError:
                pass
        return False, st(name), timeout

    print("Entities:", ", ".join(sorted(by_name)))
    for n in ("Amp link", "Amp state", "Amp firmware", "Input", "Volume", "Bass", "Treble", "Power", "Mute",
              "Signal present", "Music present", "Clip"):
        if n in by_name:
            print(f"  {n:16s} = {st(n)}")

    check("Amp link connected", st("Amp link") is True)
    check("Amp firmware fingerprint known", bool(re.match(r"^0x[0-9A-F]{8}$", st("Amp firmware") or "")),
          f"{st('Amp firmware')}")
    vol0, treble0 = st("Volume"), st("Treble")

    # Treble (number, deferred save) and back
    await call(cli.number_command, by_name["Treble"].key, 1.0)
    ok, v, t = await wait_for("Treble", lambda v: v == 1.0)
    check("Treble -> +1", ok, f"{v} after {t:.2f} s")
    await call(cli.number_command, by_name["Treble"].key, treble0)
    ok, v, t = await wait_for("Treble", lambda v: v == treble0)
    check("Treble restored", ok, f"{v}")

    # Volume (coalesced, deferred save) and back; confirm the amp kept it after a poll
    await call(cli.number_command, by_name["Volume"].key, -10.0)
    await asyncio.sleep(6.0)  # one full poll cycle
    check("Volume -> -10 dB (survives a poll)", st("Volume") == -10.0, f"{st('Volume')}")
    await call(cli.number_command, by_name["Volume"].key, vol0)
    await asyncio.sleep(1.5)

    # Mute and unmute: volume comes back
    await call(cli.switch_command, by_name["Mute"].key, True)
    ok, v, t = await wait_for("Mute", lambda v: v is True)
    check("Mute on", ok)
    await asyncio.sleep(6.0)
    check("Mute still on after a poll", st("Mute") is True)
    await call(cli.switch_command, by_name["Mute"].key, False)
    ok, v, t = await wait_for("Mute", lambda v: v is False)
    await asyncio.sleep(6.0)
    check("Unmute restores the volume", st("Mute") is False and st("Volume") == vol0, f"volume {st('Volume')}")

    # Power: standby and back
    await call(cli.switch_command, by_name["Power"].key, False)
    ok, v, t = await wait_for("Amp state", lambda v: v == "Standby", 8.0)
    check("Power off -> Standby", ok, f"'{v}' after {t:.1f} s")
    await call(cli.switch_command, by_name["Power"].key, True)
    ok, v, t = await wait_for("Amp state", lambda v: v == "Run", 8.0)
    check("Power on -> Run", ok, f"'{v}' after {t:.1f} s")

    print("Final:", {n: st(n) for n in ("Volume", "Bass", "Treble", "Mute", "Power", "Amp state")})
    await cli.disconnect()
    print("ALL CHECKS PASSED" if not fails else f"{fails} check(s) FAILED")
    return fails


if __name__ == "__main__":
    sys.exit(asyncio.run(main()))
