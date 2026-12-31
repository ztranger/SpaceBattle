using NUnit.Framework;
using UnityEngine;
using SpaceBattle.Core.Combat;
using SpaceBattle.Core.Model;
using SpaceBattle.Core.Numerics;
using SpaceBattle.Game;
using SpaceBattle.Game.UI;
using SpaceBattle.Game.View;

namespace SpaceBattle.PlayTests
{
    public class BattleEffectsTests
    {
        const int BarVertices = 12; // two lines of two triangles

        GameObject root;
        BattleSimulator battle;
        BattleView view;

        [SetUp]
        public void SetUp()
        {
            var content = GameContent.Load();
            var fleet = new Fleet(new Loadout(new[] { 1 }, new int[0]), content.Catalog, 12);
            fleet.AddUnits(1, 1);
            battle = new BattleSimulator(fleet, fleet, content.Catalog, 20, 22, 0, 0, 0, 0);
            battle.Ships[1].Y = battle.Ships[0].Y + 12 * Fixed.One;
            root = new GameObject("Effects test", typeof(Canvas));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            view = UiFactory.Graphic<BattleView>("Battle", root.transform, 0, 0, 1008, 1480);
            view.Show(battle, content.Looks, false);
        }

        [TearDown]
        public void TearDown() => Object.Destroy(root);

        static int Vertices(CanvasRenderer renderer)
        {
            var mesh = renderer.GetMesh();
            return mesh == null ? 0 : mesh.vertexCount;
        }

        void Frame(float seconds)
        {
            view.Advance(seconds, 1f);
            Canvas.ForceUpdateCanvases();
        }

        [Test]
        public void BothUpgradesPlayInOrderAndClearBeforeCombat([Values] bool wide)
        {
            var content = GameContent.Load();
            var fleet = new Fleet(new Loadout(new[] { 1 }, new int[0]), content.Catalog, 12);
            fleet.AddUnits(1, 1);
            BattleSimulator Lineup() => new BattleSimulator(fleet, fleet, content.Catalog, 20, 22, 15, 0, 0, 0);
            var arrival = new FleetArrival(Lineup()) { Drafting = false };
            fleet.Upgrade(1);
            battle = Lineup();
            arrival.Deploy(battle);
            view = UiFactory.Graphic<BattleView>("Upgrade", root.transform, 0, 0, wide ? 1848 : 1008, wide ? 960 : 1480);
            view.Show(battle, content.Looks, wide, fleetArrival: arrival);
            var bursts = view.transform.Find("Bursts").GetComponent<CanvasRenderer>();
            var bars = view.transform.Find("Health").GetComponent<CanvasRenderer>();
            var sprites = view.GetComponentsInChildren<UnityEngine.UI.Image>();

            void CheckPulse(int index)
            {
                Assert.AreSame(battle.Ships[index], arrival.Upgrading);
                Assert.Greater(Vertices(bursts), 0);
                Assert.Less(Vector3.Distance(bursts.GetMesh().bounds.center, sprites[index].transform.localPosition), .1f);
            }

            arrival.Advance(.3f);
            Frame(.3f);
            CheckPulse(0);
            int withArrows = Vertices(bars);
            arrival.Advance(.8f);
            Frame(.8f);
            CheckPulse(1);
            Assert.AreEqual(withArrows, Vertices(bars));
            arrival.Advance(.6f);
            Frame(.6f);
            Assert.IsTrue(arrival.Done);
            Assert.IsNull(arrival.Upgrading);
            Assert.Zero(Vertices(bursts));
            Assert.Less(Vertices(bars), withArrows);
            Assert.Zero(battle.Ticks);
        }

        [Test]
        public void HullLightsPulseWithoutAdvancingCombatAndGoDarkOnDeath()
        {
            var lights = view.transform.Find("HullLights").GetComponent<CanvasRenderer>();
            Frame(.02f);
            Assert.Greater(Vertices(lights), 0);
            var before = lights.GetMesh().colors32;
            Frame(.13f);
            CollectionAssert.AreNotEqual(before, lights.GetMesh().colors32);
            Assert.AreEqual(0, battle.Ticks);
            foreach (var ship in battle.Ships) ship.Health = 0;
            Frame(.02f);
            Assert.AreEqual(0, Vertices(lights));
        }

        [Test]
        public void RollFollowsTurnAndLevelsOffWithoutDeflectingAim()
        {
            var sprite = view.GetComponentsInChildren<UnityEngine.UI.Image>()[0].rectTransform;
            battle.Ships[0].X += Fixed.One;
            view.OnTick();
            Frame(.09f);
            Assert.Greater(Mathf.Abs((sprite.localRotation * Vector3.right).z), .1f);
            Assert.AreEqual(0f, (sprite.localRotation * Vector3.up).z, .001f);
            Frame(.12f);
            Frame(.7f);
            Assert.Less(Mathf.Abs((sprite.localRotation * Vector3.right).z), .001f);
            Assert.Less(Vector3.Angle(sprite.localRotation * Vector3.up, Vector3.right), .1f);
        }

        [Test]
        public void LowHealthLeavesSmokeThatOutlivesTheShipAndThenClears()
        {
            var smoke = view.transform.Find("Smoke").GetComponent<CanvasRenderer>();
            var ship = battle.Ships[0];
            ship.Health = ship.MaxHealth / 2;
            Frame(.1f);
            Assert.AreEqual(0, Vertices(smoke));
            ship.Health = ship.MaxHealth / 4;
            Frame(.1f);
            Frame(.1f);
            Assert.Greater(Vertices(smoke), 0);
            ship.Health = 0;
            Frame(.1f);
            Assert.Greater(Vertices(smoke), 0);
            Frame(.7f);
            Assert.AreEqual(0, Vertices(smoke));
        }

        [Test]
        public void ShieldRipplesStartAtContactAndFollowTheTarget()
        {
            var layer = view.transform.Find("Shields").GetComponent<CanvasRenderer>();
            var bars = view.transform.Find("Health").GetComponent<CanvasRenderer>();
            Frame(.01f);
            Assert.IsTrue(layer.GetMaterial().shader.isSupported);
            Assert.Zero(Vertices(bars));
            Assert.Zero(Vertices(layer));
            int hp = battle.Ships[0].Health;
            battle.Step();
            view.OnTick();
            Frame(.01f);
            Assert.Zero(Vertices(layer));
            Frame(.11f);
            Assert.AreEqual(8, Vertices(layer));
            Assert.AreEqual(2 * BarVertices, Vertices(bars)); // both were hit; a shield throws no chips
            Assert.AreEqual(hp - battle.Ships[1].Damage, battle.Ships[0].Health);
            var mesh = layer.GetMesh();
            var points = mesh.vertices;
            Assert.Greater(points[2].y, points[0].y);
            Assert.Less(points[6].y, points[4].y);
            byte energy = mesh.colors32[0].a;
            battle.Ships[0].X += Fixed.One;
            battle.Step();
            view.OnTick();
            Frame(.13f);
            Assert.Greater(layer.GetMesh().vertices[0].x, points[0].x);
            Assert.Less(layer.GetMesh().colors32[0].a, energy);
            Frame(.5f);
            Assert.Zero(Vertices(layer));
        }

        [Test]
        public void OnlyDamagedLivingShipsHaveAHealthBar()
        {
            var bars = view.transform.Find("Health").GetComponent<CanvasRenderer>();
            Frame(.01f);
            Assert.Zero(Vertices(bars));
            battle.Ships[0].Health--;
            Frame(.01f);
            Assert.AreEqual(BarVertices, Vertices(bars));
            battle.Ships[0].Health = 0;
            Frame(.01f);
            Assert.Zero(Vertices(bars));
        }

        [Test]
        public void CrossfireMakesTwoWavesOnOneFieldInLandscape()
        {
            var content = GameContent.Load();
            Fleet Team(int count)
            {
                var team = new Fleet(new Loadout(new[] { 1 }, new int[0]), content.Catalog, 12);
                team.AddUnits(1, count);
                return team;
            }
            battle = new BattleSimulator(Team(1), Team(2), content.Catalog, 20, 22, 0, 0, 0, 0);
            var target = battle.Ships[0];
            target.Cooldown = 10;
            target.Health = target.MaxHealth * 3 / 4;
            for (int i = 1; i <= 2; i++)
            {
                var attacker = battle.Ships[i];
                attacker.X = target.X + (i == 1 ? 10 : -10) * Fixed.One;
                attacker.Y = target.Y + 6 * Fixed.One;
                attacker.Cooldown = 0;
            }
            view = UiFactory.Graphic<BattleView>("Crossfire", root.transform, 0, 0, 1848, 960);
            view.Show(battle, content.Looks, true);
            var layer = view.transform.Find("Shields").GetComponent<CanvasRenderer>();
            battle.Step();
            view.OnTick();
            Frame(.01f);
            Frame(.12f);
            Assert.AreEqual(8, Vertices(layer));
            var flags = layer.GetMesh().colors32;
            Assert.AreEqual(255, flags[0].g);
            Assert.AreEqual(0, flags[0].b);
            Assert.AreEqual(255, flags[4].b);
            Frame(.8f);
            Assert.Zero(Vertices(layer));
        }

        [Test]
        public void ShieldBreaksOnceAndItsShardsOutliveTheShot()
        {
            var layer = view.transform.Find("Shields").GetComponent<CanvasRenderer>();
            var bursts = view.transform.Find("Bursts").GetComponent<CanvasRenderer>();
            foreach (var ship in battle.Ships) ship.Health = ship.MaxHealth * 6 / 10;
            battle.Step();
            view.OnTick();
            Frame(.01f);
            Frame(.15f);
            Assert.AreEqual(8, Vertices(layer));
            Assert.AreEqual(255, layer.GetMesh().colors32[0].g);
            Frame(.2f);
            Assert.Zero(Vertices(view.canvasRenderer));
            Assert.Greater(Vertices(bursts), 0);
            Frame(.4f);
            Assert.Zero(Vertices(bursts));
            Assert.Zero(Vertices(layer));
            foreach (var ship in battle.Ships) ship.Cooldown = 0;
            battle.Step();
            view.OnTick();
            Frame(.01f);
            Frame(.15f);
            Assert.Zero(Vertices(layer));
            Frame(.12f);
            Assert.Zero(Vertices(bursts));
        }

        [Test]
        public void HitsThrowArmorChipsThatFadeEvenWhenCombatStops()
        {
            foreach (var ship in battle.Ships) ship.Health = ship.MaxHealth / 2;
            view.OnTick();
            var bars = view.transform.Find("Health").GetComponent<CanvasRenderer>();
            Frame(.01f);
            int idle = Vertices(bars);
            battle.Step();
            view.OnTick();
            Frame(.01f);
            Frame(.08f);
            Assert.Greater(Vertices(bars), idle);
            Frame(.3f);
            Assert.AreEqual(idle, Vertices(bars));
        }

        [Test]
        public void ExhaustFollowsMotionThenReturnsToIdleWithoutAnotherTick()
        {
            var exhaust = view.transform.Find("Exhaust").GetComponent<CanvasRenderer>();
            Frame(.05f);
            int idle = Vertices(exhaust);
            Assert.Greater(idle, 0);
            for (int i = 0; i < 15; i++)
            {
                battle.Ships[0].Y += Fixed.One / 2;
                view.OnTick();
                Frame(.05f);
            }
            Assert.Greater(Vertices(exhaust), idle);
            Frame(.05f);
            Assert.Greater(Vertices(exhaust), idle);
            Frame(.7f);
            Assert.AreEqual(idle, Vertices(exhaust));
        }

        [Test]
        public void TrailExtendsBehindEachFleetAndDoesNotBridgeALongPause()
        {
            var exhaust = view.transform.Find("Exhaust").GetComponent<CanvasRenderer>();
            Frame(.05f);
            int idle = Vertices(exhaust);
            for (int i = 0; i < 12; i++)
            {
                battle.Ships[0].Y += Fixed.One / 2;
                battle.Ships[1].Y -= Fixed.One / 2;
                view.OnTick();
                Frame(.05f);
            }
            var bounds = exhaust.GetMesh().bounds;
            var ships = view.GetComponentsInChildren<UnityEngine.UI.Image>();
            Assert.Less(bounds.min.y, ships[0].transform.localPosition.y - 85f);
            Assert.Greater(bounds.max.y, ships[1].transform.localPosition.y + 85f);
            battle.Ships[0].Y += Fixed.One;
            view.OnTick();
            Frame(1f);
            Assert.AreEqual(idle, Vertices(exhaust));
        }

        [Test]
        public void DestroyedShipsLeaveOnlyAFadingWake()
        {
            var exhaust = view.transform.Find("Exhaust").GetComponent<CanvasRenderer>();
            for (int i = 0; i < 12; i++)
            {
                battle.Ships[0].X += Fixed.One / 2;
                view.OnTick();
                Frame(.05f);
            }
            int moving = Vertices(exhaust);
            foreach (var ship in battle.Ships) ship.Health = 0;
            Frame(.05f);
            Assert.That(Vertices(exhaust), Is.InRange(1, moving - 1));
            Frame(.7f);
            Assert.AreEqual(0, Vertices(exhaust));
        }

        [Test]
        public void ShotSurvivesSeveralTicksInOneFrameThenFadesWithoutAnotherTick()
        {
            Assert.IsTrue(view.material.shader.isSupported);
            for (int i = 0; i < 3; i++)
            {
                battle.Step();
                view.OnTick();
            }
            Assert.IsEmpty(battle.Events);
            Frame(0.15f);
            Assert.Greater(Vertices(view.canvasRenderer), 0);
            Frame(0.30f);
            Assert.AreEqual(0, Vertices(view.canvasRenderer));
        }

        [Test]
        public void SimultaneousFinalShotsAndExplosionsFinishBeforeResults()
        {
            foreach (var ship in battle.Ships) ship.Health = 1;
            Assert.IsTrue(battle.Step());
            view.OnTick();
            Frame(0.016f);
            Assert.Greater(Vertices(view.canvasRenderer), 0);
            var bursts = view.transform.Find("Bursts").GetComponent<CanvasRenderer>();
            Frame(0.30f);
            Assert.AreEqual(0, Vertices(view.canvasRenderer));
            Assert.Greater(Vertices(bursts), 0);
            Frame(0.46f);
            Assert.AreEqual(0, Vertices(bursts));
        }
    }
}
