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
        [Tooltip("Chance of an Upgrade offer for a class that is already fielded.")]
        [Range(0, 100)] public int upgradeRollPercent = 24;
        [Tooltip("Chance of a Double offer when doubling fits the squad limit. The rest is Reinforce.")]
        [Range(0, 100)] public int doubleRollPercent = 20;

        [Header("Economy")]
        public int winCredits = 30;
        public int lossCredits = 12;
        public int winTrophies = 10;
        public int lossTrophies = 3;
        public int upgradeCostPerLevel = 30;
        public int leagueCreditBonus = 8; // extra credits per league tier
        [Tooltip("Trophies needed for each league, Bronze to Legend: ascending, one per league.")]
        public int[] leagueTrophies = { 0, 200, 500, 900, 1400, 2000 };

        [Header("Rival difficulty curve (by current trophies, ascending)")]
        public RivalStep[] rivalCurve =
        {
            Step(0, 1, 0, 50, Deck(0, 1, 2, 3), Deck(0, 2, 3, 4), Deck(0, 1, 2, 4)),
            Step(20, 1, 2, 40, Deck(0, 1, 4, 5), Deck(2, 3, 4, 5), Deck(0, 1, 2, 3), Deck(1, 3, 4, 5)),
            Step(50, 2, 2, 40, Deck(0, 1, 4, 5), Deck(2, 3, 4, 5), Deck(0, 1, 2, 3), Deck(1, 3, 4, 5)),
            Step(80, 2, 6, 35, Deck(1, 2, 5, 6), Deck(3, 4, 5, 7), Deck(0, 3, 5, 7), Deck(2, 4, 6, 7)),
            Step(120, 3, 6, 35, Deck(1, 2, 5, 6), Deck(3, 4, 5, 7), Deck(0, 3, 5, 7), Deck(2, 4, 6, 7)),
            Step(160, 3, 10, 30, Deck(3, 5, 7, 8), Deck(4, 5, 6, 8), Deck(5, 7, 8, 9), Deck(2, 6, 7, 9)),
            Step(220, 4, 10, 30, Deck(5, 7, 8, 10), Deck(6, 8, 9, 10), Deck(5, 8, 9, 10), Deck(4, 7, 8, 10)),
            Step(320, 4, 14, 20, Deck(6, 8, 10, 11), Deck(7, 8, 9, 11), Deck(7, 8, 10, 11), Deck(8, 9, 10, 11)),
            Step(450, 5, 18, 20, Deck(6, 8, 10, 11), Deck(7, 8, 9, 11), Deck(7, 8, 10, 11), Deck(8, 9, 10, 11)),
            Step(700, 5, 24, 15, Deck(6, 8, 10, 11), Deck(7, 8, 9, 11), Deck(7, 8, 10, 11), Deck(8, 9, 10, 11)),
            Step(1000, 5, 28, 10, Deck(6, 8, 10, 11), Deck(7, 8, 9, 11), Deck(7, 8, 10, 11), Deck(8, 9, 10, 11)),
        };

        static RivalStep Step(int minTrophies, int shipLevel, int commanderPercent, int mistakePercent, params RivalDeck[] decks)
            => new RivalStep { minTrophies = minTrophies, shipLevel = shipLevel, commanderPercent = commanderPercent, mistakePercent = mistakePercent, decks = decks };

        static RivalDeck Deck(params int[] shipIds) => new RivalDeck(shipIds);

        public MatchConfig ToMatchConfig(int commanderPercent = 0, int rivalCommanderPercent = 0, int rivalMistakePercent = 0)
        {
            return new MatchConfig
            {
                RivalCommanderPercent = rivalCommanderPercent,
                RivalMistakePercent = rivalMistakePercent,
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
