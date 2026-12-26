using NUnit.Framework;
using UnityEngine;
using SpaceBattle.Data;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Tests
{
    public class LeagueTests
    {
        const int LeagueCount = 6;

        BalanceConfig balance;

        [SetUp]
        public void SetUp() => balance = ScriptableObject.CreateInstance<BalanceConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(balance);

        [TestCase(-5, 0)]
        [TestCase(0, 0)]
        [TestCase(199, 0)]
        [TestCase(200, 1)]
        [TestCase(1999, 4)]
        [TestCase(2000, 5)]
        [TestCase(int.MaxValue, 5)]
        public void TierChangesExactlyAtItsThreshold(int trophies, int expectedTier)
        {
            Assert.AreEqual(expectedTier, League.Tier(trophies, balance));
        }

        [Test]
        public void BrokenThresholdsStayWithinTheLeagues()
        {
            foreach (var thresholds in new[] { null, new int[0] })
            {
                balance.leagueTrophies = thresholds;
                Assert.AreEqual(0, League.Tier(5000, balance));
                Assert.IsNotEmpty(League.Name(5000, balance));
            }

            balance.leagueTrophies = new[] { 0, 1, 2, 3, 4, 5, 6, 7 };
            Assert.AreEqual(LeagueCount - 1, League.Tier(5000, balance));
            Assert.IsNotEmpty(League.Name(5000, balance));
        }

        /// <summary>Guards the shipped BalanceConfig asset: one threshold and one arena per league.</summary>
        [Test]
        public void ShippedThresholdsMatchTheLeagues()
        {
            var thresholds = Resources.Load<BalanceConfig>("BalanceConfig").leagueTrophies;
            Assert.AreEqual(LeagueCount, thresholds.Length);
            Assert.AreEqual(Arenas.ByTier.Length, thresholds.Length);
            Assert.AreEqual(0, thresholds[0]);
            for (int i = 1; i < thresholds.Length; i++)
                Assert.Greater(thresholds[i], thresholds[i - 1], $"league {i}");
        }
    }
}
