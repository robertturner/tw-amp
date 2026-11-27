using System;
using System.Collections.Generic;
using System.Text;

namespace EVLibs
{
    class ByteUtils
    {
        public static byte HighByte(UInt16 word) { return (byte)(word >> 8); }
        public static byte LowByte(UInt16 word) { return (byte)(word & 0x00FF); }
    }
}
