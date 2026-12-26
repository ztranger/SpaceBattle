namespace SpaceBattle.Core.Numerics
{
    /// <summary>
    /// Order-sensitive 64-bit fingerprint (FNV-1a) of simulation state. Detects two runs
    /// drifting apart; it is not a cryptographic signature.
    /// </summary>
    public struct StateHash
    {
        const ulong Offset = 14695981039346656037UL;
        const ulong Prime = 1099511628211UL;

        ulong state;
        bool started;

        public ulong Value => started ? state : Offset;

        public void Add(int value)
        {
            ulong h = Value;
            uint bits = unchecked((uint)value);
            unchecked
            {
                for (int shift = 0; shift < 32; shift += 8)
                    h = (h ^ ((bits >> shift) & 0xFF)) * Prime;
            }
            state = h;
            started = true;
        }
    }
}
