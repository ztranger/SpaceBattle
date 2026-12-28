using System;

namespace SpaceBattle.Meta
{
    /// <summary>
    /// Mastery, looks and lifetime statistics of one ship. Rules for the first two live in
    /// MasteryService, for the statistics in AchievementService.
    /// </summary>
    [Serializable]
    public sealed class ShipProgress
    {
        public int xp;
        public int bought; // bitmask of cosmetics paid for with cores; those given by mastery are not here
        public int paint;  // id of the cosmetic in use, 0 = stock
        public int trail;

        // Duels for trophies the ship was in the deck for.
        public int duels;
        public int wins;
        public int drafted; // offers for it taken
        public long damage;
        public int bestDamage; // in one duel
        public int kills;
        public int losses;
        public int[] paid = { }; // tiers paid, by place in BalanceConfig.shipAchievements
    }
}
