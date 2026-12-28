using System;
using System.Collections.Generic;
using System.Linq;
using SpaceBattle.Core.Match;
using SpaceBattle.Core.Model;
using SpaceBattle.Core.Rng;
using SpaceBattle.Data;

namespace SpaceBattle.Meta
{
    /// <summary>
    /// The event of Saturday and Sunday: duels under unusual rules, a new set each week. They
    /// do not touch trophies, and the first few wins of a weekend are rewarded.
    /// </summary>
    public sealed class WeekendService
    {
        const int DaysInWeek = 7, Saturday = 5; // day numbers are counted from a Monday
        const int DeckSize = 4;

        readonly ProfileService profiles;
        readonly ShipDatabase db;
        readonly BalanceConfig balance;

        internal WeekendService(ProfileService profiles, ShipDatabase db, BalanceConfig balance)
        {
            this.profiles = profiles;
            this.db = db;
            this.balance = balance;
        }

        SeasonState State => profiles.Profile.season;
        int Day => profiles.Daily.State.day;

        /// <summary>This week's rule; null if the config has none.</summary>
        public WeekendRule Rule => RuleOfWeek(Day);

        public bool Active => RuleOn(Day) != null;

        /// <summary>The rule of the event on a given day; null if it is not on then.</summary>
        internal WeekendRule RuleOn(int day) => day % DaysInWeek >= Saturday ? RuleOfWeek(day) : null;

        WeekendRule RuleOfWeek(int day)
        {
            var rules = balance.weekendRules;
            return rules == null || rules.Length == 0 ? null : rules[day / DaysInWeek % rules.Length];
        }

        public int Wins => State.weekendWins;

        /// <summary>Starts a new count of wins in a new week.</summary>
        internal void Refresh()
        {
            int week = Day / DaysInWeek;
            if (week == State.week) return;
            State.week = week;
            State.weekendWins = 0;
            profiles.Save();
        }

        // ---- Rewards ----

        /// <summary>Numbers of wins that are rewarded, ascending.</summary>
        public IReadOnlyList<int> Goals => balance.weekendWins ?? Array.Empty<int>();

        public Reward RewardAt(int goal) => new Reward(At(balance.weekendCredits, goal), At(balance.weekendCores, goal));

        static int At(int[] values, int index) => values != null && index < values.Length ? values[index] : 0;

        /// <summary>The nearest number of wins with a reward; 0 when all are taken.</summary>
        public int NextGoal => Goals.FirstOrDefault(wins => wins > Wins);

        /// <summary>Counts a win in the event and pays for it. The caller saves.</summary>
        public void OnMatchFinished(MatchStats match, MatchRewards rewards)
        {
            if (match.Mode != MatchMode.Weekend || match.Outcome <= 0) return;
            State.weekendWins++;
            for (int i = 0; i < Goals.Count; i++)
            {
                if (Goals[i] != Wins) continue;
                rewards.WeekendGoal = Wins;
                rewards.WeekendReward = RewardAt(i);
                profiles.Profile.credits += rewards.WeekendReward.Credits;
                profiles.Profile.cores += rewards.WeekendReward.Cores;
            }
        }

        // ---- Rules ----

        /// <summary>Two equal fleets for a weekend of light ships: four different ones each, all of one level.</summary>
        public (Loadout player, Loadout rival) LightFleets(int seed)
        {
            var rng = new DeterministicRandom(seed);
            var light = db.Ships.Where(s => s != null && s.SquadSize > 1).Select(s => s.Id).ToList();
            var levels = Enumerable.Repeat(balance.dailyDuelShipLevel, db.Ships.Where(s => s != null).Max(s => s.Id) + 1).ToArray();
            return (new Loadout(Deck(light, rng), levels), new Loadout(Deck(light, rng), levels));
        }

        static int[] Deck(List<int> ships, DeterministicRandom rng)
        {
            var left = new List<int>(ships);
            var deck = new int[Math.Min(DeckSize, left.Count)];
            for (int i = 0; i < deck.Length; i++)
            {
                int pick = rng.NextInt(left.Count);
                deck[i] = left[pick];
                left.RemoveAt(pick);
            }
            return deck;
        }
    }
}
