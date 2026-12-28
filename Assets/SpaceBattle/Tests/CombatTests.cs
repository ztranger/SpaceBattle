using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpaceBattle.Core.Combat;
using SpaceBattle.Core.Model;
using SpaceBattle.Core.Ships;

namespace SpaceBattle.Tests
{
    public class CombatTests
    {
        [Test]
        public void CounterTrianglesAreConsistent()
        {
            foreach (ShipRole r in Enum.GetValues(typeof(ShipRole)))
            {
                Assert.AreEqual(r, RoleCounters.Predator(RoleCounters.Prey(r)), "Prey/Predator must be inverse for " + r);
                Assert.IsTrue(RoleCounters.Beats(r, RoleCounters.Prey(r)));
                Assert.IsFalse(RoleCounters.Beats(r, r), "A role never counters itself.");
            }
        }

        [Test]
        public void UpgradeAndCommanderAreWorthTheSameShareAtAnyLevel()
        {
            var ship = new TestArchetype { BaseHealth = 1000, BaseDamage = 200 };
            foreach (int level in new[] { 1, 5, 15 })
            {
                int health = ShipStats.FromArchetype(ship, level, 0, 15, 0).Health;
                Assert.AreEqual(1000 + 150 * (level - 1), health);
                Assert.AreEqual(health * 1.3, ShipStats.FromArchetype(ship, level, 2, 15, 0).Health, 1.0);
                Assert.AreEqual(health * 1.28, ShipStats.FromArchetype(ship, level, 0, 15, 28).Health, 1.0);
            }
        }

        [Test]
        public void CounterBonusIncreasesEffectiveDamage()
        {
            // Swarm beats Lance. Equal stats, long range so both fire from the start.
            int withCounter = AllyHealthAfter(50);
            int noCounter = AllyHealthAfter(0);
            Assert.Greater(withCounter, noCounter,
                "The countering fleet should end with more health when the counter bonus is on.");
        }

        static int AllyHealthAfter(int counterBonus)
        {
            var catalog = EqualCatalog();
            var ally = OneUnit(catalog, 0);  // Swarm
            var enemy = OneUnit(catalog, 1); // Lance
            var battle = new BattleSimulator(ally, enemy, catalog, 20, 30, 0, 0, 0, counterBonus);
            battle.Resolve();
            return battle.Health(true);
        }

        static ShipCatalog EqualCatalog()
        {
            var list = new List<IShipArchetype>
            {
                new TestArchetype { Id = 0, Role = ShipRole.Swarm, SquadSize = 1, BaseHealth = 100, BaseDamage = 20, ReloadTicks = 10, Range = 500, Speed = 1 },
                new TestArchetype { Id = 1, Role = ShipRole.Lance, SquadSize = 1, BaseHealth = 100, BaseDamage = 20, ReloadTicks = 10, Range = 500, Speed = 1 }
            };
            return new ShipCatalog(list);
        }

        static Fleet OneUnit(ShipCatalog catalog, int id)
        {
            var fleet = new Fleet(new Loadout(new[] { id }, new[] { 1, 1 }), catalog, 12);
            fleet.AddUnits(id, 1);
            return fleet;
        }
    }
}
