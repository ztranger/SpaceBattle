using System.Linq;
using NUnit.Framework;
using SpaceBattle.Core.Combat;
using SpaceBattle.Core.Model;

namespace SpaceBattle.Tests
{
    public class BattleEventTests
    {
        static BattleSimulator Battle()
        {
            var catalog = TestContent.Catalog();
            var a = new Fleet(TestContent.Loadout(), catalog.Capacity, 12);
            var b = new Fleet(TestContent.Loadout(), catalog.Capacity, 12);
            a.AddUnits(0, 6);
            a.AddUnits(3, 2);
            b.AddUnits(1, 4);
            b.AddUnits(2, 2);
            return new BattleSimulator(a, b, catalog, 20, 22, 15, 0, 0, 50);
        }

        [Test]
        public void EventsExplainEveryHealthChange()
        {
            var battle = Battle();
            bool over = false;
            while (!over)
            {
                var before = battle.Ships.Select(s => s.Health).ToArray();
                over = battle.Step();

                var damage = new int[before.Length];
                foreach (var e in battle.Events.Where(e => e.Kind == BattleEventKind.Shot))
                {
                    Assert.AreNotEqual(battle.Ships[e.Ship].Ally, battle.Ships[e.Target].Ally, "Ships only shoot enemies");
                    damage[e.Target] += e.Damage;
                }
                for (int i = 0; i < before.Length; i++)
                    Assert.AreEqual(System.Math.Max(0, before[i] - damage[i]), battle.Ships[i].Health);

                CollectionAssert.AreEquivalent(
                    Enumerable.Range(0, before.Length).Where(i => before[i] > 0 && !battle.Ships[i].Alive),
                    battle.Events.Where(e => e.Kind == BattleEventKind.Destroyed).Select(e => e.Ship),
                    "Each death is reported on the tick it happens, once");
            }
        }
    }
}
