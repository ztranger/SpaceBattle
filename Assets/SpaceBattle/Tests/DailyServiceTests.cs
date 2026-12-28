using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using SpaceBattle.Core.AI;
using SpaceBattle.Core.Match;
using SpaceBattle.Core.Rng;
using SpaceBattle.Core.Ships;
using SpaceBattle.Game;
using SpaceBattle.Meta;

namespace SpaceBattle.Tests
{
    public class DailyServiceTests
    {
        GameContent content;
        InMemorySaveStore store;
        ProfileService profiles;
        DateTime now;
        string languageBefore;

        [SetUp]
        public void SetUp()
        {
            languageBefore = Loc.Language;
            content = GameContent.Load();
            store = new InMemorySaveStore();
            now = new DateTime(2026, 12, 28, 23, 0, 0);
            profiles = Open();
            profiles.Daily.Refresh();
        }

        [TearDown]
        public void TearDown() => Loc.SetLanguage(languageBefore);

        ProfileService Open() => new ProfileService(store, content.Db, content.Balance, () => now);

        DailyService Daily => profiles.Daily;

        static DailyQuest Quest(DailyQuestKind kind, int target, ShipRole role = 0)
            => new DailyQuest { kind = kind, target = target, role = (int)role };

        MatchRewards Finish(MatchStats stats)
        {
            var rewards = new MatchRewards();
            Daily.OnMatchFinished(stats, rewards);
            return rewards;
        }

        // ---- Days ----

        [Test]
        public void ADayStartsOnceAndSurvivesARestart()
        {
            Assert.IsFalse(Daily.Refresh());
            Daily.State.quests[0].progress = 1;
            Daily.TryClaimGift();

            profiles = Open();
            now = now.AddMinutes(59);
            Assert.IsFalse(Daily.Refresh());
            Assert.AreEqual(1, Daily.State.quests[0].progress);
            Assert.IsFalse(Daily.GiftReady);

            now = now.AddMinutes(1); // midnight
            Assert.IsTrue(Daily.Refresh());
            Assert.AreEqual(0, Daily.State.quests[0].progress);
            Assert.IsTrue(Daily.GiftReady);
            Assert.AreEqual(2, Daily.State.activeDays);
            Assert.AreEqual(1, Daily.State.day - Daily.State.firstDay);
        }

        [Test]
        public void FlyingWestDoesNotStartADayButAFixedClockDoes()
        {
            now = now.AddDays(-1);
            Assert.IsFalse(Daily.Refresh());
            now = now.AddDays(-300);
            Assert.IsTrue(Daily.Refresh());
        }

        [Test]
        public void OldSaveStartsWithEmptyDailyState()
        {
            store = new InMemorySaveStore();
            store.SetString(ProfileService.SaveKey, "{\"version\":1,\"credits\":77,\"trophies\":5}");
            profiles = Open();
            Assert.AreEqual(77, profiles.Profile.credits);
            Assert.IsTrue(Daily.Refresh());
            Assert.AreEqual(3, Daily.State.quests.Length);
        }

        // ---- Quests ----

        [Test]
        public void QuestsAreTheSameForTheSameDayAndVaryBetweenDays()
        {
            var roles = new[] { ShipRole.Swarm, ShipRole.Escort };
            string Key(int day) => string.Join(",", DailyQuests.Roll(day, roles).Select(q => $"{q.kind}{q.role}"));
            Assert.AreEqual(Key(5), Key(5));
            Assert.Greater(Enumerable.Range(739000, 30).Select(Key).Distinct().Count(), 8);
        }

        [Test]
        public void RoleQuestAsksForAnOwnedShipOutsideTheDeck()
        {
            for (int i = 0; i < 20; i++)
            {
                // A new player has roles 0-4 and uses 0-3.
                Assert.AreEqual((int)ShipRole.Escort, Daily.State.quests.Single(q => q.kind == DailyQuestKind.WinWithRole).role);
                now = now.AddDays(1);
                Daily.Refresh();
            }
        }

        [Test]
        public void MatchesCountTowardTheQuestsTheyFit()
        {
            ShipRole RoleOf(int id) => content.Db.GetById(id).Role;
            int Progress(DailyQuestKind kind, MatchStats stats, ShipRole role = 0) => DailyQuests.Progress(Quest(kind, 9, role), stats, RoleOf);

            var win = new MatchStats { Outcome = 1, RoundsWon = 4, ComebackRounds = 1, UpgradesTaken = 2, Deck = new[] { 0, 4 } };
            Assert.AreEqual(1, Progress(DailyQuestKind.PlayMatches, win));
            Assert.AreEqual(1, Progress(DailyQuestKind.WinMatches, win));
            Assert.AreEqual(4, Progress(DailyQuestKind.WinRounds, win));
            Assert.AreEqual(1, Progress(DailyQuestKind.ComebackRounds, win));
            Assert.AreEqual(2, Progress(DailyQuestKind.TakeUpgrades, win));
            Assert.AreEqual(1, Progress(DailyQuestKind.WinWithRole, win, ShipRole.Escort));
            Assert.AreEqual(0, Progress(DailyQuestKind.WinWithRole, win, ShipRole.Lance));
            Assert.AreEqual(0, Progress(DailyQuestKind.PlayDailyDuel, win));

            var loss = new MatchStats { Outcome = -1, Deck = new[] { 4 }, Mode = MatchMode.DailyDuel };
            Assert.AreEqual(1, Progress(DailyQuestKind.PlayMatches, loss));
            Assert.AreEqual(0, Progress(DailyQuestKind.WinMatches, loss));
            Assert.AreEqual(0, Progress(DailyQuestKind.WinWithRole, loss, ShipRole.Escort));
            Assert.AreEqual(1, Progress(DailyQuestKind.PlayDailyDuel, loss));
        }

        [Test]
        public void EachQuestAndTheChestPayOnce()
        {
            var b = content.Balance;
            Daily.State.quests = new[] { Quest(DailyQuestKind.PlayMatches, 2), Quest(DailyQuestKind.WinMatches, 1) };

            var rewards = Finish(new MatchStats { Outcome = 1 });
            Assert.AreEqual(1, rewards.CompletedQuests.Count);
            Assert.IsFalse(rewards.ChestOpened);
            Assert.AreEqual(b.questCredits, profiles.Profile.credits);

            rewards = Finish(new MatchStats { Outcome = 1 });
            Assert.AreEqual(1, rewards.CompletedQuests.Count);
            Assert.IsTrue(rewards.ChestOpened);

            rewards = Finish(new MatchStats { Outcome = 1 });
            Assert.AreEqual(0, rewards.CompletedQuests.Count);
            Assert.IsFalse(rewards.ChestOpened);
            Assert.AreEqual(2 * b.questCredits + b.questChestCredits, profiles.Profile.credits);
            Assert.AreEqual(b.questChestCores, profiles.Profile.cores);
        }

        // ---- Gift ----

        [Test]
        public void GiftIsOncePerDayAndSkippedDaysDoNotResetTheCalendar()
        {
            var b = content.Balance;
            int days = b.giftCredits.Length;
            for (int i = 0; i < days; i++)
            {
                Assert.AreEqual(i, Daily.GiftDay);
                Assert.IsTrue(Daily.TryClaimGift());
                Assert.AreEqual(i, Daily.GiftDay, "Today's gift stays marked after it is claimed");
                Assert.IsFalse(Daily.TryClaimGift());
                now = now.AddDays(i % 3 + 1);
                Daily.Refresh();
            }
            Assert.AreEqual(0, Daily.GiftDay, "The calendar starts again");
            Assert.AreEqual(b.giftCredits.Sum(), profiles.Profile.credits);
            Assert.AreEqual(b.lastGiftCores, profiles.Profile.cores);
        }

        // ---- Duel of the Day ----

        [Test]
        public void DuelPaysOnlyForABetterResult()
        {
            int perLife = content.Balance.dailyDuelLifeCredits;
            Assert.AreEqual(0, Daily.FinishDuel(0));
            Assert.AreEqual(2 * perLife, Daily.FinishDuel(2));
            Assert.AreEqual(0, Daily.FinishDuel(1));
            Assert.AreEqual(2 * perLife, Daily.FinishDuel(4));
            Assert.AreEqual(4 * perLife, profiles.Profile.credits);
        }

        [Test]
        public void DuelAttemptsRunOutUntilTomorrow()
        {
            for (int i = 0; i < content.Balance.dailyDuelAttempts; i++) Assert.IsNotNull(MatchSession.Daily(content, profiles));
            Assert.IsNull(MatchSession.Daily(content, profiles));
            now = now.AddDays(1);
            Daily.Refresh();
            Assert.IsNotNull(MatchSession.Daily(content, profiles));
        }

        [Test]
        public void DuelIsTheSameForEveryoneWhateverTheirProgress()
        {
            var other = new ProfileService(new InMemorySaveStore(), content.Db, content.Balance, () => now);
            other.Profile.trophies = other.Profile.peakTrophies = 900;
            other.Profile.commanderXp = 900;
            other.Daily.Refresh();

            ulong Start(ProfileService p) => MatchSession.Daily(content, p).Match.ComputeStateHash();
            Assert.AreEqual(Start(profiles), Start(other));
        }

        /// <summary>Neither side may win a daily duel by its fleet alone, however the player drafts.</summary>
        [Test]
        public void EveryDuelCanBeWonAndLost()
        {
            const int Runs = 20;
            var seeds = content.Balance.dailyDuelSeeds;
            CollectionAssert.AllItemsAreUnique(seeds);
            var duels = seeds.Select(seed => DailyDuel.FromSeed(seed, content.Db, content.Balance.dailyDuelShipLevel)).ToArray();
            foreach (var duel in duels)
                Assert.AreEqual(8, duel.Player.ShipIds.Concat(duel.Rival.ShipIds).Distinct().Count(), "All ships in a duel are different");

            var config = content.Balance.ToMatchConfig(rivalMistakePercent: content.Balance.dailyDuelMistakePercent);
            var wins = new int[seeds.Length];
            Parallel.For(0, seeds.Length * Runs, i =>
            {
                if (Play(duels[i / Runs], config, i % Runs * 31 + 5) > 0) Interlocked.Increment(ref wins[i / Runs]);
            });

            var bad = seeds.Where((_, i) => wins[i] < 6 || wins[i] > 19).ToList();
            CollectionAssert.IsEmpty(bad, "Replace these dailyDuelSeeds in BalanceConfig with any other numbers");
        }

        /// <summary>Plays the duel as a decent player: the bot's choices with a few random ones.</summary>
        int Play(DailyDuel duel, MatchConfig config, int pickSeed)
        {
            var match = new MatchController(duel.Seed, duel.Player, duel.Rival, content.Catalog, config);
            var rng = new DeterministicRandom(pickSeed);
            while (match.Phase != MatchPhase.Finished)
            {
                while (match.Phase == MatchPhase.Draft)
                    match.Pick(DraftAi.ChooseOffer(match.Offers, match.Player, match.Rival, content.Catalog, config, rng, 15));
                match.ResolveBattle();
                match.NextRound();
            }
            return match.Outcome;
        }
    }
}
