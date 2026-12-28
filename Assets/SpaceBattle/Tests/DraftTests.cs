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
            var fleet = new Fleet(TestContent.Loadout(), catalog, 12);
            var solver = new DraftSolver(catalog, 3, 24, 20);
            var offers = solver.Draw(fleet, new DeterministicRandom(5));

            Assert.AreEqual(3, offers.Length);
            foreach (var o in offers)
                Assert.Contains(o.ShipId, fleet.Deck, "Every offer must reference a deck archetype.");
        }

        [Test]
        public void OfferKindsFollowConfiguredPercents()
        {
            var catalog = TestContent.Catalog();
            var fleet = new Fleet(TestContent.Loadout(), catalog, 12);
            foreach (int id in fleet.Deck) fleet.AddUnits(id, 3);
            var solver = new DraftSolver(catalog, 3, 30, 25);
            var rng = new DeterministicRandom(1);

            var count = new int[3];
            const int draws = 10000;
            for (int i = 0; i < draws; i++)
                foreach (var o in solver.Draw(fleet, rng)) count[(int)o.Option]++;

            Assert.AreEqual(30.0, 100.0 * count[(int)DraftOption.Upgrade] / (draws * 3), 1.0);
            Assert.AreEqual(25.0, 100.0 * count[(int)DraftOption.Double] / (draws * 3), 1.0);
        }

        [Test]
        public void LimitIsTheSameNumberOfSquadsForEveryShip()
        {
            var catalog = TestContent.Catalog();
            const int limit = 5;
            var fleet = new Fleet(TestContent.Loadout(), catalog, limit);
            var solver = new DraftSolver(catalog, 3, 0, 0);
            var rng = new DeterministicRandom(2);
            for (int i = 0; i < 100; i++)
                foreach (var offer in solver.Draw(fleet, rng)) DraftSolver.Apply(fleet, offer);
            foreach (int id in fleet.Deck)
            {
                Assert.AreEqual(limit * catalog.Get(id).SquadSize, fleet.Count(id));
                Assert.Greater(fleet.Upgrades(id), 0, "A full class is offered upgrades instead");
            }
        }

        [Test]
        public void UpgradeIsCountedApartFromTheLevel()
        {
            var catalog = TestContent.Catalog();
            var fleet = new Fleet(TestContent.Loadout(), catalog, 12);
            int level = fleet.Level(1);
            DraftSolver.Apply(fleet, new DraftOffer(1, DraftOption.Upgrade, 1));
            Assert.AreEqual(1, fleet.Upgrades(1));
            Assert.AreEqual(level, fleet.Level(1));
        }

        [Test]
        public void ReinforceAddsUnits()
        {
            var catalog = TestContent.Catalog();
            var fleet = new Fleet(TestContent.Loadout(), catalog, 12);
            DraftSolver.Apply(fleet, new DraftOffer(0, DraftOption.Reinforce, 3));
            Assert.AreEqual(3, fleet.Count(0));
        }
    }
}
