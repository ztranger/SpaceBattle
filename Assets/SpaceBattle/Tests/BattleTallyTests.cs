using System.Linq;
using NUnit.Framework;
using SpaceBattle.Core.Combat;
using SpaceBattle.Core.Model;

namespace SpaceBattle.Tests
{
    public class BattleTallyTests
    {
        static BattleSimulator Battle(int seed)
        {
            var catalog = TestContent.Catalog();
            var a = new Fleet(TestContent.Loadout(), catalog, 12);
            var b = new Fleet(TestContent.Loadout(), catalog, 12);
            a.AddUnits(0, 6);
            a.AddUnits(3, 2 + seed);
            b.AddUnits(1, 4);
            b.AddUnits(2, 2);
            return new BattleSimulator(a, b, catalog, 20, 22, 15, 0, 0, 50);
        }

        [Test]
        public void EveryPointOfDamageAndEveryLossIsCountedOnceAcrossBattles()
        {
            var tally = new BattleTally(TestContent.Catalog().Capacity);
            int damage = 0, kills = 0, losses = 0;
            for (int round = 0; round < 3; round++)
            {
                var battle = Battle(round);
                bool over = false;
                while (!over)
                {
                    over = battle.Step();
                    tally.Count(battle);
                }
                damage += battle.Ships.Where(s => !s.Ally).Sum(s => s.MaxHealth - s.Health);
                kills += battle.Ships.Count(s => !s.Ally && !s.Alive);
                losses += battle.Ships.Count(s => s.Ally && !s.Alive);
            }

            Assert.Greater(kills, 0);
            Assert.Greater(losses, 0);
            Assert.AreEqual(damage, tally.Damage.Sum());
            Assert.AreEqual(kills, tally.Kills.Sum());
            Assert.AreEqual(losses, tally.Losses.Sum());
            Assert.AreEqual(0, tally.Damage[1] + tally.Damage[2] + tally.Losses[1] + tally.Losses[2], "The enemy's ships are not the player's");
        }
    }
}
