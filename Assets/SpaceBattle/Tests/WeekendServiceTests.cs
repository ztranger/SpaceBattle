using System;
using System.Linq;
using NUnit.Framework;
using SpaceBattle.Core.Match;
using SpaceBattle.Data;
using SpaceBattle.Game;
using SpaceBattle.Meta;

namespace SpaceBattle.Tests
{
    public class WeekendServiceTests
    {
        static readonly DateTime Saturday = new DateTime(2027, 1, 2, 12, 0, 0);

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
            profiles = new ProfileService(store, content.Db, content.Balance, () => now);
            GoTo(Saturday);
        }

        [TearDown]
        public void TearDown() => Loc.SetLanguage(languageBefore);

        void GoTo(DateTime date)
        {
            now = date;
            profiles.Refresh(out _, out _);
        }

        /// <summary>A weekend with a rule that lends fleets, or one that does not.</summary>
        void GoToWeekend(bool lent)
        {
            for (int week = 0; profiles.Weekend.Rule.lightFleets != lent; week++)
            {
                Assert.Less(week, 10);
                GoTo(now.AddDays(7));
            }
        }

        WeekendService Weekend => profiles.Weekend;
        BalanceConfig B => content.Balance;

        MatchRewards Finish(int outcome, MatchMode mode = MatchMode.Weekend)
        {
            var rewards = new MatchRewards();
            Weekend.OnMatchFinished(new MatchStats { Outcome = outcome, Mode = mode }, rewards);
            return rewards;
        }

        static void Play(MatchSession session)
        {
            while (!session.Finished)
            {
                while (session.Match.Phase == MatchPhase.Draft) session.Pick(0);
                while (session.Match.Phase == MatchPhase.Battle) session.Tick();
                session.NextRound();
            }
        }

        [Test]
        public void TheEventIsOnOnSaturdayAndSunday()
        {
            for (int i = 0; i < 14; i++)
            {
                GoTo(Saturday.AddDays(i));
                bool weekend = now.DayOfWeek == DayOfWeek.Saturday || now.DayOfWeek == DayOfWeek.Sunday;
                Assert.AreEqual(weekend, Weekend.Active, now.DayOfWeek.ToString());
                Assert.AreEqual(weekend, MatchSession.Weekend(content, profiles, 1) != null);
            }
        }

        [Test]
        public void EveryRuleHasItsWeekAndItsWords([Values("en", "ru")] string language)
        {
            var keys = Loc.Keys(language);
            var seen = Enumerable.Range(0, B.weekendRules.Length).Select(week =>
            {
                GoTo(Saturday.AddDays(7 * week));
                return Weekend.Rule;
            }).ToArray();
            CollectionAssert.AreEquivalent(B.weekendRules, seen);
            foreach (var rule in B.weekendRules)
            {
                CollectionAssert.Contains(keys, "weekend." + rule.key);
                CollectionAssert.Contains(keys, "weekend." + rule.key + ".desc");
            }
        }

        [Test]
        public void EveryRuleChangesTheMatch()
        {
            var usual = B.ToMatchConfig();
            foreach (var rule in B.weekendRules)
            {
                var config = B.ToMatchConfig();
                rule.ApplyTo(config);
                bool differs = config.CounterBonusPercent != usual.CounterBonusPercent || config.StartingLives != usual.StartingLives
                    || config.UpgradeRollPercent != usual.UpgradeRollPercent || config.SquadLimit != usual.SquadLimit;
                Assert.IsTrue(differs, rule.key);
            }
        }

        [Test]
        public void WinsOfOneWeekendAreRewardedOnce()
        {
            Assert.AreEqual(B.weekendWins.Length, B.weekendCredits.Length);
            Assert.AreEqual(B.weekendWins.Length, B.weekendCores.Length);
            CollectionAssert.IsOrdered(B.weekendWins);

            Finish(-1);
            Finish(1, MatchMode.Ranked);
            Assert.AreEqual(0, Weekend.Wins);
            for (int win = 1; win <= B.weekendWins.Last() + 2; win++)
            {
                if (win == 2) GoTo(now.AddDays(1)); // Sunday is the same weekend
                Assert.AreEqual(B.weekendWins.Contains(win) ? win : 0, Finish(1).WeekendGoal);
            }
            Assert.AreEqual(0, Weekend.NextGoal);
            Assert.AreEqual(B.weekendCredits.Sum(), profiles.Profile.credits);
            Assert.AreEqual(B.weekendCores.Sum(), profiles.Profile.cores);

            GoTo(Saturday.AddDays(7));
            Assert.AreEqual(0, Weekend.Wins);
            Assert.AreEqual(B.weekendWins[0], Weekend.NextGoal);
        }

        [Test]
        public void EventDuelsLeaveTrophiesAndStatisticsAlone()
        {
            GoToWeekend(lent: false);
            profiles.Profile.trophies = profiles.Profile.peakTrophies = 100;
            var session = MatchSession.Weekend(content, profiles, 3);
            Assert.AreEqual(MatchMode.Weekend, session.Mode);
            Play(session);
            var p = profiles.Profile;
            Assert.AreEqual(100, p.trophies);
            Assert.AreEqual(0, session.Rewards.Trophies);
            Assert.Greater(session.Rewards.Credits, 0);
            Assert.Greater(session.Rewards.SeasonPoints, 0);
            Assert.AreEqual(0, p.ships.Sum(s => s.duels));
            Assert.Greater(p.ships[p.deck[0]].xp, 0, "Own ships gain mastery");
        }

        [Test]
        public void ASwarmWeekendLendsEqualLightFleets()
        {
            GoToWeekend(lent: true);
            foreach (int seed in Enumerable.Range(0, 50))
            {
                var (player, rival) = Weekend.LightFleets(seed);
                foreach (var fleet in new[] { player, rival })
                {
                    Assert.AreEqual(4, fleet.ShipIds.Distinct().Count());
                    foreach (int id in fleet.ShipIds) Assert.Greater(content.Db.GetById(id).SquadSize, 1);
                    Assert.AreEqual(1, fleet.Levels.Distinct().Count());
                }
                Assert.AreEqual(player.Levels[0], rival.Levels[0]);
            }
            var session = MatchSession.Weekend(content, profiles, 3);
            Assert.AreEqual(Weekend.Rule.squadLimit, session.Config.SquadLimit);
            Play(session);
            Assert.AreEqual(0, profiles.Profile.ships.Sum(s => s.xp), "A lent fleet teaches own ships nothing");
        }
    }
}
