using System;

namespace SpaceBattle.Meta
{
    /// <summary>The player's record in duels for trophies. Rules live in AchievementService.</summary>
    [Serializable]
    public sealed class CareerState
    {
        public int wins;
        public int streak; // wins in a row up to now
        public int bestStreak;
        public int flawlessWins; // without losing a life
        public int dailyDuelWins; // days the Duel of the Day was won on
        public int[] paid = { }; // tiers paid, by place in BalanceConfig.achievements
    }
}
