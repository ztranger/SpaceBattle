using System;
using System.Collections.Generic;
using System.Linq;
using SpaceBattle.Data;

namespace SpaceBattle.Meta
{
    /// <summary>
    /// Decides whom to remind of the game, when and of what. Only a player who keeps coming
    /// back is asked, and only once. The plan starts on the day after the last visit, has at
    /// most one reminder a day and ends after a few: whoever stays away is left alone. Each
    /// reminder tells what will really be in the game on its day.
    /// </summary>
    public sealed class ReminderService
    {
        readonly ProfileService profiles;
        readonly BalanceConfig balance;
        readonly Func<DateTime> now;

        internal ReminderService(ProfileService profiles, BalanceConfig balance, Func<DateTime> now)
        {
            this.profiles = profiles;
            this.balance = balance;
            this.now = now;
        }

        public bool On => profiles.Profile.reminders == ReminderChoice.On;

        /// <summary>True once the player has come back on enough days, until they answer.</summary>
        public bool ShouldAsk => profiles.Profile.reminders == ReminderChoice.NotAsked
            && profiles.Daily.State.activeDays >= balance.reminderActiveDays;

        public void Choose(bool on)
        {
            profiles.Profile.reminders = on ? ReminderChoice.On : ReminderChoice.Off;
            profiles.Save();
        }

        /// <summary>The reminders to send if the player does not come back, soonest first; empty if they are off.</summary>
        public IReadOnlyList<Reminder> Plan()
        {
            var plan = new List<Reminder>();
            if (!On || balance.reminderDays == null) return plan;

            var today = now();
            foreach (int days in balance.reminderDays.Where(d => d > 0).Distinct().OrderBy(d => d))
            {
                var date = today.Date.AddDays(days);
                // The same words again are noise: take what is not told yet, or else was told longest ago.
                var reminder = Options(SeasonService.DayOf(date)).OrderBy(o => plan.FindLastIndex(p => p.Kind == o.Kind)).First();
                reminder.Time = date + Hour(today.TimeOfDay);
                plan.Add(reminder);
            }
            return plan;
        }

        /// <summary>The time of the last visit, since the player is free then, but never at night.</summary>
        TimeSpan Hour(TimeSpan visit)
        {
            var from = TimeSpan.FromHours(balance.reminderFromHour);
            var to = TimeSpan.FromHours(balance.reminderToHour);
            return visit < from ? from : visit > to ? to : visit;
        }

        /// <summary>What can be told about a day, the rarest first.</summary>
        IEnumerable<Reminder> Options(int day)
        {
            var season = profiles.Season;
            int number = season.NumberAt(day);
            int left = season.DaysLeftAt(day);
            bool same = number == season.State.number;
            if (same && left <= balance.reminderSeasonDays && season.State.points > 0 && season.Level < season.MaxLevel)
                yield return new Reminder { Kind = ReminderKind.SeasonEnds, DaysLeft = left };
            var rule = profiles.Weekend.RuleOn(day);
            if (rule != null) yield return new Reminder { Kind = ReminderKind.Weekend, Rule = rule };
            if (number > season.State.number) yield return new Reminder { Kind = ReminderKind.SeasonStarts, Season = number };
            if (profiles.Daily.GiftDays > 0) yield return new Reminder { Kind = ReminderKind.Gift, Reward = profiles.Daily.NextGift };
            yield return new Reminder { Kind = ReminderKind.Quests, Reward = profiles.Daily.Chest };
            yield return new Reminder { Kind = ReminderKind.Fleet };
        }
    }
}
