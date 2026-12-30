using NUnit.Framework;
using UnityEngine;
using SpaceBattle.Core.Match;
using SpaceBattle.Game;
using SpaceBattle.Meta;

namespace SpaceBattle.Tests
{
    public class MatchSessionTests
    {
        GameContent content;
        ProfileService profiles;
        MatchSession session;
        string languageBefore;

        [SetUp]
        public void SetUp()
        {
            languageBefore = Loc.Language;
            content = GameContent.Load();
            profiles = new ProfileService(new InMemorySaveStore(), content.Db, content.Balance);
            session = MatchSession.Ranked(content, profiles, 7);
        }

        [TearDown]
        public void TearDown() => Loc.SetLanguage(languageBefore);

        void DraftRound()
        {
            while (session.Match.Phase == MatchPhase.Draft) session.Pick(0);
        }

        [Test]
        public void TheRivalIsCalledByANameFromTheFile()
        {
            CollectionAssert.Contains(content.RivalNames, session.RivalName);
            Assert.AreEqual(session.RivalName, MatchSession.Ranked(content, profiles, 7).RivalName, "The seed decides");
            foreach (int seed in new[] { int.MinValue, -1, 0, int.MaxValue })
                CollectionAssert.Contains(content.RivalNames, MatchSession.Ranked(content, profiles, seed).RivalName);
        }

        [Test]
        public void EveryLineOfTheFileIsAName()
            => CollectionAssert.AreEqual(new[] { "Orion", "Dark Comet", "Вега" }, GameContent.ParseNames("\uFEFFOrion\r\n\r\n  Dark Comet \nВега"));

        [Test]
        public void RewardsAreGrantedOnceWhenTheMatchEnds()
        {
            while (!session.Finished)
            {
                Assert.AreEqual(0, profiles.Profile.credits);
                DraftRound();
                while (session.Match.Phase == MatchPhase.Battle) session.Tick();
                session.NextRound();
            }

            int credits = profiles.Profile.credits;
            Assert.Greater(credits, 0);
            Assert.AreEqual(credits, session.Rewards.Credits);
            Assert.AreEqual(profiles.Profile.trophies, session.Rewards.Trophies);

            session.Tick();
            Assert.AreEqual(credits, profiles.Profile.credits);
        }

        [Test]
        public void SurrenderTakesTrophiesAndPaysNothing([Values] bool inBattle)
        {
            var p = profiles.Profile;
            var balance = content.Balance;
            p.trophies = 100;
            p.career.streak = 2;
            int cores = p.cores, ship = p.deck[0];
            if (inBattle)
            {
                DraftRound();
                for (int i = 0; i < 10; i++) session.Tick();
            }
            else session.Pick(0);
            session.Surrender();
            Assert.IsTrue(session.Finished);
            Assert.IsEmpty(session.Match.Offers);
            Assert.AreEqual(-1, session.Match.Outcome);
            Assert.AreEqual(0, session.LivesKept);
            Assert.AreEqual(-balance.lossTrophies, session.Rewards.Trophies);
            Assert.AreEqual(0, p.career.streak, "A surrender breaks the winning streak");

            session.Surrender();
            session.Tick();
            Assert.AreEqual(100 - balance.lossTrophies, p.trophies, "Trophies are taken once");
            Assert.AreEqual(0, p.credits);
            Assert.AreEqual(cores, p.cores);
            Assert.AreEqual(0, p.commanderXp);
            Assert.AreEqual(0, p.season.points);
            Assert.AreEqual(0, p.ships[ship].xp);
            foreach (var quest in p.daily.quests) Assert.AreEqual(0, quest.progress);
            Assert.AreEqual(1, profiles.Achievements.Stats(ship).duels);
            Assert.AreEqual(0, profiles.Achievements.Stats(ship).damage);
        }

        [Test]
        public void ThereIsNothingToSurrenderBetweenRounds()
        {
            DraftRound();
            while (session.Match.Phase == MatchPhase.Battle) session.Tick();
            session.Surrender();
            Assert.AreEqual(MatchPhase.Debrief, session.Match.Phase);
        }

        [Test]
        public void SurrenderingTheWeekendEventTakesNoTrophies()
        {
            profiles.Profile.trophies = 100;
            var rewards = profiles.TakeSurrender(new MatchStats { Mode = MatchMode.Weekend, Deck = profiles.Profile.deck });
            Assert.AreEqual(100, profiles.Profile.trophies);
            Assert.AreEqual(0, rewards.Trophies);
            Assert.AreEqual(0, profiles.Profile.credits);
        }

        [Test]
        public void RunnerEndsASurrenderedBattleLikeAnyOther()
        {
            DraftRound();
            var runner = new BattleRunner(session);
            Assert.AreEqual(BattleStep.Running, runner.Advance(0.1f));
            int ticks = session.Match.Battle.Ticks;
            session.Surrender();
            Assert.AreEqual(BattleStep.Ended, runner.Advance(0.1f));
            Assert.AreEqual(ticks, session.Match.Battle.Ticks);
            Assert.AreEqual(BattleStep.Settling, runner.Advance(0.1f));
            Assert.AreEqual(BattleStep.Done, runner.Advance(1f));
        }

        [Test]
        public void ReplaySurvivesJson()
        {
            while (!session.Finished)
            {
                DraftRound();
                while (session.Match.Phase == MatchPhase.Battle) session.Tick();
                session.NextRound();
            }

            string json = JsonUtility.ToJson(session.Match.ToReplay());
            var replay = JsonUtility.FromJson<MatchReplay>(json);
            Assert.AreEqual(ReplayStatus.Ok, replay.Play(content.Catalog, out int outcome));
            Assert.AreEqual(session.Match.Outcome, outcome);
        }

        [Test]
        public void RunnerPlaysTicksAtTheConfiguredRate()
        {
            DraftRound();
            var runner = new BattleRunner(session);
            float tick = 1f / session.Config.TicksPerSecond;
            Assert.AreEqual(BattleStep.Running, runner.Advance(tick * 2.5f));
            Assert.AreEqual(2, session.Match.Battle.Ticks);
            Assert.AreEqual(0.5f, runner.Alpha, 0.01f);
        }

        [Test]
        public void PausedRunnerDoesNotAdvance()
        {
            DraftRound();
            var runner = new BattleRunner(session) { Paused = true };
            Assert.AreEqual(BattleStep.Running, runner.Advance(1f));
            Assert.AreEqual(0, session.Match.Battle.Ticks);
        }

        [Test]
        public void LongFrameDoesNotFastForwardTheBattle()
        {
            DraftRound();
            new BattleRunner(session).Advance(60f);
            Assert.LessOrEqual(session.Match.Battle.Ticks, session.Config.TicksPerSecond / 5);
        }

        [Test]
        public void RunnerReportsEndOnceThenSettlesThenDone()
        {
            DraftRound();
            var runner = new BattleRunner(session);
            int guard = 0;
            while (runner.Advance(0.1f) == BattleStep.Running) Assert.Less(guard++, 1000);

            Assert.AreNotEqual(MatchPhase.Battle, session.Match.Phase);
            Assert.AreEqual(0f, runner.SettleProgress);
            Assert.AreEqual(BattleStep.Settling, runner.Advance(0.1f));
            float progress = runner.SettleProgress;
            Assert.That(progress, Is.InRange(0.01f, 0.99f));
            runner.Paused = true;
            runner.Advance(1f);
            Assert.AreEqual(progress, runner.SettleProgress);
            runner.Paused = false;
            Assert.AreEqual(BattleStep.Settling, runner.Advance(0.1f));
            Assert.Greater(runner.SettleProgress, progress);
            Assert.AreEqual(BattleStep.Done, runner.Advance(1f));
            Assert.AreEqual(1f, runner.SettleProgress);
        }
    }
}
