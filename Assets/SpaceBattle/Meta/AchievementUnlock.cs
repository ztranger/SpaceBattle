using SpaceBattle.Data;

namespace SpaceBattle.Meta
{
    /// <summary>One tier of an achievement that has just been reached and paid.</summary>
    public readonly struct AchievementUnlock
    {
        public readonly Achievement Achievement;
        public readonly int Tier; // from 1
        public readonly int Ship; // -1 for the player's own achievements

        public AchievementUnlock(Achievement achievement, int tier, int ship)
        {
            Achievement = achievement;
            Tier = tier;
            Ship = ship;
        }

        public int Cores => Achievement.cores[Tier - 1];
    }
}
