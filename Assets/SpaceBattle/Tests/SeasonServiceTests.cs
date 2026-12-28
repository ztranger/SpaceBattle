using System;
using System.Linq;
using NUnit.Framework;
using SpaceBattle.Data;
using SpaceBattle.Game;
using SpaceBattle.Meta;

namespace SpaceBattle.Tests
{
    public class SeasonServiceTests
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
            now = new DateTime(2026, 12, 28, 12, 0, 0); // the first day of season 1
            Open();
        }

        [TearDown]
        public void TearDown() => Loc.SetLanguage(languageBefore);

        void Open()
        {
            profiles = new ProfileService(store, content.Db, content.Balance, () => now);
            Refresh();
        }

        bool Refresh()
        {
            profiles.Refresh(out _, out bool newSeason);
            return newSeason;
        }

        SeasonService Season => profiles.Season;
        BalanceConfig B => content.Balance;

        MatchRewards Finish(int outcome = 1)
        {
            var rewards = new MatchRewards();
            Season.OnMatchFinished(new MatchStats { Outcome = outcome }, rewards);
            return rewards;
        }

        MatchRewards ReachLevel(int level)
        {
            Season.State.points = level * B.seasonPointsPerLevel - 1;
            return Finish();
        }

        void NextSeason()
        {
            now = now.AddDays(B.seasonDays);
            Assert.IsTrue(Refresh());
        }

        // ---- Calendar ----

        [Test]
        public void SeasonsAreWholeWeeksAndFollowTheCalendar()
        {
            Assert.AreEqual(0, B.seasonDays % 7);
            Assert.AreEqual(1, Season.State.number);
            Assert.AreEqual(B.seasonDays, Season.DaysLeft);
            now = now.AddDays(B.seasonDays - 1);
            Assert.IsFalse(Refresh());
            Assert.AreEqual(1, Season.DaysLeft);
            now = now.AddDays(1);
            Assert.IsTrue(Refresh());
            Assert.AreEqual(2, Season.State.number);
            Assert.AreEqual(B.seasonDays, Season.DaysLeft);
        }

        [Test]
        public void OldSaveStartsTheCurrentSeasonAndKeepsItsTrophies()
        {
            store = new InMemorySaveStore();
            store.SetString(ProfileService.SaveKey, "{\"version\":5,\"credits\":7,\"trophies\":1500}");
            now = now.AddDays(3 * B.seasonDays);
            Open();
            Assert.AreEqual(4, Season.State.number);
            Assert.AreEqual(1500, profiles.Profile.trophies);
            Assert.AreEqual(1500, Season.State.peak);
            Assert.AreEqual(0, Season.State.report.number);
            Assert.AreEqual(7, profiles.Profile.credits);
        }

        // ---- The end ----

        [Test]
        public void TheEndPaysForTheBestLeagueAndCutsOnlyTrophiesAboveTheFloor()
        {
            var p = profiles.Profile;
            p.peakTrophies = p.trophies = 2000;
            Season.State.peak = 2100;
            Finish();
            NextSeason();

            int kept = B.seasonTrophyFloor + (2000 - B.seasonTrophyFloor) * B.seasonTrophyKeepPercent / 100;
            Assert.AreEqual(kept, p.trophies);
            Assert.AreEqual(2000, p.peakTrophies, "Ships stay unlocked");
            Assert.AreEqual(kept, Season.State.peak);
            Assert.AreEqual(0, Season.State.points);
            Assert.AreEqual(0, Season.State.paid);
            Assert.AreEqual(B.seasonLeagueCredits.Last(), p.credits);
            Assert.AreEqual(B.seasonLeagueCores.Last(), p.cores);

            Open();
            var report = Season.State.report;
            Assert.AreEqual(1, report.number, "The report waits until it is read");
            Assert.AreEqual(2000, report.trophiesBefore);
            Assert.AreEqual(kept, report.trophiesAfter);
            Season.MarkReportRead();
            Open();
            Assert.AreEqual(0, Season.State.report.number);
            Assert.AreEqual(B.seasonLeagueCredits.Last(), profiles.Profile.credits, "Paid once");
        }

        [Test]
        public void TheFloorIsAboveEveryUnlock()
        {
            Assert.GreaterOrEqual(B.seasonTrophyFloor, content.Db.Ships.Max(s => s.UnlockTrophies));
            Assert.AreEqual(B.seasonTrophyFloor, Season.AfterReset(B.seasonTrophyFloor));
            Assert.AreEqual(40, Season.AfterReset(40));
        }

        [Test]
        public void AMissedSeasonTakesNothing()
        {
            profiles.Profile.trophies = 1500;
            NextSeason();
            Assert.AreEqual(1500, profiles.Profile.trophies);
            Assert.AreEqual(0, profiles.Profile.credits);
            Assert.AreEqual(0, Season.State.report.number);
        }

        [Test]
        public void ManyMissedSeasonsCutTheTrophiesOnce()
        {
            profiles.Profile.trophies = 1500;
            Finish();
            now = now.AddDays(10 * B.seasonDays);
            Refresh();
            Assert.AreEqual(Season.AfterReset(1500), profiles.Profile.trophies);
        }

        [Test]
        public void TurningTheClockBackPaysNothing()
        {
            NextSeason();
            profiles.Profile.trophies = 1500;
            Finish();
            now = now.AddDays(-B.seasonDays);
            Assert.IsTrue(Refresh());
            Assert.AreEqual(1500, profiles.Profile.trophies);
            Assert.AreEqual(0, profiles.Profile.credits);
            Assert.AreEqual(0, Season.State.points);
        }

        // ---- Track ----

        [Test]
        public void MatchesAndQuestsGivePoints()
        {
            Assert.AreEqual(B.seasonPointsPerMatch, Finish(-1).SeasonPoints);
            Assert.AreEqual(B.seasonPointsPerMatch + B.seasonPointsWinBonus, Finish(1).SeasonPoints);
            var rewards = new MatchRewards { CompletedQuests = new[] { new DailyQuest(), new DailyQuest() } };
            Season.OnMatchFinished(new MatchStats { Outcome = -1 }, rewards);
            Assert.AreEqual(B.seasonPointsPerMatch + 2 * B.seasonPointsPerQuest, rewards.SeasonPoints);
        }

        [Test]
        public void EveryLevelIsPaidOnce()
        {
            var rewards = ReachLevel(Season.MaxLevel);
            Assert.AreEqual(Season.MaxLevel, rewards.SeasonLevel);
            Assert.AreEqual(B.seasonCredits.Sum(), profiles.Profile.credits);
            Assert.AreEqual(B.seasonCores.Sum(), profiles.Profile.cores);
            Assert.AreEqual(0, Finish().SeasonLevel);
            Assert.AreEqual(B.seasonCredits.Sum(), profiles.Profile.credits);

            rewards = ReachLevel(Season.MaxLevel + 1);
            Assert.AreEqual(B.seasonExtraCredits, rewards.SeasonReward.Credits, "The track goes on");
        }

        [Test]
        public void EveryLevelGivesSomething()
        {
            Assert.AreEqual(B.seasonCredits.Length, B.seasonCores.Length);
            for (int level = 1; level <= Season.MaxLevel; level++)
            {
                var reward = Season.RewardAt(level);
                Assert.IsTrue(reward.Credits > 0 || reward.Cores > 0 || Season.LookAt(level) != null, $"Level {level} is empty");
            }
        }

        [Test]
        public void TheLastLevelGivesTheLookToEveryShipForGood()
        {
            var look = Season.Look;
            int id = Array.IndexOf(B.cosmetics, look) + 1;
            Assert.IsFalse(profiles.Mastery.Owns(0, id));
            Assert.AreSame(look, ReachLevel(Season.MaxLevel).SeasonLook);
            Assert.AreSame(look, Season.LookAt(Season.MaxLevel), "The paid tile still shows it");
            foreach (var ship in content.Db.Ships) Assert.IsTrue(profiles.Mastery.Owns(ship.Id, id));
            Assert.IsTrue(profiles.Mastery.TryEquip(0, look.slot, id));

            NextSeason();
            Assert.AreNotSame(look, Season.Look);
            Open();
            Assert.AreSame(look, profiles.Mastery.Equipped(0, look.slot), "It stays on in the next season");
        }

        [Test]
        public void ALookThatComesAgainIsPaidInCores()
        {
            ReachLevel(Season.MaxLevel);
            int turns = B.cosmetics.Max(c => c.season);
            var look = Season.Look;
            for (int i = 0; i < turns; i++) NextSeason();
            Assert.AreSame(look, Season.Look);
            Assert.IsNull(Season.LookAt(Season.MaxLevel));
            Assert.AreEqual(B.seasonRepeatCores, Season.RewardAt(Season.MaxLevel).Cores);

            int cores = profiles.Profile.cores;
            Assert.IsNull(ReachLevel(Season.MaxLevel).SeasonLook);
            Assert.AreEqual(cores + B.seasonCores.Sum() + B.seasonRepeatCores, profiles.Profile.cores);
        }

        [Test]
        public void SeasonLooksTakeTurnsWithoutGaps()
        {
            var turns = B.cosmetics.Where(c => c.season > 0).Select(c => c.season).OrderBy(n => n).ToArray();
            CollectionAssert.AreEqual(Enumerable.Range(1, turns.Length), turns);
            Assert.LessOrEqual(B.cosmetics.Length, 31);
            Assert.AreEqual(League.Count, B.seasonLeagueCredits.Length);
            Assert.AreEqual(League.Count, B.seasonLeagueCores.Length);
        }
    }
}
