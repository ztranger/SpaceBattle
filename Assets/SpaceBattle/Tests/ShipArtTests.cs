using System.Linq;
using NUnit.Framework;
using UnityEngine;
using SpaceBattle.Data;

namespace SpaceBattle.Tests
{
    /// <summary>Guards the shipped content: a ship without art would show up as a white square.</summary>
    public class ShipArtTests
    {
        [Test]
        public void EveryShippedShipHasItsOwnSprite()
        {
            var ships = Resources.Load<ShipDatabase>("ShipDatabase").Ships;
            foreach (var ship in ships)
            {
                Assert.IsTrue(ship.Look.sprite != null, $"{ship.name} has no sprite");
                Assert.Greater(ship.Look.battleSize, 0f, ship.name);
            }
            Assert.AreEqual(ships.Count, ships.Select(s => s.Look.sprite).Distinct().Count());
        }

        [Test]
        public void ShipShaderIsAvailable()
        {
            var shader = Resources.Load<Shader>("ShipSprite");
            Assert.IsTrue(shader != null && shader.isSupported);
        }
    }
}
