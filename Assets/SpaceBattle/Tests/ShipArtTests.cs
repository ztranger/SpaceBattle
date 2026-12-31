using System.Linq;
using NUnit.Framework;
using UnityEngine;
using SpaceBattle.Data;
using SpaceBattle.Game;
using SpaceBattle.Meta;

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
                Assert.Greater(ship.Look.turnSpeed, 0f, ship.name);
            }
            Assert.AreEqual(ships.Count, ships.Select(s => s.Look.sprite).Distinct().Count());
        }

        [Test]
        public void StylesCoverTheRosterAndPreserveTheOriginalDefinitions()
        {
            var content = GameContent.Load();
            var original = content.Looks.ToArray();
            var sprites = original.Select(look => look.sprite).ToHashSet();
            foreach (var style in new[] { ShipArtStyle.Cartoon, ShipArtStyle.Realistic })
            {
                content.SetShipArtStyle(style);
                foreach (var ship in content.Db.Ships)
                {
                    var look = content.Looks[ship.Id];
                    Assert.IsTrue(look.sprite != null && sprites.Add(look.sprite), $"{style}: missing or duplicate {ship.name}");
                    Assert.AreEqual(original[ship.Id].sprite.name, look.sprite.name);
                    Assert.AreEqual(original[ship.Id].battleSize, look.battleSize);
                    Assert.AreEqual(original[ship.Id].turnSpeed, look.turnSpeed);
                    Assert.AreEqual(original[ship.Id].color, look.color);
                    Assert.AreSame(original[ship.Id].sprite, ship.Look.sprite);
                }
            }
            content.SetShipArtStyle(ShipArtStyle.Classic);
            CollectionAssert.AreEqual(original, content.Looks);
        }

        [Test]
        public void ShipShaderIsAvailable()
        {
            var shader = Resources.Load<Shader>("ShipSprite");
            Assert.IsTrue(shader != null && shader.isSupported);
        }
    }
}
