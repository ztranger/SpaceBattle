using System;

namespace SpaceBattle.Meta
{
    /// <summary>Mastery and looks of one ship. Rules live in MasteryService.</summary>
    [Serializable]
    public sealed class ShipProgress
    {
        public int xp;
        public int bought; // bitmask of cosmetics paid for with cores; those given by mastery are not here
        public int paint;  // id of the cosmetic in use, 0 = stock
        public int trail;
    }
}
