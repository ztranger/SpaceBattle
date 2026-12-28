using System;
using System.Linq;
using NUnit.Framework;
using SpaceBattle.Core.Combat;
using SpaceBattle.Core.Match;
using SpaceBattle.Data;
using SpaceBattle.Game;
using SpaceBattle.Meta;

namespace SpaceBattle.Tests
{
    public class AchievementServiceTests
    {
        InMemorySaveStore store;
        GameContent content;
        BalanceConfig balance;
        ProfileService profiles;
        AchievementService service;
        DateTime now;
        string languageBefore;

        [SetUp]
        public void SetUp()
        {
            languageBefore = Loc.Language;
            store = new InMemorySaveStore();
            content = GameContent.Load();
            balance = content.Balance;
            now = new DateTime(2026, 5, 4, 12, 0, 0);
            Open();
        }

        [TearDown]
        public void TearDown() => Loc.SetLanguage(languageBefore);

        void Open()
        {
            profiles = new ProfileService(store, content.Db, balance, () => now);
            service = profiles.Achievements;
        }

        MatchRewards Finish(int outcome, int livesLost = 1, bool daily = false, Action<MatchStats> also = null)
        {
            var stats = new MatchStats
            {
                Outcome = outcome,
                LivesLost = livesLost,
                Mode = daily ? MatchMode.DailyDuel : MatchMode.Ranked,
                Deck = profiles.Profile.deck,
                Drafted = new int[content.Catalog.Capacity],
                Fleet = new BattleTally(content.Catalog.Capacity)
            };
            also?.Invoke(stats);
            var rewards = new MatchRewards();
            service.OnMatchFinished(stats, rewards);
            return rewards;
        }

        int Index(string key) => Array.FindIndex(balance.achievements, a => a.key == key);

        [Test]
        public void ShipsInTheDeckCollectTheirStatistics()
        {
            Finish(1, also: s => { s.Fleet.Damage[0] = 300; s.Fleet.Kills[0] = 4; s.Fleet.Losses[0] = 2; s.Drafted[0] = 5; });
            Finish(-1, also: s => { s.Fleet.Damage[0] = 200; s.Fleet.Kills[0] = 1; s.Fleet.Losses[0] = 3; s.Drafted[0] = 1; });
            Open();
            var ship = service.Stats(0);
            Assert.AreEqual(2, ship.duels);
            Assert.AreEqual(1, ship.wins);
            Assert.AreEqual(500, ship.damage);
            Assert.AreEqual(300, ship.bestDamage);
            Assert.AreEqual(5, ship.kills);
            Assert.AreEqual(5, ship.losses);
            Assert.AreEqual(6, ship.drafted);
            Assert.AreEqual(5, service.Value(AchievementMetric.Kills));
            Assert.AreEqual(4, service.Value(AchievementMetric.ShipsWithWins));
            Assert.AreEqual(0, service.Stats(5).duels, "Not in the deck");
        }

        [Test]
        public void StreaksAndFlawlessWinsAreCounted()
        {
            Finish(1, livesLost: 0);
            Finish(1);
            Finish(0);
            Finish(1);
            Assert.AreEqual(3, service.Value(AchievementMetric.Wins));
            Assert.AreEqual(2, service.Value(AchievementMetric.WinStreak));
            Assert.AreEqual(1, service.Value(AchievementMetric.FlawlessWins));
            Assert.AreEqual(1, profiles.Profile.career.streak);
        }

        [Test]
        public void EachTierIsPaidOnceAndSeveralCanComeTogether()
        {
            int kills = Index("kills");
            var goal = balance.achievements[kills];
            var rewards = Finish(-1, also: s => s.Fleet.Kills[0] = goal.targets[1]);
            var own = rewards.Achievements.Where(u => u.Ship < 0).ToList();
            CollectionAssert.AreEqual(new[] { 1, 2 }, own.Select(u => u.Tier));
            Assert.AreSame(goal, own[0].Achievement);
            Assert.AreEqual(2, service.Paid(kills));
            Assert.IsTrue(rewards.Achievements.Any(u => u.Ship == 0), "The ship has earned its own as well");
            Assert.AreEqual(rewards.Achievements.Sum(u => u.Cores), rewards.AchievementCores);
            Assert.AreEqual(rewards.AchievementCores, profiles.Profile.cores);
            Assert.AreEqual(rewards.Achievements.Count, service.TiersPaid);

            Open();
            var next = Finish(-1);
            CollectionAssert.IsEmpty(next.Achievements);
            Assert.AreEqual(rewards.AchievementCores, profiles.Profile.cores);
        }

        [Test]
        public void EverythingCanBeEarned()
        {
            var p = profiles.Profile;
            p.peakTrophies = p.daily.activeDays = p.career.wins = p.career.bestStreak = p.career.flawlessWins = p.career.dailyDuelWins = 1000000;
            foreach (var ship in p.ships) ship.duels = ship.wins = ship.kills = ship.drafted = 1000000;
            Finish(-1);
            Assert.AreEqual(service.TiersTotal, service.TiersPaid);
            int perShip = balance.shipAchievements.Sum(a => a.cores.Sum());
            Assert.AreEqual(balance.achievements.Sum(a => a.cores.Sum()) + perShip * content.Db.Count, p.cores);
        }

        [Test]
        public void TheLentFleetOfTheDailyDuelDoesNotCount()
        {
            Finish(1, livesLost: 0, daily: true, also: s => { s.Fleet.Kills[0] = 1000; s.Drafted[0] = 1000; });
            Assert.AreEqual(0, service.Value(AchievementMetric.Wins));
            Assert.AreEqual(0, service.Value(AchievementMetric.Kills));
            Assert.AreEqual(0, service.Stats(0).duels);
        }

        [Test]
        public void TheDailyDuelIsWonOnceADay()
        {
            profiles.Daily.Refresh();
            profiles.Daily.FinishDuel(0);
            Assert.AreEqual(0, service.Value(AchievementMetric.DailyDuelWins));
            profiles.Daily.FinishDuel(1);
            profiles.Daily.FinishDuel(3);
            Assert.AreEqual(1, service.Value(AchievementMetric.DailyDuelWins));
            now = now.AddDays(1);
            profiles.Daily.Refresh();
            profiles.Daily.FinishDuel(2);
            Assert.AreEqual(2, service.Value(AchievementMetric.DailyDuelWins));
        }

        [Test]
        public void ARealDuelFillsTheStatistics()
        {
            var session = MatchSession.Ranked(content, profiles, 7);
            int picks = 0;
            while (!session.Finished)
            {
                for (; session.Match.Phase == MatchPhase.Draft; picks++) session.Pick(0);
                session.Pick(0); // the draft is over: this one is refused and must not count
                while (session.Match.Phase == MatchPhase.Battle) session.Tick();
                session.NextRound();
            }
            var deck = profiles.Profile.deck.Select(service.Stats).ToList();
            Assert.IsTrue(deck.All(s => s.duels == 1));
            Assert.AreEqual(picks, deck.Sum(s => s.drafted));
            Assert.Greater(deck.Sum(s => s.damage), 0);
            Assert.Greater(deck.Sum(s => s.losses), 0);
        }

        [Test]
        public void ADamagedOrOldSaveGetsSafeStatistics()
        {
            store.SetString(ProfileService.SaveKey,
                "{\"version\":4,\"credits\":7,\"career\":{\"wins\":-3,\"streak\":4,\"bestStreak\":1,\"paid\":[99,-1]},\"ships\":[{\"xp\":20,\"duels\":2,\"wins\":9,\"kills\":-5,\"paid\":[1,2,3,4,5,6]}]}");
            Open();
            Assert.AreEqual(7, profiles.Profile.credits);
            Assert.AreEqual(20, service.Stats(0).xp);
            Assert.AreEqual(0, service.Value(AchievementMetric.Wins));
            Assert.AreEqual(4, service.Value(AchievementMetric.WinStreak));
            Assert.AreEqual(balance.achievements[0].Tiers, service.Paid(0));
            Assert.AreEqual(0, service.Paid(1));
            Assert.AreEqual(2, service.Stats(0).wins);
            Assert.AreEqual(0, service.Stats(0).kills);
            Assert.AreEqual(balance.shipAchievements.Length, service.Stats(0).paid.Length);

            store.SetString(ProfileService.SaveKey, "{\"version\":1,\"trophies\":" + balance.achievements[Index("trophies")].targets[0] + "}");
            Open();
            var rewards = Finish(-1);
            Assert.AreEqual("trophies", rewards.Achievements.Single().Achievement.key, "What an old save already has is paid after the next duel");
        }

        [Test]
        public void TheCatalogIsComplete()
        {
            var all = balance.achievements.Concat(balance.shipAchievements).ToList();
            CollectionAssert.AllItemsAreUnique(all.Select(a => a.key));
            foreach (var a in all)
            {
                CollectionAssert.Contains(Loc.Keys("en"), "achievement." + a.key);
                CollectionAssert.Contains(Loc.Keys("en"), "achievement." + a.key + ".goal");
                Assert.AreEqual(a.targets.Length, a.cores.Length, a.key);
                Assert.Greater(a.Tiers, 0, a.key);
                CollectionAssert.IsOrdered(a.targets, a.key);
                CollectionAssert.AllItemsAreUnique(a.targets, a.key);
                Assert.IsTrue(a.targets[0] > 0 && a.cores.All(c => c > 0), a.key);
            }
            foreach (var a in balance.shipAchievements)
                Assert.LessOrEqual((int)a.metric, (int)AchievementMetric.Drafted, $"A ship does not have {a.metric}");
            foreach (var a in balance.achievements.Where(a => a.metric == AchievementMetric.ShipsWithWins))
                Assert.LessOrEqual(a.targets.Last(), content.Db.Count);
        }
    }
}
