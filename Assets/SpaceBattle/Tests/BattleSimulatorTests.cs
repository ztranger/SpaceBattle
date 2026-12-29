using NUnit.Framework;
using SpaceBattle.Core.AI;
using SpaceBattle.Core.Combat;
using SpaceBattle.Core.Match;
using SpaceBattle.Core.Model;
using SpaceBattle.Core.Numerics;
using SpaceBattle.Core.Rng;

namespace SpaceBattle.Tests
{
    public class BattleSimulatorTests
    {
        static BattleSimulator SwarmAgainstOne(int count)
        {
            var catalog = TestContent.Catalog();
            var ally = new Fleet(TestContent.Loadout(), catalog, 8);
            var enemy = new Fleet(TestContent.Loadout(), catalog, 8);
            ally.AddUnits(0, count);
            enemy.AddUnits(2, 1);
            return new BattleSimulator(ally, enemy, catalog, 20, 22, 0, 0, 0, 0);
        }

        static long Distance(ShipInstance ship, int x, int y)
        {
            long dx = ship.X - x, dy = ship.Y - y;
            return Fixed.Sqrt(dx * dx + dy * dy);
        }

        [Test]
        public void CrowdedRowsStartApartAndNeitherFleetHasPriority()
        {
            var catalog = TestContent.Catalog();
            var fleet = new Fleet(TestContent.Loadout(), catalog, 8);
            fleet.AddUnits(1, 16);
            var battle = new BattleSimulator(fleet, fleet, catalog, 20, 22, 0, 0, 0, 0);
            var ships = battle.Ships;
            for (int i = 0; i < fleet.TotalUnits(); i++)
                for (int j = 0; j < i; j++)
                    Assert.Greater(Distance(ships[i], ships[j].X, ships[j].Y), 7 * Fixed.One);

            battle.Resolve();
            Assert.AreEqual(0, battle.Winner);
        }

        [Test]
        public void ShipsClosingOnTheSameTargetKeepSpaceAndBothFire()
        {
            var battle = SwarmAgainstOne(2);
            var a = battle.Ships[0];
            var b = battle.Ships[1];
            a.X = 45 * Fixed.One;
            b.X = 55 * Fixed.One;
            battle.Ships[2].X = 50 * Fixed.One;
            bool firedA = false, firedB = false;
            for (int tick = 0; tick < 80; tick++)
            {
                battle.Step();
                Assert.Greater(Distance(a, b.X, b.Y), 4 * Fixed.One);
                foreach (var e in battle.Events)
                {
                    if (e.Kind != BattleEventKind.Shot || e.Target != 2) continue;
                    if (e.Ship == 0) firedA = true;
                    if (e.Ship == 1) firedB = true;
                }
                if (firedA && firedB) break;
            }
            Assert.IsTrue(firedA && firedB);
        }

        [Test]
        public void StackedShipsSpreadWhileInRangeWithoutJumping()
        {
            var battle = SwarmAgainstOne(4);
            var ships = battle.Ships;
            for (int i = 0; i < 4; i++) ships[i].X = 50 * Fixed.One;
            ships[4].X = ships[0].X;
            ships[4].Y = ships[0].Y + 10 * Fixed.One;
            int x = ships[0].X, y = ships[0].Y;

            battle.Step();
            Assert.AreEqual(BattleEventKind.Shot, battle.Events[0].Kind);
            for (int i = 0; i < 4; i++)
                Assert.LessOrEqual(Distance(ships[i], x, y), ships[i].Speed / battle.TicksPerSecond);

            for (int tick = 1; tick < battle.TicksPerSecond; tick++) battle.Step();
            for (int i = 0; i < 4; i++)
                for (int j = i + 1; j < 4; j++)
                    Assert.Greater(Distance(ships[i], ships[j].X, ships[j].Y), 4 * Fixed.One);
        }

        [Test]
        public void DestroyedShipDoesNotPushItsNeighbour()
        {
            var battle = SwarmAgainstOne(2);
            var a = battle.Ships[0];
            battle.Ships[1].X = a.X;
            battle.Ships[1].Health = 0;
            int x = a.X, y = a.Y;
            battle.Step();
            Assert.AreEqual(x, a.X);
            Assert.AreEqual(y + a.Speed / battle.TicksPerSecond, a.Y);
        }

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
