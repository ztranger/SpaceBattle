using System;
using System.Collections.Generic;
using SpaceBattle.Data;

namespace SpaceBattle.Meta
{
    /// <summary>Everything the player got for one finished match, for the result screen.</summary>
    public sealed class MatchRewards
    {
        /// <summary>For the match itself; daily quests are paid on top.</summary>
        public int Credits;
        public int Trophies;

        public IReadOnlyList<int> NewShips = Array.Empty<int>();
        public bool NewLeague;        // reached for the first time
        public int NewCommanderLevel; // 0 = no new level
        public Reward CommanderReward; // for the levels of the Commander Path, on top of Credits
        public IReadOnlyList<Cosmetic> CommanderCosmetics = Array.Empty<Cosmetic>();

        public IReadOnlyList<int> MasteredShips = Array.Empty<int>(); // ships with a new mastery level
        public int MasteryCores; // for all of those levels

        public IReadOnlyList<DailyQuest> CompletedQuests = Array.Empty<DailyQuest>();
        public bool ChestOpened; // all quests of the day are done

        public IReadOnlyList<AchievementUnlock> Achievements = Array.Empty<AchievementUnlock>();
        public int AchievementCores; // for all of them
    }
}
