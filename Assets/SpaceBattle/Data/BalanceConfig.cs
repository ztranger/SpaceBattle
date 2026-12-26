using UnityEngine;
using SpaceBattle.Core.Match;

namespace SpaceBattle.Data
{
    /// <summary>Single source of truth for tunable numbers. Edited in the inspector.</summary>
    [CreateAssetMenu(menuName = "Star Draft/Balance Config", fileName = "BalanceConfig")]
    public sealed class BalanceConfig : ScriptableObject
    {
        [Header("Match")]
        public int startingLives = 4;
        public int squadLimit = 12;
        public int picksPerRound = 3;
        public int comebackPicks = 4;
        public int offersPerPick = 3;

        [Header("Battle")]
        public int ticksPerSecond = 20;
        public int battleTimeoutSeconds = 22;

        [Header("Progression")]
        public int perLevelPercent = 15;
        public int maxShipLevel = 5;

        [Header("Combat")]
        [Range(0, 200)] public int counterBonusPercent = 50; // bonus damage vs the countered role

        [Header("Commander Path")]
        public int maxCommanderLevel = 15;
        public int commanderXpPerLevel = 100;
        public int commanderXpPerMatch = 10;
        public int commanderXpWinBonus = 10;
        [Range(0, 20)] public int commanderBonusPerLevel = 2;

        [Header("Draft odds")]
        [Range(0, 100)] public int upgradeRollPercent = 24;
        [Range(0, 100)] public int doubleRollPercent = 44;

        [Header("Economy")]
        public int winCredits = 30;
        public int lossCredits = 12;
        public int winTrophies = 10;
        public int lossTrophies = 3;
        public int upgradeCostPerLevel = 30;
        public int leagueCreditBonus = 8; // extra credits per league tier

        public MatchConfig ToMatchConfig(int commanderPercent = 0, int rivalCommanderPercent = 0)
        {
            return new MatchConfig
            {
                RivalCommanderPercent = rivalCommanderPercent,
                StartingLives = startingLives,
                SquadLimit = squadLimit,
                PicksPerRound = picksPerRound,
                ComebackPicks = comebackPicks,
                OffersPerPick = offersPerPick,
                TicksPerSecond = ticksPerSecond,
                BattleTimeoutSeconds = battleTimeoutSeconds,
                PerLevelPercent = perLevelPercent,
                CommanderPercent = commanderPercent,
                CounterBonusPercent = counterBonusPercent,
                UpgradeRollPercent = upgradeRollPercent,
                DoubleRollPercent = doubleRollPercent
            };
        }
    }
}
