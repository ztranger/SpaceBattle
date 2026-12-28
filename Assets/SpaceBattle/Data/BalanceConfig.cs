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
        [Tooltip("Credits for reaching levels 1, 2, 3... Levels without credits and cores should give a cosmetic.")]
        public int[] commanderCredits = { 0, 20, 0, 30, 0, 0, 40, 0, 50, 0, 0, 60, 0, 60, 0 };
        public int[] commanderCores = { 0, 0, 5, 0, 0, 10, 0, 10, 0, 0, 15, 0, 20, 0, 0 };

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

        [Header("Ship mastery")]
        public int masteryXpPerMatch = 10; // for each ship in the deck
        public int masteryXpWinBonus = 10;
        [Tooltip("XP for the second level. Each next level takes this much more than the one before.")]
        public int masteryXpStep = 50;
        public int maxMasteryLevel = 10;
        [Tooltip("Cores for reaching levels 1, 2, 3... Levels without cores should give a cosmetic.")]
        public int[] masteryCores = { 0, 0, 5, 0, 5, 0, 10, 0, 10, 0 };
        [Tooltip("Saves refer to cosmetics by their place here: only add to the end, up to 31.")]
        public Cosmetic[] cosmetics =
        {
            new Cosmetic("cobalt", CosmeticSlot.Paint, new Color32(38, 104, 255, 255), 4, 60),
            new Cosmetic("polar", CosmeticSlot.Paint, new Color32(222, 238, 255, 255), 8, 90),
            new Cosmetic("toxin", CosmeticSlot.Paint, new Color32(140, 232, 38, 255), 0, 80),
            new Cosmetic("amethyst", CosmeticSlot.Paint, new Color32(168, 78, 255, 255), 0, 80),
            new Cosmetic("gold", CosmeticSlot.Paint, new Color32(255, 200, 56, 255), 10, 0),
            new Cosmetic("emerald", CosmeticSlot.Trail, new Color32(38, 255, 132, 255), 2, 30),
            new Cosmetic("plasma", CosmeticSlot.Trail, new Color32(178, 84, 255, 255), 6, 50),
            new Cosmetic("starlight", CosmeticSlot.Trail, new Color32(214, 230, 255, 255), 0, 60),
            new Cosmetic("comet", CosmeticSlot.Trail, new Color32(196, 255, 40, 255), 0, 0, 5),
            new Cosmetic("aurora", CosmeticSlot.Trail, new Color32(255, 92, 226, 255), 0, 0, 10),
            new Cosmetic("flagship", CosmeticSlot.Paint, new Color32(134, 146, 182, 255), 0, 0, 15),
        };

        [Header("Daily quests")]
        public int questCredits = 10; // for each of the three
        public int questChestCredits = 20; // for all three
        public int questChestCores = 5;

        [Header("Login gifts")]
        [Tooltip("Credits for each day of the calendar. It then starts again; skipped days do not reset it.")]
        public int[] giftCredits = { 10, 10, 15, 15, 20, 20, 40 };
        public int lastGiftCores = 10; // on the last day of the calendar

        [Header("Duel of the Day")]
        public int dailyDuelAttempts = 3;
        public int dailyDuelShipLevel = 3; // both fleets are lent at this level
        [Range(0, 100)] public int dailyDuelMistakePercent = 25; // chance that a bot pick is random
        public int dailyDuelLifeCredits = 5; // for each life kept in a won duel
        [Tooltip("One per day, in turn. Many seeds are decided by the fleets they deal: DailyServiceTests names those to replace.")]
        public int[] dailyDuelSeeds =
        {
            7919, 15838, 47514, 71271, 79190, 134623, 150461, 174218, 316760, 340517, 395950, 403869,
            554330, 578087, 586006, 593925, 601844, 625601, 649358, 673115, 696872, 704791, 752305, 799819,
            815657, 855252, 879009, 934442, 950280, 958199, 981956, 1021551, 1045308, 1069065, 1140336, 1148255,
            1179931, 1195769, 1227445, 1274959, 1282878, 1298716, 1314554, 1377906, 1385825, 1425420, 1433339, 1472934,
            1496691, 1520448, 1552124, 1567962, 1615476, 1678828, 1686747, 1734261, 1742180, 1750099, 1773856, 1805532
        };

        [Header("Rival difficulty curve (by current trophies, ascending)")]
        public RivalStep[] rivalCurve =
        {
            Step(0, 1, 0, 50, Deck(0, 1, 2, 3), Deck(0, 2, 3, 4), Deck(0, 1, 2, 4)),
            Step(20, 1, 2, 40, Deck(0, 1, 4, 5), Deck(2, 3, 4, 5), Deck(0, 1, 2, 3), Deck(1, 3, 4, 5)),
            Step(50, 2, 2, 40, Deck(0, 1, 4, 5), Deck(2, 3, 4, 5), Deck(0, 1, 2, 3), Deck(1, 3, 4, 5)),
            Step(80, 2, 2, 40, Deck(1, 2, 5, 6), Deck(3, 4, 5, 7), Deck(0, 3, 5, 7), Deck(2, 4, 6, 7)),
            Step(120, 3, 6, 35, Deck(1, 2, 5, 6), Deck(3, 4, 5, 7), Deck(0, 3, 5, 7), Deck(2, 4, 6, 7)),
            Step(160, 3, 6, 30, Deck(3, 5, 7, 8), Deck(4, 5, 6, 8), Deck(5, 7, 8, 9), Deck(2, 6, 7, 9)),
            Step(220, 3, 14, 25, Deck(5, 7, 8, 10), Deck(6, 8, 9, 10), Deck(5, 8, 9, 10), Deck(4, 7, 8, 10)),
            Step(320, 4, 14, 25, Deck(6, 8, 10, 11), Deck(7, 8, 9, 11), Deck(7, 8, 10, 11), Deck(8, 9, 10, 11)),
            Step(450, 5, 12, 20, Deck(6, 8, 10, 11), Deck(7, 8, 9, 11), Deck(7, 8, 10, 11), Deck(8, 9, 10, 11)),
            Step(700, 5, 18, 15, Deck(6, 8, 10, 11), Deck(7, 8, 9, 11), Deck(7, 8, 10, 11), Deck(8, 9, 10, 11)),
            Step(1000, 5, 24, 10, Deck(6, 8, 10, 11), Deck(7, 8, 9, 11), Deck(7, 8, 10, 11), Deck(8, 9, 10, 11)),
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
