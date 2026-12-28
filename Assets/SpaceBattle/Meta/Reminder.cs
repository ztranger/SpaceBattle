using System;
using SpaceBattle.Data;

namespace SpaceBattle.Meta
{
    /// <summary>One planned notification. Only the fields its kind speaks of are set.</summary>
    public sealed class Reminder
    {
        public DateTime Time; // local
        public ReminderKind Kind;
        public Reward Reward;    // Gift, Quests
        public WeekendRule Rule; // Weekend
        public int Season;       // SeasonStarts
        public int DaysLeft;     // SeasonEnds
    }
}
