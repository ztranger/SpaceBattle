using SpaceBattle.Core.Numerics;

namespace SpaceBattle.Core.Rng
{
    /// <summary>
    /// Deterministic, cross-session-stable PRNG (xorshift128) seeded via SplitMix.
    /// The game never uses UnityEngine.Random in the simulation so that a given
    /// seed always produces the same match. This is the basis for replays and,
    /// later, server-side verification of battles.
    /// </summary>
    public sealed class DeterministicRandom
    {
        uint x, y, z, w;

        public DeterministicRandom(int seed)
        {
            uint s = (uint)seed;
            x = SplitMix(ref s);
            y = SplitMix(ref s);
            z = SplitMix(ref s);
            w = SplitMix(ref s);
            if ((x | y | z | w) == 0u) x = 0x9E3779B9u; // avoid the all-zero state
        }

        static uint SplitMix(ref uint s)
        {
            s += 0x9E3779B9u;
            uint v = s;
            v = (v ^ (v >> 16)) * 0x21F0AAADu;
            v = (v ^ (v >> 15)) * 0x735A2D97u;
            return v ^ (v >> 15);
        }

        public uint NextUInt()
        {
            uint t = x ^ (x << 11);
            x = y; y = z; z = w;
            w = w ^ (w >> 19) ^ t ^ (t >> 8);
            return w;
        }

        /// <summary>Returns a value in [0, max).</summary>
        public int NextInt(int max)
        {
            if (max <= 0) return 0;
            return (int)(NextUInt() % (uint)max);
        }

        /// <summary>Returns a value in [min, max).</summary>
        public int NextInt(int min, int max)
        {
            if (max <= min) return min;
            return min + (int)(NextUInt() % (uint)(max - min));
        }

        public void AddTo(ref StateHash hash)
        {
            unchecked
            {
                hash.Add((int)x);
                hash.Add((int)y);
                hash.Add((int)z);
                hash.Add((int)w);
            }
        }
    }
}
