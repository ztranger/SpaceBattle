using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using SpaceBattle.Core.Ships;
using SpaceBattle.Data;
using SpaceBattle.EditorTools;

namespace SpaceBattle.Tests
{
    /// <summary>Runs the generator in a temporary folder; real content is never touched.</summary>
    public class ContentGeneratorTests
    {
        string dir;

        [SetUp]
        public void SetUp()
        {
            dir = AssetDatabase.GenerateUniqueAssetPath("Assets/__ContentGeneratorTests");
            ContentGenerator.GenerateInto(dir, false);
        }

        [TearDown]
        public void TearDown() => AssetDatabase.DeleteAsset(dir);

        ShipDatabase Db => AssetDatabase.LoadAssetAtPath<ShipDatabase>(dir + "/ShipDatabase.asset");

        static void SetHealth(ShipDefinition ship, int health)
            => ship.EditorInit(ship.Id, ship.DisplayName, ship.Role, ship.SquadSize, health, ship.BaseDamage,
                ship.ReloadTicks, ship.Range, ship.Speed, ship.UnlockTrophies, ship.Description);

        [Test]
        public void CreatesFullRosterWithContiguousIds()
        {
            CollectionAssert.AreEqual(Enumerable.Range(0, 12), Db.Ships.Select(s => s.Id));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<BalanceConfig>(dir + "/BalanceConfig.asset"));
        }

        [Test]
        public void SecondRunKeepsInspectorEdits()
        {
            SetHealth(Db.GetById(0), 777);
            Assert.AreEqual(0, ContentGenerator.GenerateInto(dir, false));
            Assert.AreEqual(777, Db.GetById(0).BaseHealth);
        }

        [Test]
        public void MissingShipIsRecreated()
        {
            SetHealth(Db.GetById(0), 777);
            AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(Db.GetById(3)));
            Assert.AreEqual(1, ContentGenerator.GenerateInto(dir, false));
            Assert.AreEqual(12, Db.Count);
            Assert.IsNotNull(Db.GetById(3));
            Assert.AreEqual(777, Db.GetById(0).BaseHealth);
        }

        [Test]
        public void ResetRestoresDefaultsButKeepsCustomShips()
        {
            var custom = ScriptableObject.CreateInstance<ShipDefinition>();
            custom.EditorInit(12, "Custom", ShipRole.Escort, 1, 555, 10, 15, 20f, 9f, 0, "");
            AssetDatabase.CreateAsset(custom, dir + "/Custom.asset");
            Db.EditorSetShips(new List<ShipDefinition>(Db.Ships) { custom });
            int original = Db.GetById(0).BaseHealth;
            SetHealth(Db.GetById(0), 777);

            ContentGenerator.GenerateInto(dir, true);

            Assert.AreEqual(original, Db.GetById(0).BaseHealth);
            Assert.AreEqual(13, Db.Count);
            Assert.AreEqual(555, Db.GetById(12).BaseHealth);
        }
    }
}
