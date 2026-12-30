using System;
using System.Collections.Generic;
using SpaceBattle.Data;

namespace SpaceBattle.Meta
{
    /// <summary>
    /// Lifetime statistics of the player and of each ship, and the achievements based on them.
    /// Tiers are paid by themselves at the end of a match. How many are paid is saved by the
    /// achievement's place in BalanceConfig.
    /// </summary>
    public sealed class AchievementService
    {
        readonly ProfileService profiles;
        readonly BalanceConfig balance;

        internal AchievementService(ProfileService profiles, BalanceConfig balance)
        {
            this.profiles = profiles;
            this.balance = balance;
        }

        CareerState Career => profiles.Profile.career;

        /// <summary>The player's own achievements.</summary>
        public IReadOnlyList<Achievement> All => balance.achievements ?? Array.Empty<Achievement>();

        /// <summary>Those every ship has for itself.</summary>
        public IReadOnlyList<Achievement> OfShip => balance.shipAchievements ?? Array.Empty<Achievement>();

        public ShipProgress Stats(int ship) => profiles.Profile.ships[ship];

        /// <summary>How far the player has come.</summary>
        public long Value(AchievementMetric metric)
        {
            var p = profiles.Profile;
            switch (metric)
            {
                case AchievementMetric.Wins: return Career.wins;
                case AchievementMetric.Kills: return Sum(s => s.kills);
                case AchievementMetric.Drafted: return Sum(s => s.drafted);
                case AchievementMetric.Trophies: return p.peakTrophies;
                case AchievementMetric.WinStreak: return Career.bestStreak;
                case AchievementMetric.FlawlessWins: return Career.flawlessWins;
                case AchievementMetric.DailyDuelWins: return Career.dailyDuelWins;
                case AchievementMetric.ShipsWithWins: return Sum(s => s.wins > 0 ? 1 : 0);
                case AchievementMetric.ActiveDays: return p.daily.activeDays;
                default: return 0;
            }
        }

        /// <summary>How far one ship has come.</summary>
        public long Value(AchievementMetric metric, int ship)
        {
            switch (metric)
            {
                case AchievementMetric.Wins: return Stats(ship).wins;
                case AchievementMetric.Kills: return Stats(ship).kills;
                case AchievementMetric.Drafted: return Stats(ship).drafted;
                default: return 0;
            }
        }

        long Sum(Func<ShipProgress, long> value)
        {
            long total = 0;
            foreach (var ship in profiles.Profile.ships) total += value(ship);
            return total;
        }

        /// <summary>Tiers of a player's achievement that are paid.</summary>
        public int Paid(int index) => Career.paid[index];

        /// <summary>Tiers of a ship's achievement that are paid.</summary>
        public int Paid(int index, int ship) => Stats(ship).paid[index];

        /// <summary>Paid tiers of the player and of all ships.</summary>
        public int TiersPaid
        {
            get
            {
                int total = Total(Career.paid);
                foreach (var ship in profiles.Profile.ships) total += Total(ship.paid);
                return total;
            }
        }

        public int TiersTotal
        {
            get
            {
                int own = 0, ofShip = 0;
                foreach (var a in All) own += a.Tiers;
                foreach (var a in OfShip) ofShip += a.Tiers;
                return own + ofShip * profiles.Profile.ships.Length;
            }
        }

        static int Total(int[] values)
        {
            int total = 0;
            foreach (int value in values) total += value;
            return total;
        }

        /// <summary>Records a finished match and pays for every tier reached and not paid yet.</summary>
        public void OnMatchFinished(MatchStats match, MatchRewards rewards)
        {
            // Lent fleets and unusual rules would skew the statistics; the Duel of the Day has an achievement of its own.
            if (match.Mode == MatchMode.Ranked) Record(match);

            var unlocked = new List<AchievementUnlock>();
            for (int i = 0; i < All.Count; i++)
                Career.paid[i] = Reach(All[i], Career.paid[i], Value(All[i].metric), -1, unlocked);
            for (int ship = 0; ship < profiles.Profile.ships.Length; ship++)
                for (int i = 0; i < OfShip.Count; i++)
                    Stats(ship).paid[i] = Reach(OfShip[i], Paid(i, ship), Value(OfShip[i].metric, ship), ship, unlocked);

            foreach (var unlock in unlocked) rewards.AchievementCores += unlock.Cores;
            profiles.Profile.cores += rewards.AchievementCores;
            rewards.Achievements = unlocked;
            profiles.Save();
        }

        /// <summary>A surrender is a lost duel in the record, but what the ships did in it does not count.</summary>
        internal void OnSurrender(MatchStats match)
        {
            Career.streak = 0;
            foreach (int id in match.Deck) Stats(id).duels++;
        }

        static int Reach(Achievement achievement, int paid, long value, int ship, List<AchievementUnlock> unlocked)
        {
            while (paid < achievement.Tiers && value >= achievement.targets[paid])
                unlocked.Add(new AchievementUnlock(achievement, ++paid, ship));
            return paid;
        }

        void Record(MatchStats match)
        {
            bool win = match.Outcome > 0;
            if (win)
            {
                Career.wins++;
                if (match.LivesLost == 0) Career.flawlessWins++;
            }
            Career.streak = win ? Career.streak + 1 : 0;
            Career.bestStreak = Math.Max(Career.bestStreak, Career.streak);

            foreach (int id in match.Deck)
            {
                var ship = Stats(id);
                ship.duels++;
                if (win) ship.wins++;
                if (match.Drafted != null) ship.drafted += match.Drafted[id];
                if (match.Fleet == null) continue;
                ship.damage += match.Fleet.Damage[id];
                ship.bestDamage = Math.Max(ship.bestDamage, match.Fleet.Damage[id]);
                ship.kills += match.Fleet.Kills[id];
                ship.losses += match.Fleet.Losses[id];
            }
        }

        /// <summary>Makes a loaded profile safe to use. Needs one record per ship: call it after MasteryService's.</summary>
        internal void Normalize()
        {
            var p = profiles.Profile;
            var c = p.career = p.career ?? new CareerState();
            c.wins = Math.Max(0, c.wins);
            c.streak = Math.Max(0, c.streak);
            c.bestStreak = Math.Max(c.streak, c.bestStreak);
            c.flawlessWins = Math.Max(0, c.flawlessWins);
            c.dailyDuelWins = Math.Max(0, c.dailyDuelWins);
            c.paid = Fit(c.paid, All);
            foreach (var ship in p.ships)
            {
                ship.duels = Math.Max(0, ship.duels);
                ship.wins = Math.Max(0, Math.Min(ship.wins, ship.duels));
                ship.drafted = Math.Max(0, ship.drafted);
                ship.damage = Math.Max(0, ship.damage);
                ship.bestDamage = Math.Max(0, ship.bestDamage);
                ship.kills = Math.Max(0, ship.kills);
                ship.losses = Math.Max(0, ship.losses);
                ship.paid = Fit(ship.paid, OfShip);
            }
        }

        static int[] Fit(int[] saved, IReadOnlyList<Achievement> achievements)
        {
            var paid = new int[achievements.Count];
            for (int i = 0; i < paid.Length; i++)
                if (saved != null && i < saved.Length) paid[i] = Math.Max(0, Math.Min(saved[i], achievements[i].Tiers));
            return paid;
        }
    }
}
