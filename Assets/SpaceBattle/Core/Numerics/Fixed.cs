using System;

namespace SpaceBattle.Core.Numerics
{
    /// <summary>
    /// 16.16 fixed-point helpers. The simulation stores positions, ranges and speeds as
    /// plain ints in these units, so every platform computes exactly the same battle.
    /// </summary>
    public static class Fixed
    {
        public const int One = 1 << 16;

        /// <summary>For authored data entering the simulation; never for values computed inside it.</summary>
        public static int FromFloat(float value) => (int)Math.Round((double)value * One);

        /// <summary>For views only.</summary>
        public static float ToFloat(int value) => value / (float)One;

        /// <summary>Integer square root, rounded down.</summary>
        public static long Sqrt(long value)
        {
            if (value <= 0) return 0;
            long result = 0;
            long bit = 1L << 62;
            while (bit > value) bit >>= 2;
            while (bit != 0)
            {
                if (value >= result + bit)
                {
                    value -= result + bit;
                    result = (result >> 1) + bit;
                }
                else
                {
                    result >>= 1;
                }
                bit >>= 2;
            }
            return result;
        }
    }
}
