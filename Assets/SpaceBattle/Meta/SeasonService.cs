using System;
using SpaceBattle.Data;

namespace SpaceBattle.Meta
{
    /// <summary>
    /// Seasons of four weeks, numbered by the calendar. Every match moves the player along the
    /// season's track; its levels are paid by themselves. At the end the best league of the
    /// season is rewarded and a part of the trophies above a floor is taken away. Ships stay
    /// unlocked: they go by the peak of all time.
    /// The season changes only in <see cref="Refresh"/>, like the day it follows.
    /// </summary>
    public sealed class SeasonService
    {
        /// <summary>A Monday, so that every season has whole weekends.</summary>
        static readonly int FirstDay = DayOf(new DateTime(2026, 12, 28));

        readonly ProfileService profiles;
        readonly BalanceConfig balance;

        internal SeasonService(ProfileService profiles, BalanceConfig balance)
        {
            this.profiles = profiles;
            this.balance = balance;
        }

        internal static int DayOf(DateTime date) => (int)(date.Date.Ticks / TimeSpan.TicksPerDay);

        public SeasonState State => profiles.Profile.season;

        int Days => Math.Max(1, balance.seasonDays);

        internal int NumberAt(int day) => day < FirstDay ? 1 : (day - FirstDay) / Days + 1;

        /// <summary>Days until the next season, today included.</summary>
        public int DaysLeft => DaysLeftAt(profiles.Daily.State.day);

        /// <summary>The same for any day of the current season.</summary>
        internal int DaysLeftAt(int day) => FirstDay + State.number * Days - day;

        /// <summary>Starts the season of the current day if it is a new one; true if it is.</summary>
        internal bool Refresh()
        {
            var s = State;
            int number = NumberAt(profiles.Daily.State.day);
            if (number == s.number) return false;
            // An earlier season means the clock was wrong before: start over and pay nothing.
            if (s.number > 0 && number > s.number && s.points > 0) End();
            s.number = number;
            s.points = 0;
            s.paid = 0;
            s.peak = profiles.Profile.trophies;
            profiles.Save();
            return true;
        }

        void End()
        {
            var p = profiles.Profile;
            var reward = LeagueReward(State.peak);
            int before = p.trophies;
            p.trophies = AfterReset(before);
            p.credits += reward.Credits;
            p.cores += reward.Cores;
            State.report = new SeasonReport
            {
                number = State.number,
                peak = State.peak,
                trophiesBefore = before,
                trophiesAfter = p.trophies,
                credits = reward.Credits,
                cores = reward.Cores
            };
        }

        /// <summary>What is left of the trophies when a season ends.</summary>
        public int AfterReset(int trophies)
        {
            int above = trophies - balance.seasonTrophyFloor;
            return above <= 0 ? trophies : balance.seasonTrophyFloor + above * balance.seasonTrophyKeepPercent / 100;
        }

        /// <summary>Given at the end of a season for the best league in it.</summary>
        public Reward LeagueReward(int peak)
        {
            int league = League.Tier(peak, balance);
            return new Reward(At(balance.seasonLeagueCredits, league), At(balance.seasonLeagueCores, league));
        }

        public void MarkReportRead()
        {
            State.report = new SeasonReport();
            profiles.Save();
        }

        // ---- Track ----

        public int MaxLevel => balance.seasonCredits == null ? 0 : balance.seasonCredits.Length;

        int PerLevel => Math.Max(1, balance.seasonPointsPerLevel);

        /// <summary>Goes on after the last level of the track: further ones give a small fixed reward.</summary>
        public int Level => State.points / PerLevel;

        public int PointsIntoLevel => State.points % PerLevel;
        public int PointsPerLevel => PerLevel;

        /// <summary>
        /// Currency for a level. The last one gives the look of the season instead, or cores
        /// if the player has it from an earlier season.
        /// </summary>
        public Reward RewardAt(int level)
        {
            if (level > MaxLevel) return new Reward(balance.seasonExtraCredits);
            var reward = new Reward(At(balance.seasonCredits, level - 1), At(balance.seasonCores, level - 1));
            bool again = level == MaxLevel && level > State.paid && Look != null && Has(LookId);
            return again ? new Reward(reward.Credits, reward.Cores + balance.seasonRepeatCores) : reward;
        }

        /// <summary>The look a level gives to every ship; null if none.</summary>
        public Cosmetic LookAt(int level) => level == MaxLevel && (level <= State.paid || !Has(LookId)) ? Look : null;

        static int At(int[] values, int index) => values != null && index >= 0 && index < values.Length ? values[index] : 0;

        // ---- Looks ----

        /// <summary>The cosmetic only this season gives; it also names the season. Null if the config has none.</summary>
        public Cosmetic Look => profiles.Mastery.Get(LookId);

        int LookId
        {
            get
            {
                int count = 0;
                foreach (var item in balance.cosmetics) count = Math.Max(count, item.season);
                if (count == 0) return 0;
                int turn = (Math.Max(1, State.number) - 1) % count + 1;
                return Array.FindIndex(balance.cosmetics, c => c.season == turn) + 1;
            }
        }

        /// <summary>Whether the player has won this cosmetic in some season.</summary>
        public bool Has(int cosmetic) => cosmetic > 0 && (State.looks & 1 << (cosmetic - 1)) != 0;

        /// <summary>Gives points for a finished match and its quests, and pays for the levels reached. The caller saves.</summary>
        public void OnMatchFinished(MatchStats match, MatchRewards rewards)
        {
            rewards.SeasonPoints = balance.seasonPointsPerMatch + (match.Outcome > 0 ? balance.seasonPointsWinBonus : 0)
                + rewards.CompletedQuests.Count * balance.seasonPointsPerQuest;
            State.points += rewards.SeasonPoints;

            int credits = 0, cores = 0;
            while (State.paid < Level)
            {
                int level = State.paid + 1;
                var reward = RewardAt(level);
                var look = LookAt(level);
                credits += reward.Credits;
                cores += reward.Cores;
                if (look != null)
                {
                    State.looks |= 1 << (LookId - 1);
                    rewards.SeasonLook = look;
                }
                State.paid = level;
                rewards.SeasonLevel = level;
            }
            rewards.SeasonReward = new Reward(credits, cores);
            profiles.Profile.credits += credits;
            profiles.Profile.cores += cores;
        }

        /// <summary>Makes a loaded profile safe to use. Must come before MasteryService's: that one checks who may wear what.</summary>
        internal void Normalize()
        {
            var p = profiles.Profile;
            var s = p.season = p.season ?? new SeasonState();
            s.report = s.report ?? new SeasonReport();
            s.number = Math.Max(0, s.number);
            s.points = Math.Max(0, s.points);
            s.paid = Math.Max(0, s.paid);
            s.peak = Math.Max(s.peak, p.trophies);
            s.weekendWins = Math.Max(0, s.weekendWins);
        }
    }
}
