#!/bin/sh
# Build the TW Amp application firmware with a chosen toolchain from Z:\toolchains.
#
#   ./build.sh gcc15     Arm GNU Toolchain 15.2.rel1 (current)      -> build/gcc15/
#   ./build.sh gcc463    CodeSourcery 2012.03 (GCC 4.6.3, original) -> build/gcc463/
#
# Run from Git Bash. Output never touches bin/, which holds the historic images.
set -e
cd "$(dirname "$0")"
TC_ROOT="${TC_ROOT:-/z/toolchains}"
case "${1:-gcc15}" in
    gcc15)  TC="$TC_ROOT/arm-gnu-toolchain-15.2.rel1" ;;
    gcc463) TC="$TC_ROOT/arm-none-eabi-2012.03" ;;
    *) echo "usage: $0 [gcc15|gcc463]" >&2; exit 2 ;;
esac
O="build/${1:-gcc15}"
export PATH="$TC/bin:$PATH"
command -v make >/dev/null || { echo "make not found (scoop install make)" >&2; exit 1; }
rm -rf "$O"
make -j8 OUTPUT_DIR="$O" OBJS_DIR="$O/objs" \
    ELFFILE="$O/nu-tiny-m051.elf" BINFILE="$O/nu-tiny-m051.bin" IHEXFILE="$O/nu-tiny-m051.hex" \
    LSSFILE="$O/nu-tiny-m051.lss" MAPFILE="$O/nu-tiny-m051.map"
python -c "
import sys, zlib
d = open(sys.argv[1], 'rb').read(); d += b'\xff' * (-len(d) % 4)
print(f'image: {len(d)} bytes (padded), bootloader CRC32 = 0x{zlib.crc32(d) ^ 0xffffffff:08X}')
" "$O/nu-tiny-m051.bin"
