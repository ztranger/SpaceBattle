using System;
using NUnit.Framework;
using SpaceBattle.Core.AI;
using SpaceBattle.Core.Match;
using SpaceBattle.Core.Numerics;
using SpaceBattle.Core.Rng;
using SpaceBattle.Core.Ships;

namespace SpaceBattle.Tests
{
    /// <summary>Uses Core only and lives in an all-platform assembly, so it can run inside a player build.</summary>
    public class DeterminismTests
    {
        // Fingerprint of 20 full matches. The same value must come out on every runtime
        // and platform. If a deliberate rule change moves it, bump MatchReplay.CurrentRules
        // and put the new value here; if nothing was meant to change, it is a bug.
        const ulong GoldenHash = 9124437249215554379UL;

        static MatchController PlayMatch(ShipCatalog catalog, int seed)
        {
            var cfg = new MatchConfig { RivalMistakePercent = 20, CommanderPercent = 6 };
            var match = new MatchController(seed, TestContent.Loadout(), TestContent.Loadout(), catalog, cfg);
            var rng = new DeterministicRandom(seed + 1000);
            while (match.Phase != MatchPhase.Finished)
            {
                if (match.Phase == MatchPhase.Draft) match.Pick(DraftAi.ChooseOffer(match.Offers, match.Player, match.Rival, catalog, cfg, rng));
                else if (match.Phase == MatchPhase.Battle) match.ResolveBattle();
                else match.NextRound();
            }
            return match;
        }

        [Test]
        public void MatchesGiveTheGoldenHashOnEveryPlatform()
        {
            var catalog = TestContent.Catalog();
            var hash = new StateHash();
            for (int seed = 0; seed < 20; seed++)
                foreach (ulong round in PlayMatch(catalog, seed).RoundHashes)
                {
                    hash.Add(unchecked((int)round));
                    hash.Add(unchecked((int)(round >> 32)));
                }
            Assert.AreEqual(GoldenHash, hash.Value);
        }

        [Test]
        public void SqrtIsExactlyRoundedDown()
        {
            foreach (long v in new long[] { 0, 1, 2, 3, 4, 15, 16, 17, 1L << 40, (1L << 40) - 1, 85899345920000, long.MaxValue })
            {
                long r = Fixed.Sqrt(v);
                Assert.IsTrue((decimal)r * r <= v && (decimal)(r + 1) * (r + 1) > v, $"sqrt({v}) = {r}");
            }
        }

        [Test]
        public void HashDependsOnOrder()
        {
            StateHash a = new StateHash(), b = new StateHash();
            a.Add(1); a.Add(2);
            b.Add(2); b.Add(1);
            Assert.AreNotEqual(a.Value, b.Value);
        }

        [Test]
        public void ReplayReproducesTheMatch()
        {
            var catalog = TestContent.Catalog();
            for (int seed = 0; seed < 10; seed++)
            {
                var match = PlayMatch(catalog, seed);
                Assert.AreEqual(ReplayStatus.Ok, match.ToReplay().Play(TestContent.Catalog(), out int outcome));
                Assert.AreEqual(match.Outcome, outcome);
            }
        }

        [Test]
        public void ReplayReproducesASurrender([Values(0, 25)] int tick, [Values(1, 2)] int round)
        {
            var catalog = TestContent.Catalog();
            var match = new MatchController(5, TestContent.Loadout(), TestContent.Loadout(), catalog, TestContent.Config());
            while (match.Phase != MatchPhase.Battle || match.Round < round)
            {
                if (match.Phase == MatchPhase.Draft) match.Pick(0);
                else if (match.Phase == MatchPhase.Battle) match.ResolveBattle();
                else match.NextRound();
            }
            for (int i = 0; i < tick; i++) match.Tick();
            match.Surrender();

            var replay = match.ToReplay();
            Assert.AreEqual(ReplayStatus.Ok, replay.Play(catalog, out int outcome));
            Assert.AreEqual(-1, outcome);

            replay.surrenderTick++;
            Assert.AreEqual(ReplayStatus.Diverged, replay.Play(catalog, out _));
            replay.surrenderTick = -1;
            Assert.AreNotEqual(ReplayStatus.Ok, replay.Play(catalog, out _));
        }

        [Test]
        public void ReplayReproducesASurrenderInADraft([Values(0, 1)] int picks, [Values(1, 2)] int round)
        {
            var catalog = TestContent.Catalog();
            var match = new MatchController(5, TestContent.Loadout(), TestContent.Loadout(), catalog, TestContent.Config());
            while (match.Round < round)
            {
                if (match.Phase == MatchPhase.Draft) match.Pick(0);
                else if (match.Phase == MatchPhase.Battle) match.ResolveBattle();
                else match.NextRound();
            }
            for (int i = 0; i < picks; i++) match.Pick(0);
            Assert.AreEqual(MatchPhase.Draft, match.Phase);
            match.Surrender();
            Assert.AreEqual(MatchPhase.Finished, match.Phase);

            var replay = match.ToReplay();
            Assert.AreEqual(ReplayStatus.Ok, replay.Play(catalog, out int outcome));
            Assert.AreEqual(-1, outcome);
            replay.surrenderTick = 5;
            Assert.AreEqual(ReplayStatus.Malformed, replay.Play(catalog, out _));
            replay.surrenderTick = -1;
            Assert.AreEqual(ReplayStatus.Malformed, replay.Play(catalog, out _));
        }

        [Test]
        public void ReplayRejectsWhatItCannotTrust()
        {
            var catalog = TestContent.Catalog();
            ReplayStatus After(Action<MatchReplay> change)
            {
                var replay = PlayMatch(catalog, 3).ToReplay();
                change(replay);
                return replay.Play(catalog, out _);
            }

            Assert.AreEqual(ReplayStatus.Ok, After(r => { }));
            Assert.AreEqual(ReplayStatus.RulesChanged, After(r => r.rules++));
            Assert.AreEqual(ReplayStatus.ContentChanged, After(r => r.contentHash++));
            Assert.AreEqual(ReplayStatus.Diverged, After(r => r.seed++));
            Assert.AreEqual(ReplayStatus.Diverged, After(r => r.playerLevels = new[] { 5, 5, 5, 5 }));
            Assert.AreEqual(ReplayStatus.Diverged, After(r => r.config.CounterBonusPercent = 0));
            Assert.AreEqual(ReplayStatus.Malformed, After(r => r.picks[0] = 9));
            Assert.AreEqual(ReplayStatus.Malformed, After(r => Array.Resize(ref r.picks, r.picks.Length + 1)));
            Assert.AreEqual(ReplayStatus.Malformed, After(r => r.playerDeck = new[] { 0, 99 }));
            Assert.AreEqual(ReplayStatus.Malformed, After(r => r.picks = null));
        }

        [Test]
        public void UnfinishedMatchHasNoReplay()
        {
            var match = new MatchController(1, TestContent.Loadout(), TestContent.Loadout(), TestContent.Catalog(), TestContent.Config());
            Assert.Throws<InvalidOperationException>(() => match.ToReplay());
        }
    }
}
