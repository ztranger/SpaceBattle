using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Localized strings for notifications.</summary>
    internal static class ReminderText
    {
        public static string Title(Reminder reminder)
        {
            switch (reminder.Kind)
            {
                case ReminderKind.SeasonEnds: return Loc.Tr("reminder.season_ends");
                case ReminderKind.SeasonStarts: return Loc.Tr("reminder.season_starts", reminder.Season);
                case ReminderKind.Weekend: return Loc.Tr("reminder.weekend", WeekendText.Name(reminder.Rule));
                case ReminderKind.Gift: return Loc.Tr("reminder.gift");
                case ReminderKind.Quests: return Loc.Tr("reminder.quests");
                default: return Loc.Tr("reminder.fleet");
            }
        }

        public static string Body(Reminder reminder, SeasonService season)
        {
            switch (reminder.Kind)
            {
                case ReminderKind.SeasonEnds: return Loc.Tr("reminder.season_ends.body", reminder.DaysLeft, season.Level, season.MaxLevel);
                case ReminderKind.SeasonStarts: return Loc.Tr("reminder.season_starts.body");
                case ReminderKind.Weekend: return Loc.Tr("reminder.weekend.body");
                case ReminderKind.Gift: return Loc.Tr("reminder.gift.body", DailyText.Reward(reminder.Reward));
                case ReminderKind.Quests: return Loc.Tr("reminder.quests.body", DailyText.Reward(reminder.Reward));
                default: return Loc.Tr("reminder.fleet.body");
            }
        }
    }
}
