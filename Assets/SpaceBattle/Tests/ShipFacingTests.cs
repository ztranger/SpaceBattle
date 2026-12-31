using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using SpaceBattle.Core.Combat;
using SpaceBattle.Core.Model;
using SpaceBattle.Core.Numerics;
using SpaceBattle.Core.Ships;
using SpaceBattle.Game;
using SpaceBattle.Game.UI;
using SpaceBattle.Game.View;

namespace SpaceBattle.Tests
{
    public class ShipFacingTests
    {
        GameContent content;
        BattleSimulator battle;
        BattleView view;
        Image[] ships;

        [SetUp]
        public void SetUp()
        {
            content = GameContent.Load();
            var loadout = new Loadout(new[] { 1 }, new int[0]);
            var fleet = new Fleet(loadout, content.Catalog, 12);
            fleet.AddUnits(1, 1);
            battle = new BattleSimulator(fleet, fleet, content.Catalog, 20, 22, 0, 0, 0, 0);
        }

        [TearDown]
        public void TearDown()
        {
            if (view != null) Object.DestroyImmediate(view.gameObject);
        }

        void Show(bool wide)
        {
            if (view != null) Object.DestroyImmediate(view.gameObject);
            view = UiFactory.Graphic<BattleView>("Battle", null, 0, 0, wide ? 1848 : 1008, wide ? 960 : 1480);
            view.Show(battle, content.Looks, wide);
            ships = view.GetComponentsInChildren<Image>();
        }

        Vector2 Forward(int i) => ships[i].rectTransform.localRotation * Vector3.up;
        Vector2 Position(int i) => ships[i].rectTransform.localPosition;

        [TestCase(false)]
        [TestCase(true)]
        public void BothFleetsTurnGraduallyAlongTheirProjectedMovement(bool wide)
        {
            battle.Ships[1].X += 40 * Fixed.One;
            Show(wide);
            var origin = Position(0);
            var initial = Forward(0);
            battle.Step();
            view.OnTick();
            view.Advance(0.01f, 0.2f);
            var course = Position(0) - origin;
            Assert.That(Vector2.Angle(initial, Forward(0)), Is.InRange(0.1f, 10f));
            Assert.Less(Vector2.Angle(Forward(0), course), Vector2.Angle(initial, course));

            view.Advance(0.25f, 1f);
            Assert.Less(Vector2.Angle(Forward(0), course), 0.1f);
            Assert.Less(Vector2.Angle(Forward(1), -course), 0.1f);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ShipsKeepAimingWhileMakingRoomToFire(bool wide)
        {
            var ally = battle.Ships[0];
            battle.Ships[1].Y = ally.Y + 12 * Fixed.One;
            battle.Ships.Add(new ShipInstance(ShipStats.FromArchetype(content.Db.GetById(1), 1, 0, 0, 0),
                true, 0, ally.X, ally.Y));
            Show(wide);
            battle.Step();
            view.OnTick();
            view.Advance(0.25f, 1f);
            Assert.Greater(Vector2.Distance(Position(0), Position(2)), 1f);
            Assert.Less(Vector2.Angle(Forward(0), Position(1) - Position(0)), 0.1f);
            Assert.Less(Vector2.Angle(Forward(2), Position(1) - Position(2)), 0.1f);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void StationaryShipAimsAtItsShotThenRetargetsDuringReload(bool wide)
        {
            var ally = battle.Ships[0];
            var enemy = battle.Ships[1];
            enemy.X = ally.X + 12 * Fixed.One;
            enemy.Y = ally.Y + 6 * Fixed.One;
            var reserve = new ShipInstance(ShipStats.FromArchetype(content.Db.GetById(1), 1, 0, 0, 0),
                false, 0, ally.X - 14 * Fixed.One, enemy.Y);
            battle.Ships.Add(reserve);
            Show(wide);
            var origin = Position(0);

            battle.Step();
            view.OnTick();
            view.Advance(0.25f, 1f);
            Assert.AreEqual(BattleEventKind.Shot, battle.Events[0].Kind);
            Assert.AreEqual(1, battle.Events[0].Target);
            Assert.AreEqual(origin, Position(0));
            Assert.Less(Vector2.Angle(Forward(0), Position(1) - origin), 0.1f);

            enemy.Health = 0;
            battle.Step();
            view.OnTick();
            view.Advance(0.4f, 1f);
            Assert.Greater(ally.Cooldown, 0);
            Assert.AreEqual(origin, Position(0));
            Assert.Less(Vector2.Angle(Forward(0), Position(2) - origin), 0.1f);

            Show(!wide);
            Assert.Less(Vector2.Angle(Forward(0), Position(2) - Position(0)), 0.1f);
        }

        [Test]
        public void HeavyShipTurnsSlowerThanADrone()
        {
            Assert.Less(TurnToAStrayTarget(11, 0.1f), TurnToAStrayTarget(0, 0.1f) / 3f);
        }

        [Test]
        public void SlowShipFacesItsNextTargetByTheTimeItFires()
        {
            TurnToAStrayTarget(8, 0f); // needs 2 s for half a turn and reloads in 1.3 s
            int frames = 0;
            do
            {
                for (int i = 1; i <= 3; i++) view.Advance(1f / 60f, i / 3f);
                battle.Step();
                Assert.Less(frames++, 100);
                if (battle.Events.Count == 0) view.OnTick();
            }
            while (battle.Events.Count == 0);
            Assert.Less(Vector2.Angle(Forward(0), Position(2) - Position(0)), 0.5f);
        }

        /// <summary>The first target dies and the next one is right behind the ship. Returns the turn made in the given time.</summary>
        float TurnToAStrayTarget(int shipId, float seconds)
        {
            var stats = ShipStats.FromArchetype(content.Db.GetById(shipId), 1, 0, 0, 0);
            battle.Ships.Clear();
            var ship = new ShipInstance(stats, true, 0, 50 * Fixed.One, 50 * Fixed.One);
            battle.Ships.Add(ship);
            battle.Ships.Add(new ShipInstance(stats, false, 1000, ship.X, ship.Y + 11 * Fixed.One));
            battle.Ships.Add(new ShipInstance(stats, false, 1000, ship.X + Fixed.One, ship.Y - 12 * Fixed.One));
            Show(false);
            battle.Step(); // fires and starts to reload
            view.OnTick();
            battle.Ships[1].Health = 0;
            battle.Step();
            view.OnTick();
            Assert.AreEqual(2, ship.TargetIndex);
            var before = Forward(0);
            view.Advance(seconds, 0f);
            return Vector2.Angle(before, Forward(0));
        }
    }
}
