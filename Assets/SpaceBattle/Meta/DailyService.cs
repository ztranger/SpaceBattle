using System;
using System.Collections.Generic;
using System.Linq;
using SpaceBattle.Core.Ships;
using SpaceBattle.Data;

namespace SpaceBattle.Meta
{
    /// <summary>
    /// Everything that starts anew each day: quests, the login gift and the Duel of the Day.
    /// The day changes only in <see cref="Refresh"/>, so a match started before midnight
    /// still counts for the day it was started on.
    /// </summary>
    public sealed class DailyService
    {
        readonly ProfileService profiles;
        readonly ShipDatabase db;
        readonly BalanceConfig balance;
        readonly Func<DateTime> now;

        internal DailyService(ProfileService profiles, ShipDatabase db, BalanceConfig balance, Func<DateTime> now)
        {
            this.profiles = profiles;
            this.db = db;
            this.balance = balance;
            this.now = now;
        }

        public DailyState State => profiles.Profile.daily;

        /// <summary>Starts a new day if the date has changed; true if it has.</summary>
        public bool Refresh()
        {
            int today = SeasonService.DayOf(now());
            var s = State;
            // One day back is a flight west, not a new day. Further back means the clock was
            // wrong before: start over rather than leave the player without quests for long.
            if (today == s.day || today == s.day - 1) return false;

            s.day = today;
            if (s.firstDay == 0 || s.firstDay > today) s.firstDay = today;
            s.activeDays++;
            s.quests = DailyQuests.Roll(today, QuestRoles());
            s.giftClaimed = false;
            s.duelAttempts = 0;
            s.duelBest = 0;
            profiles.Save();
            return true;
        }

        /// <summary>Roles the player owns but does not use now; all owned ones if the deck covers them.</summary>
        List<ShipRole> QuestRoles()
        {
            var owned = db.Ships.Where(s => s != null && profiles.IsUnlocked(s.Id)).Select(s => s.Role).Distinct().ToList();
            var unused = owned.Except(profiles.Profile.deck.Select(RoleOf)).ToList();
            return unused.Count > 0 ? unused : owned;
        }

        ShipRole RoleOf(int id) => db.GetById(id).Role;

        // ---- Quests ----

        public int QuestsDone => State.quests.Count(q => q.Done);

        /// <summary>Counts a finished match toward the quests and pays for the ones it completed.</summary>
        public void OnMatchFinished(MatchStats match, MatchRewards rewards)
        {
            var completed = new List<DailyQuest>();
            foreach (var quest in State.quests)
            {
                if (quest.Done) continue;
                quest.progress = Math.Min(quest.target, quest.progress + DailyQuests.Progress(quest, match, RoleOf));
                if (!quest.Done) continue;
                completed.Add(quest);
                Pay(new Reward(balance.questCredits));
            }
            rewards.CompletedQuests = completed;
            rewards.ChestOpened = completed.Count > 0 && QuestsDone == State.quests.Length;
            if (rewards.ChestOpened) Pay(Chest);
            profiles.Save();
        }

        /// <summary>Given on top when all quests of the day are done.</summary>
        public Reward Chest => new Reward(balance.questChestCredits, balance.questChestCores);

        // ---- Login gift ----

        public int GiftDays => balance.giftCredits == null ? 0 : balance.giftCredits.Length;
        public bool GiftReady => GiftDays > 0 && !State.giftClaimed;

        /// <summary>Position in the gift calendar: today's gift, whether it is claimed or not.</summary>
        public int GiftDay => GiftDays == 0 ? 0 : Math.Max(0, State.giftClaimed ? State.giftCount - 1 : State.giftCount) % GiftDays;

        /// <summary>The last gift of the calendar also has Cores in it.</summary>
        public Reward Gift(int day) => new Reward(balance.giftCredits[day], day == GiftDays - 1 ? balance.lastGiftCores : 0);

        /// <summary>The gift of the next day with a visit, whether today's is claimed or not.</summary>
        internal Reward NextGift => Gift(State.giftCount % GiftDays);

        public bool TryClaimGift()
        {
            if (!GiftReady) return false;
            Pay(Gift(GiftDay));
            State.giftClaimed = true;
            State.giftCount++;
            profiles.Save();
            return true;
        }

        // ---- Duel of the Day ----

        public DailyDuel Duel => DailyDuel.ForDay(State.day, db, balance);
        public int DuelAttemptsLeft => Math.Max(0, balance.dailyDuelAttempts - State.duelAttempts);

        /// <summary>Uses up an attempt at once, so that quitting a bad duel does not give it back.</summary>
        public bool TryStartDuel()
        {
            if (DuelAttemptsLeft == 0) return false;
            State.duelAttempts++;
            profiles.Save();
            return true;
        }

        /// <summary>Pays for every life kept beyond today's best and returns the credits.</summary>
        /// <param name="livesKept">0 if the duel was not won.</param>
        public int FinishDuel(int livesKept)
        {
            int better = livesKept - State.duelBest;
            if (better <= 0) return 0;
            if (State.duelBest == 0) profiles.Profile.career.dailyDuelWins++; // counts once a day
            State.duelBest = livesKept;
            var reward = new Reward(better * balance.dailyDuelLifeCredits);
            Pay(reward);
            profiles.Save();
            return reward.Credits;
        }

        void Pay(Reward reward)
        {
            profiles.Profile.credits += reward.Credits;
            profiles.Profile.cores += reward.Cores;
        }
    }
}
