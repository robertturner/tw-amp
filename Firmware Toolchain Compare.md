# TW Amp firmware: GCC 4.6.3 vs GCC 15.2 comparison

Date: 2026-11-28. Source: `Code/trunk` at the SVN r28 import (plus two header fixes, below).

## 1. The 2013 binary is reproducible from git

Built with the original compiler (`Z:\toolchains\arm-none-eabi-2012.03`, Sourcery CodeBench Lite 2012.03-56, GCC 4.6.3):

- The current source differs from `bin/nu-tiny-m051 11.09.2013.bin` in **4 bytes only**: the four copies of `paramDefaults[AUTOMUTE_ANALOG_INPUT]`, which is `0xDF` in source and `0xAF` in the binary.
- `params.h` was saved at 13:15 on 11 Sep 2013, eight minutes after the binary (13:07), and never rebuilt.
- With that value set back to `0xAF`, the build is **byte-for-byte identical** to `nu-tiny-m051 11.09.2013.bin`.

So the symbolized ELF from `./build.sh gcc463` describes the firmware that was last built in 2013.

Image fingerprints (bootloader CRC32 = zlib CRC32 with no final XOR, over the image padded to 4 bytes). The amp reports this value as `sig32` in the Enumerate reply:

| Image | Size | CRC32 |
|---|---|---|
| `nu-tiny-m051 11.09.2013.bin` (2013) | 9024 | `0xF1CC1200` |
| `nu-tiny-m051 27.10.2012.bin` / `8.11.2012.bin` / `nu-tiny-m051.bin` (2012) | 8840 | `0x50E57915` |
| Current source, GCC 4.6.3 (`0xDF`) | 9024 | `0x520616F5` |
| Current source, GCC 15.2 | 10192 | `0x9296D23C` |
| Bootloader `twamp_boot1.bin` | 3984 | `0x2B9C145C` |

## 2. Changes needed for GCC 15

- `arm_cm0/lib/strnlen.c`: the newlib `_DEFUN`/`_CONST` macros no longer exist, so it is now a plain ANSI definition.
- `arm_cm0/lib/itoa.c`: `itoa(long, …)` became `itoa(int, …)` to match newlib's prototype. `long` and `int` are the same 32-bit type on Cortex-M0. `itoa` is unused and dropped by `--gc-sections` anyway.

Neither change alters the GCC 4.6.3 output.

## 3. Deep compare (GCC 4.6.3 ELF vs GCC 15.2 ELF, same source)

| Check | Result |
|---|---|
| Vector table | All 48 slots resolve to the same handlers, and the initial SP is the same (`0x20000FFC`). |
| Startup (`Reset_Handler`, `Boot_Init`, both `naked`) | Same `.data` copy, `.bss` zero, preinit/`_init`/init_array calls, then `Board_LateInit`, `Board_StartScheduler`, `main`. GCC 15 reorders the loops but uses no stack. |
| Function set | Every application function exists in both. Removed: `.udivsi3_skip_div0_test` (libgcc internals). Added: `memset`, called once from `Tas5508::SetVol` to zero two bytes of a local array; it is a plain byte loop with no self-recursion. |
| Code size | `.text` 8844 → 10144 (+15%). Most of it is the unrolled CRC-8 and CRC-32 loops and the larger libgcc `__udivsi3`. Flash is 64 KB. |
| RAM | `.bss` 1728 → 1720, `.data` 176 → 48. GCC 15 drops the three unused copies of the `static paramDefaults` array that sits in a header. Free stack space grows by about 136 bytes. |
| Peripheral access width | In every function that touches peripheral addresses, the byte/halfword/word access mix is unchanged. Volatile bit-field registers are still accessed as 32-bit words. |
| Worst-case stack, per `tools/stackdepth.py` (conservative) | `main` 152 → 156, UART IRQs 448 → 400, SysTick 448 → 400. No path got deeper; the command processor frame shrank from 88 to 72 bytes. There is one stack (MSP) from `0x20000FFC` down, with about 2.3 KB free above `.data`. |
| `main` | Identical call sequence. |
| Static constructors | They initialise the same objects; only the RAM addresses differ. |
| New warnings | `-Wregister` (C++17; ignored), an inline note, unused variables, a sign-compare at `cmdProc.cpp:303`, and a narrowing conversion at `cs8416.cpp:57`. The last one truncates the same way under both compilers. |

### Latent bug exposed by the new compiler (fix before flashing)

`FirmwareManager::readWord/writeWord/erasePage` (`arm_cm0/m051/firmware_updater.cpp`) build an `ISPCMD_t` union on the stack and set only `FCTRL`, `FCEN` and `FOEN`; the rest of the word is uninitialised.

- GCC 4.6.3 happened to load a clean constant (`0x00`, `0x21`, `0x22`).
- GCC 15 does a read-modify-write on whatever is on the stack, so the reserved upper bits of `FMC->ISPCMD` receive garbage.
- Fix: zero the union before setting the fields.

The bootloader has the same code, but it stays as built and is not reflashed.

### Pre-existing issues seen during the compare (not compiler-related)

- **I²C pass-through (`0x1A`):** `uint8_t respBuff[rxLen + 1]` is a VLA sized by the host, up to 256 bytes, inside the UART ISR. It fits in today's free RAM, but it should be clamped.
- **`paramDefaults` is `static` in a header:** every file that includes it gets its own copy. This is harmless, and GCC 15 drops the unused ones.

## 4. Building

From Git Bash: `Code/trunk/build.sh gcc15` or `build.sh gcc463`. The toolchains are in `Z:\toolchains`, and `make` comes from scoop. The script prints the padded size and the CRC32 the bootloader expects.
