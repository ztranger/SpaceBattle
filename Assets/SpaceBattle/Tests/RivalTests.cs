using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using SpaceBattle.Core.AI;
using SpaceBattle.Core.Draft;
using SpaceBattle.Core.Match;
using SpaceBattle.Core.Model;
using SpaceBattle.Core.Rng;
using SpaceBattle.Core.Ships;
using SpaceBattle.Data;
using SpaceBattle.Meta;

namespace SpaceBattle.Tests
{
    public class RivalTests
    {
        static readonly RivalStep[] Curve =
        {
            new RivalStep { minTrophies = 0, shipLevel = 1, mistakePercent = 50, decks = new[] { new RivalDeck(0, 1, 2), new RivalDeck(1, 2, 3) } },
            new RivalStep { minTrophies = 100, shipLevel = 3, commanderPercent = 8, decks = new[] { new RivalDeck(0, 1, 2, 3) } }
        };

        [Test]
        public void SameInputsGiveSameRival()
        {
            var catalog = TestContent.Catalog();
            for (int seed = 0; seed < 20; seed++)
                CollectionAssert.AreEqual(
                    RivalFactory.Create(seed, 0, catalog, Curve).Loadout.ShipIds,
                    RivalFactory.Create(seed, 0, catalog, Curve).Loadout.ShipIds);
        }

        [Test]
        public void SeedVariesTheDeck()
        {
            var catalog = TestContent.Catalog();
            var firstShips = Enumerable.Range(0, 50).Select(s => RivalFactory.Create(s, 0, catalog, Curve).Loadout.ShipIds[0]);
            Assert.AreEqual(2, firstShips.Distinct().Count());
        }

        [TestCase(-5, 1)]
        [TestCase(99, 1)]
        [TestCase(100, 3)]
        [TestCase(5000, 3)]
        public void StepChangesExactlyAtItsThreshold(int trophies, int expectedLevel)
        {
            var rival = RivalFactory.Create(1, trophies, TestContent.Catalog(), Curve);
            Assert.AreEqual(expectedLevel, rival.Loadout.LevelOf(0));
            Assert.AreEqual(expectedLevel == 3 ? 8 : 0, rival.CommanderPercent);
            Assert.AreEqual(expectedLevel == 3 ? 0 : 50, rival.MistakePercent);
        }

        [Test]
        public void BrokenCurveStillGivesAnOpponent()
        {
            var catalog = TestContent.Catalog();
            var broken = new[] { new RivalStep { decks = new[] { new RivalDeck(0, 99), new RivalDeck(), null } } };
            foreach (var curve in new[] { null, new RivalStep[0], broken })
                CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, RivalFactory.Create(1, 0, catalog, curve).Loadout.ShipIds);
        }

        // Two equal ships, so only the matchup can decide.
        static int PickAgainst(ShipRole enemyRole)
        {
            var roles = new[] { ShipRole.Swarm, ShipRole.Lance, enemyRole };
            var catalog = new ShipCatalog(roles.Select((r, i) => (IShipArchetype)new TestArchetype { Id = i, Role = r }).ToList());
            var levels = new[] { 1, 1, 1 };
            var own = new Fleet(new Loadout(new[] { 0, 1 }, levels), catalog, 12);
            var enemy = new Fleet(new Loadout(new[] { 2 }, levels), catalog, 12);
            enemy.AddUnits(2, 6);
            var offers = new[] { new DraftOffer(0, DraftOption.Reinforce, 1), new DraftOffer(1, DraftOption.Reinforce, 1) };
            return DraftAi.ChooseOffer(offers, own, enemy, catalog, new MatchConfig(), new DeterministicRandom(3));
        }

        [Test]
        public void AiPicksTheCounter()
        {
            Assert.AreEqual(0, PickAgainst(ShipRole.Lance), "Swarm beats Lance.");
            Assert.AreEqual(1, PickAgainst(ShipRole.Bulwark), "Lance beats Bulwark, Bulwark beats Swarm.");
        }

        [Test]
        public void MistakesMakeTheBotWeaker()
        {
            Assert.Greater(PlayerWins(100), PlayerWins(0) + 20);
        }

        static int PlayerWins(int rivalMistakePercent)
        {
            var catalog = TestContent.Catalog();
            var cfg = new MatchConfig { RivalMistakePercent = rivalMistakePercent };
            int wins = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                var match = new MatchController(seed, TestContent.Loadout(), TestContent.Loadout(), catalog, cfg);
                var rng = new DeterministicRandom(seed + 1000);
                while (match.Phase != MatchPhase.Finished)
                {
                    if (match.Phase == MatchPhase.Draft) match.Pick(DraftAi.ChooseOffer(match.Offers, match.Player, match.Rival, catalog, cfg, rng));
                    else if (match.Phase == MatchPhase.Battle) match.ResolveBattle();
                    else match.NextRound();
                }
                if (match.Outcome > 0) wins++;
            }
            return wins;
        }

        /// <summary>Guards the shipped BalanceConfig asset against curve typos.</summary>
        [Test]
        public void ShippedCurveIsFair()
        {
            var balance = Resources.Load<BalanceConfig>("BalanceConfig");
            var db = Resources.Load<ShipDatabase>("ShipDatabase");
            int maxCommander = CommanderPath.BonusPercent(balance.maxCommanderLevel, balance);

            float power = 0f;
            Assert.IsNotEmpty(balance.rivalCurve);
            Assert.AreEqual(0, balance.rivalCurve[0].minTrophies);
            Assert.LessOrEqual(balance.upgradeRollPercent + balance.doubleRollPercent, 100);
            for (int i = 0; i < balance.rivalCurve.Length; i++)
            {
                var step = balance.rivalCurve[i];
                string at = $"step {i} ({step.minTrophies} trophies)";
                if (i > 0) Assert.Greater(step.minTrophies, balance.rivalCurve[i - 1].minTrophies, at);
                Assert.That(step.shipLevel, Is.InRange(1, balance.maxShipLevel), at);
                Assert.That(step.commanderPercent, Is.InRange(0, maxCommander), at);
                Assert.That(step.mistakePercent, Is.InRange(0, 100), at);
                float last = power;
                power = (100 + balance.perLevelPercent * (step.shipLevel - 1)) * (100 + step.commanderPercent);
                Assert.GreaterOrEqual(power, last, $"{at}: more trophies must not bring a weaker rival");
                Assert.IsNotEmpty(step.decks, at);
                foreach (var deck in step.decks)
                {
                    Assert.AreEqual(4, deck.shipIds.Distinct().Count(), at);
                    Assert.AreEqual(4, deck.shipIds.Length, at);
                    foreach (int id in deck.shipIds)
                    {
                        Assert.IsNotNull(db.GetById(id), $"{at}: ship {id}");
                        Assert.LessOrEqual(db.GetById(id).UnlockTrophies, step.minTrophies, $"{at}: ship {id} is still locked for the player");
                    }
                }
            }
        }
    }
}
