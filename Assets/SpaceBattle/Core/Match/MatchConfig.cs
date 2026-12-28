using System;

namespace SpaceBattle.Core.Match
{
    /// <summary>
    /// Plain rule numbers the match and battle need. Produced from the Data layer's
    /// BalanceConfig (ScriptableObject) so designers tune values without code.
    /// </summary>
    [Serializable]
    public sealed class MatchConfig
    {
        public int StartingLives = 4;
        public int SquadLimit = 8; // squads of one class
        public int PicksPerRound = 3;
        public int ComebackPicks = 4;
        public int OffersPerPick = 3;
        public int TicksPerSecond = 20;
        public int BattleTimeoutSeconds = 22;
        public int PerLevelPercent = 15; // for a ship level, and for an upgrade drafted in the match
        public int CommanderPercent = 0;      // player's Commander-Path bonus
        public int RivalCommanderPercent = 0; // opponent's bonus
        public int RivalMistakePercent = 0;   // chance that a bot pick is random
        public int CounterBonusPercent = 50;  // extra damage vs the role you counter
        public int UpgradeRollPercent = 24;   // chance of an Upgrade offer for a fielded class
        public int DoubleRollPercent = 20;    // chance of a Double offer when doubling fits the limit
    }
}
