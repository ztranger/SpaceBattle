using NUnit.Framework;
using UnityEngine;
using SpaceBattle.Core.Combat;
using SpaceBattle.Core.Model;
using SpaceBattle.Core.Numerics;
using SpaceBattle.Core.Ships;
using SpaceBattle.Game.View;

namespace SpaceBattle.Tests
{
    public class FleetArrivalTests
    {
        ShipCatalog catalog;
        Fleet player, rival;
        FleetArrival arrival;

        [SetUp]
        public void SetUp()
        {
            catalog = TestContent.Catalog();
            player = new Fleet(TestContent.Loadout(), catalog, 8);
            rival = new Fleet(TestContent.Loadout(), catalog, 8);
            player.AddUnits(1, 2);
            rival.AddUnits(0, 3);
            arrival = new FleetArrival(Lineup());
        }

        BattleSimulator Lineup() => new BattleSimulator(player, rival, catalog, 20, 22, 15, 0, 0, 0);

        Vector2 Place(int i)
        {
            var ship = arrival.Battle.Ships[i];
            return new Vector2(Fixed.ToFloat(ship.X), Fixed.ToFloat(ship.Y)) + arrival.Shift(i);
        }

        [Test]
        public void ThoseAlreadyThereStayInPlace()
        {
            Assert.IsTrue(arrival.Done);
            for (int i = 0; i < 5; i++) Assert.AreEqual(0f, arrival.Distance(i));
        }

        [Test]
        public void OnlyNewShipsFlyInAndTheOthersMakeRoomWithoutAJump()
        {
            Vector2 first = Place(0), second = Place(1);
            player.AddUnits(0, 3); // stands before the class that is already there
            arrival.Deploy(Lineup());

            for (int i = 0; i < arrival.Battle.Ships.Count; i++)
                Assert.AreEqual(i < 3 ? 1f : 0f, arrival.Distance(i), $"Ship {i}");
            Assert.Less(Vector2.Distance(first, Place(3)), .001f);
            Assert.Less(Vector2.Distance(second, Place(4)), .001f);

            // The next pick comes in mid-flight: everybody goes on from where they are.
            arrival.Advance(.3f);
            Assert.IsFalse(arrival.Done);
            float distance = arrival.Distance(0);
            Assert.That(distance, Is.InRange(.01f, .99f));
            Vector2 moving = Place(3);
            player.AddUnits(2, 1);
            arrival.Deploy(Lineup());
            Assert.AreEqual(distance, arrival.Distance(0));
            Assert.Less(Vector2.Distance(moving, Place(3)), .001f);
            Assert.AreEqual(1f, arrival.Distance(5));

            arrival.Advance(2f);
            Assert.IsTrue(arrival.Done);
            for (int i = 0; i < arrival.Battle.Ships.Count; i++)
            {
                Assert.AreEqual(0f, arrival.Distance(i));
                Assert.AreEqual(Vector2.zero, arrival.Shift(i));
            }
        }

        [Test]
        public void TheRivalIsShownAfterThePlayerAndOnlyThenThePlayerGoesOn()
        {
            player.AddUnits(2, 1);
            rival.AddUnits(1, 2);
            rival.Upgrade(0);
            arrival.Deploy(Lineup()); // 2 + 1 of the player, 3 + 2 of the rival
            Assert.Less(arrival.PlayerTurn, 0f);
            Assert.IsTrue(arrival.TookOff(2));
            Assert.IsFalse(arrival.TookOff(6));
            Assert.AreEqual(0f, arrival.Glow(3), "Its upgrade waits too");

            arrival.Paused = true;
            arrival.Advance(10f);
            Assert.IsFalse(arrival.TookOff(6));
            arrival.Paused = false;

            arrival.Advance(.7f);
            Assert.Less(arrival.Distance(2), .1f);
            Assert.AreEqual(1f, arrival.Distance(6));
            Assert.Less(arrival.PlayerTurn, 0f);
            arrival.Advance(.3f);
            Assert.IsTrue(arrival.TookOff(6));
            Assert.Greater(arrival.Glow(3), 0f);
            arrival.Advance(1f);
            Assert.GreaterOrEqual(arrival.PlayerTurn, 0f);
        }

        [Test]
        public void TheFirstShipsOfTheMatchFlyInToo()
        {
            arrival = new FleetArrival();
            player = new Fleet(TestContent.Loadout(), catalog, 8);
            arrival.Deploy(Lineup());
            for (int i = 0; i < 3; i++) Assert.AreEqual(1f, arrival.Distance(i));
            Assert.Less(arrival.PlayerTurn, 0f);
        }

        [Test]
        public void TheFleetsTakeTheRoomOfTheCardsBeforeTheBattle()
        {
            arrival.Advance(5f);
            Assert.IsTrue(arrival.Done);
            Assert.AreEqual(1f, arrival.HandRoom);
            arrival.Drafting = false;
            arrival.Deploy(Lineup()); // the last pick brought nobody
            arrival.Advance(.1f);
            Assert.That(arrival.HandRoom, Is.InRange(.01f, .99f));
            Assert.IsFalse(arrival.Done);
            arrival.Advance(5f);
            Assert.AreEqual(0f, arrival.HandRoom);
            Assert.IsTrue(arrival.Done);
        }

        [Test]
        public void AnUpgradeLightsUpItsClassOnly()
        {
            player.AddUnits(2, 1);
            arrival = new FleetArrival(Lineup());
            player.Upgrade(2);
            arrival.Deploy(Lineup());
            Assert.AreEqual(0f, arrival.Glow(0));
            Assert.AreEqual(1f, arrival.Glow(2));
            Assert.AreEqual(0f, arrival.Glow(3));
            Assert.AreEqual(0f, arrival.Distance(2));
            arrival.Advance(1f);
            Assert.IsTrue(arrival.Done);
        }
    }
}
