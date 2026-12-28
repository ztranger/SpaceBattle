using System;

namespace SpaceBattle.Meta
{
    /// <summary>What a daily quest asks for. Saved as a number: append only.</summary>
    public enum DailyQuestKind
    {
        PlayMatches,
        WinMatches,
        WinRounds,
        WinWithRole,    // win matches with a ship of a given role in the deck
        ComebackRounds, // win a round right after losing one
        TakeUpgrades,   // take Upgrade offers in the draft
        PlayDailyDuel
    }

    [Serializable]
    public sealed class DailyQuest
    {
        public DailyQuestKind kind;
        public int role; // ShipRole, for WinWithRole only
        public int target = 1;
        public int progress;

        public bool Done => progress >= target;
    }

    /// <summary>The part of the save that belongs to the current day. Rules live in DailyService.</summary>
    [Serializable]
    public sealed class DailyState
    {
        public int day;        // the day all of this is for, 0 = never played
        public int firstDay;   // the day of the first launch
        public int activeDays; // days with at least one launch
        public DailyQuest[] quests = { };
        public bool giftClaimed;
        public int giftCount;  // gifts claimed in total: skipped days do not reset it
        public int duelAttempts;
        public int duelBest;   // most lives kept in a won Duel of the Day today, 0 = not won
    }
}
