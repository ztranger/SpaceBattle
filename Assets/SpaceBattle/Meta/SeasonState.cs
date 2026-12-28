using System;

namespace SpaceBattle.Meta
{
    /// <summary>The part of the save that belongs to the current season. Rules live in SeasonService and WeekendService.</summary>
    [Serializable]
    public sealed class SeasonState
    {
        public int number;  // 0 = never played
        public int points;  // progress along the season's track
        public int paid;    // levels of the track that are paid
        public int peak;    // most trophies in this season
        public int looks;   // season cosmetics won in all seasons, a bit for each id
        public SeasonReport report = new SeasonReport();

        public int week;        // the week weekendWins is for
        public int weekendWins;
    }

    /// <summary>How the last season ended, kept until the player has read it.</summary>
    [Serializable]
    public sealed class SeasonReport
    {
        public int number; // 0 = nothing to tell
        public int peak;
        public int trophiesBefore;
        public int trophiesAfter;
        public int credits;
        public int cores;
    }
}
