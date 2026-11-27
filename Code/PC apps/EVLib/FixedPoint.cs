using System;
using System.Collections.Generic;
using System.Text;

namespace EVLibs
{
    public static class FixedPoint
    {
        public const Int16 DefaultQ = 13;

        public static float QtoF(Int16 val) { return QtoF(val, DefaultQ); }
        public static float QtoF(Int16 val, Int16 qx)
        {
            return (float)val / (float)((Int16)1 << qx);
        }

        public static Int16 FtoQ(float val) { return FtoQ(val, DefaultQ); }
        public static Int16 FtoQ(float val, Int16 qx)
        {
            return (Int16)(val * (float)(1L << qx) + 0.5F*Math.Sign(val));
        }

        public static float MaxQx(Int16 qx)
        {
            return QtoF(Int16.MaxValue, qx);
        }
        public static float MinQx(Int16 qx)
        {
            return QtoF(Int16.MinValue, qx);
        }
    }
}
