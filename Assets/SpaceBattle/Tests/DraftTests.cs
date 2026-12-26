using NUnit.Framework;
using SpaceBattle.Core.Draft;
using SpaceBattle.Core.Model;
using SpaceBattle.Core.Rng;

namespace SpaceBattle.Tests
{
    public class DraftTests
    {
        [Test]
        public void DrawReturnsConfiguredOfferCount()
        {
            var catalog = TestContent.Catalog();
            var fleet = new Fleet(TestContent.Loadout(), catalog.Capacity, 12);
            var solver = new DraftSolver(catalog, 12, 3, 24, 44);
            var offers = solver.Draw(fleet, new DeterministicRandom(5));

            Assert.AreEqual(3, offers.Length);
            foreach (var o in offers)
                Assert.Contains(o.ShipId, fleet.Deck, "Every offer must reference a deck archetype.");
        }

        [Test]
        public void SquadLimitIsRespected()
        {
            var catalog = TestContent.Catalog();
            const int limit = 12;
            var fleet = new Fleet(TestContent.Loadout(), catalog.Capacity, limit);
            for (int i = 0; i < 100; i++) fleet.AddUnits(0, 3);
            Assert.LessOrEqual(fleet.Count(0), limit);
        }

        [Test]
        public void UpgradeRaisesLevel()
        {
            var catalog = TestContent.Catalog();
            var fleet = new Fleet(TestContent.Loadout(), catalog.Capacity, 12);
            int before = fleet.Level(1);
            DraftSolver.Apply(fleet, new DraftOffer(1, DraftOption.Upgrade, 1));
            Assert.AreEqual(before + 1, fleet.Level(1));
        }

        [Test]
        public void ReinforceAddsUnits()
        {
            var catalog = TestContent.Catalog();
            var fleet = new Fleet(TestContent.Loadout(), catalog.Capacity, 12);
            DraftSolver.Apply(fleet, new DraftOffer(0, DraftOption.Reinforce, 3));
            Assert.AreEqual(3, fleet.Count(0));
        }
    }
}
