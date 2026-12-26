using NUnit.Framework;
using SpaceBattle.Core.AI;
using SpaceBattle.Core.Match;
using SpaceBattle.Core.Rng;

namespace SpaceBattle.Tests
{
    public class BattleSimulatorTests
    {
        [Test]
        public void SameSeedProducesSameOutcome()
        {
            Assert.AreEqual(RunMatchOutcome(777), RunMatchOutcome(777),
                "A deterministic match must produce the same outcome for the same seed.");
        }

        [Test]
        public void DifferentSeedsCanDiffer()
        {
            // Not a strict requirement, but a sanity check that the seed actually matters.
            bool anyDifferent = false;
            int baseline = RunMatchOutcome(1);
            for (int s = 2; s < 40 && !anyDifferent; s++)
                if (RunMatchOutcome(s) != baseline) anyDifferent = true;
            Assert.IsTrue(anyDifferent, "Expected at least one differing outcome across seeds.");
        }

        [Test]
        public void MatchAlwaysFinishes()
        {
            var catalog = TestContent.Catalog();
            var match = new MatchController(42, TestContent.Loadout(), TestContent.Loadout(), catalog, TestContent.Config());
            var rng = new DeterministicRandom(99);

            int guard = 0;
            while (match.Phase != MatchPhase.Finished && guard++ < 10000)
                Advance(match, catalog, rng);

            Assert.AreEqual(MatchPhase.Finished, match.Phase);
            Assert.IsTrue(match.PlayerLives <= 0 || match.RivalLives <= 0);
        }

        static int RunMatchOutcome(int seed)
        {
            var catalog = TestContent.Catalog();
            var match = new MatchController(seed, TestContent.Loadout(), TestContent.Loadout(), catalog, TestContent.Config());
            var rng = new DeterministicRandom(seed ^ 0x5BD1E995);
            while (match.Phase != MatchPhase.Finished)
                Advance(match, catalog, rng);
            return match.Outcome;
        }

        static void Advance(MatchController match, Core.Ships.ShipCatalog catalog, DeterministicRandom rng)
        {
            switch (match.Phase)
            {
                case MatchPhase.Draft: match.Pick(DraftAi.ChooseOffer(match.Offers, match.Player, match.Rival, catalog, TestContent.Config(), rng)); break;
                case MatchPhase.Battle: match.ResolveBattle(); break;
                case MatchPhase.Debrief: match.NextRound(); break;
            }
        }
    }
}
