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
        [Tooltip("The most squads of one class in a formation. A squad is as many ships as one reinforcement adds.")]
        public int squadLimit = 8;
        public int picksPerRound = 3;
        public int comebackPicks = 4;
        public int offersPerPick = 3;

        [Header("Battle")]
        public int ticksPerSecond = 20;
        public int battleTimeoutSeconds = 22;

        [Header("Progression")]
        [Tooltip("Hull and damage for each ship level, and for each upgrade drafted in a match.")]
        public int perLevelPercent = 15;
        public int maxShipLevel = 15;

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

        [Header("Player name")]
        public int freeRenames = 2;
        public int renameCores = 50; // for each change after the free ones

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
            new Cosmetic("nebula", CosmeticSlot.Paint, new Color32(255, 108, 236, 255), 0, 0, 0, 1),
            new Cosmetic("glacier", CosmeticSlot.Paint, new Color32(72, 226, 240, 255), 0, 0, 0, 2),
            new Cosmetic("jade", CosmeticSlot.Paint, new Color32(20, 186, 112, 255), 0, 0, 0, 3),
            new Cosmetic("onyx", CosmeticSlot.Paint, new Color32(58, 64, 92, 255), 0, 0, 0, 4),
        };

        [Header("Achievements")]
        [Tooltip("The player's own. Saves refer to achievements by their place here: only add to the end.")]
        public Achievement[] achievements =
        {
            Goal("wins", AchievementMetric.Wins, 10, 50, 200),
            Goal("kills", AchievementMetric.Kills, 1000, 5000, 20000),
            Goal("trophies", AchievementMetric.Trophies, 100, 500, 1400),
            Goal("streak", AchievementMetric.WinStreak, 3, 6, 10),
            Goal("flawless", AchievementMetric.FlawlessWins, 1, 10, 40),
            Goal("daily", AchievementMetric.DailyDuelWins, 3, 15, 50),
            Goal("fleet", AchievementMetric.ShipsWithWins, 6, 9, 12),
            Goal("days", AchievementMetric.ActiveDays, 7, 30, 100),
        };
        [Tooltip("Each ship has these for itself: only wins, kills and draft picks. Damage would be unfair: a few big hulls soak up more of it than many small ones. Only add to the end.")]
        public Achievement[] shipAchievements =
        {
            ShipGoal("ship_wins", AchievementMetric.Wins, 5, 25, 75),
            ShipGoal("ship_kills", AchievementMetric.Kills, 100, 600, 2000),
            ShipGoal("ship_drafted", AchievementMetric.Drafted, 25, 150, 500),
        };

        static Achievement Goal(string key, AchievementMetric metric, params int[] targets) => new Achievement(key, metric, targets, new[] { 5, 10, 20 });
        static Achievement ShipGoal(string key, AchievementMetric metric, params int[] targets) => new Achievement(key, metric, targets, new[] { 2, 3, 5 });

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
            1837208, 15838, 23757, 71271, 39595, 63352, 2720072, 95028, 316760, 110866, 395950, 3604462,
            126704, 142542, 2019345, 2542205, 601844, 2051021, 2066859, 2082697, 150461, 2146049, 752305, 2138130,
            815657, 2153968, 2161887, 166299, 950280, 958199, 182137, 1021551, 190056, 1069065, 197975, 2185644,
            213813, 221732, 2233158, 245489, 285084, 308841, 2272753, 324679, 2296510, 2312348, 1433339, 332598,
            411788, 419707, 1552124, 435545, 443464, 467221, 1686747, 490978, 2680623, 2840930, 538492, 1821370
        };

        [Header("Season")]
        [Tooltip("Whole weeks, so that every season has the same number of weekends.")]
        public int seasonDays = 28;
        [Tooltip("Trophies up to here are never taken away. Keep it above the last ship's unlock.")]
        public int seasonTrophyFloor = 500;
        [Range(0, 100)] public int seasonTrophyKeepPercent = 50; // of the trophies above the floor
        public int seasonPointsPerMatch = 5;
        public int seasonPointsWinBonus = 5;
        [Tooltip("A quest is worth more than a match: the track is for coming back, not for long sessions.")]
        public int seasonPointsPerQuest = 15;
        public int seasonPointsPerLevel = 70;
        [Tooltip("Credits for levels 1, 2, 3... of the track. The last level also gives the season's cosmetic.")]
        public int[] seasonCredits = { 20, 20, 0, 30, 0, 30, 30, 0, 40, 0, 40, 40, 0, 50, 0, 50, 50, 0, 60, 0 };
        public int[] seasonCores = { 0, 0, 5, 0, 5, 0, 0, 5, 0, 10, 0, 0, 5, 0, 10, 0, 0, 10, 0, 0 };
        public int seasonExtraCredits = 10; // for each level beyond the track
        public int seasonRepeatCores = 40; // instead of a cosmetic the player already has
        [Tooltip("For the best league of the season, Bronze to Legend.")]
        public int[] seasonLeagueCredits = { 20, 40, 80, 120, 180, 250 };
        public int[] seasonLeagueCores = { 0, 5, 10, 15, 20, 30 };

        [Header("Weekend event")]
        [Tooltip("One per week, in turn.")]
        public WeekendRule[] weekendRules =
        {
            new WeekendRule("counters") { counterBonusPercent = 100 },
            new WeekendRule("blitz") { startingLives = 2 },
            new WeekendRule("swarm") { lightFleets = true, squadLimit = 5 }, // the usual limit would put 150 ships on the field
            new WeekendRule("workshop") { upgradeRollPercent = 70 },
        };
        [Tooltip("Numbers of wins in one weekend that are rewarded, ascending.")]
        public int[] weekendWins = { 1, 3, 6 };
        public int[] weekendCredits = { 20, 0, 40 };
        public int[] weekendCores = { 0, 5, 10 };

        [Header("Reminders")]
        [Tooltip("Days with a visit before the player is asked whether to remind them.")]
        public int reminderActiveDays = 3;
        [Tooltip("Days after the last visit. Nothing is sent after the last one.")]
        public int[] reminderDays = { 1, 3, 7, 14 };
        [Tooltip("Sent at the hour of the last visit, moved between these two.")]
        [Range(0, 23)] public int reminderFromHour = 10;
        [Range(0, 23)] public int reminderToHour = 20;
        public int reminderSeasonDays = 3; // the end of a season is worth telling about this close to it

        [Header("Rival difficulty curve (by current trophies, ascending)")]
        public RivalStep[] rivalCurve =
        {
            Step(0, 1, 0, 50, Deck(0, 1, 2, 3), Deck(0, 2, 3, 4), Deck(0, 1, 2, 4)),
            Step(20, 1, 6, 40, Deck(0, 1, 4, 5), Deck(2, 3, 4, 5), Deck(0, 1, 2, 3), Deck(1, 3, 4, 5)),
            Step(50, 2, 6, 40, Deck(0, 1, 4, 5), Deck(2, 3, 4, 5), Deck(0, 1, 2, 3), Deck(1, 3, 4, 5)),
            Step(80, 2, 6, 35, Deck(1, 2, 5, 6), Deck(3, 4, 5, 7), Deck(0, 3, 5, 7), Deck(2, 4, 6, 7)),
            Step(120, 3, 0, 35, Deck(1, 2, 5, 6), Deck(3, 4, 5, 7), Deck(0, 3, 5, 7), Deck(2, 4, 6, 7)),
            Step(160, 3, 8, 30, Deck(3, 5, 7, 8), Deck(4, 5, 6, 8), Deck(5, 7, 8, 9), Deck(2, 6, 7, 9)),
            Step(220, 5, 2, 30, Deck(5, 7, 8, 10), Deck(6, 8, 9, 10), Deck(5, 8, 9, 10), Deck(4, 7, 8, 10)),
            Step(320, 6, 16, 25, LateDecks),
            Step(450, 8, 18, 25, LateDecks),
            Step(600, 9, 26, 20, LateDecks),
            Step(800, 11, 24, 20, LateDecks),
            Step(1000, 13, 26, 15, LateDecks),
            Step(1400, 14, 28, 12, LateDecks),
            Step(2000, 15, 28, 5, LateDecks),
        };

        static RivalDeck[] LateDecks => new[] { Deck(6, 8, 10, 11), Deck(7, 8, 9, 11), Deck(7, 8, 10, 11), Deck(8, 9, 10, 11), Deck(1, 5, 6, 9), Deck(0, 4, 7, 11) };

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
