using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using SpaceBattle.Core.AI;
using SpaceBattle.Core.Combat;
using SpaceBattle.Core.Match;
using SpaceBattle.Core.Model;
using SpaceBattle.Core.Rng;
using SpaceBattle.Core.Ships;
using SpaceBattle.Data;

namespace SpaceBattle.Tests
{
    /// <summary>
    /// Guards the shipped ship stats. The "beats: ..." hint must be true: for the same
    /// number of draft picks, a ship has to win against the ship of the role it counters
    /// from the same generation (the n-th ship of one role against the n-th of the other).
    /// And no ship may be a waste of a deck slot, or a must-have.
    /// </summary>
    public class CounterBalanceTests
    {
        [Test]
        public void EveryShippedShipBeatsItsPrey()
        {
            var db = Resources.Load<ShipDatabase>("ShipDatabase");
            var balance = Resources.Load<BalanceConfig>("BalanceConfig");
            var catalog = db.BuildCatalog();

            var failures = new List<string>();
            int duels = 0;

            foreach (var ship in db.Ships)
            {
                int generation = db.Ships.Count(s => s.Role == ship.Role && s.Id < ship.Id);
                var prey = db.Ships.Where(s => s.Role == RoleCounters.Prey(ship.Role)).OrderBy(s => s.Id).ElementAtOrDefault(generation);
                if (prey == null) continue;

                for (int level = 1; level <= balance.maxShipLevel; level++)
                    for (int picks = 1; picks <= balance.picksPerRound; picks++)
                    {
                        // Both sides of the field, so that the formation favours nobody.
                        float margin = Margin(ship, prey, picks, level, catalog, balance) - Margin(prey, ship, picks, level, catalog, balance);
                        duels++;
                        if (margin <= 0f) failures.Add($"{ship.name} loses to {prey.name}: {picks} pick(s), level {level}");
                    }
            }

            Assert.Greater(duels, 0);
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        [Test]
        public void EveryLevelMakesEveryShipStronger()
        {
            var db = Resources.Load<ShipDatabase>("ShipDatabase");
            var balance = Resources.Load<BalanceConfig>("BalanceConfig");
            foreach (var ship in db.Ships)
                for (int level = 2; level <= balance.maxShipLevel; level++)
                {
                    var before = ShipStats.FromArchetype(ship, level - 1, 0, balance.perLevelPercent, 0);
                    var after = ShipStats.FromArchetype(ship, level, 0, balance.perLevelPercent, 0);
                    Assert.Greater(after.Health, before.Health, $"{ship.name}, level {level}");
                    Assert.Greater(after.Damage, before.Damage, $"{ship.name}, level {level}");
                }
        }

        [Test]
        public void EveryShipPullsItsWeight()
        {
            const int Matches = 2400;
            var db = Resources.Load<ShipDatabase>("ShipDatabase");
            var catalog = db.BuildCatalog();
            var config = Resources.Load<BalanceConfig>("BalanceConfig").ToMatchConfig();
            int[] all = db.Ships.Select(s => s.Id).ToArray();
            var levels = Enumerable.Repeat(1, catalog.Capacity).ToArray();
            int[] points = new int[catalog.Capacity], matches = new int[catalog.Capacity], picks = new int[catalog.Capacity];

            Parallel.For(0, Matches, seed =>
            {
                var rng = new DeterministicRandom(seed * 7 + 1000);
                int[] deck = RandomDeck(all, rng);
                var match = new MatchController(seed, new Loadout(deck, levels), new Loadout(RandomDeck(all, rng), levels), catalog, config);
                while (match.Phase != MatchPhase.Finished)
                {
                    while (match.Phase == MatchPhase.Draft)
                    {
                        int slot = DraftAi.ChooseOffer(match.Offers, match.Player, match.Rival, catalog, config, rng);
                        Interlocked.Increment(ref picks[match.Offers[slot].ShipId]);
                        match.Pick(slot);
                    }
                    match.ResolveBattle();
                    match.NextRound();
                }
                foreach (int id in deck)
                {
                    Interlocked.Increment(ref matches[id]);
                    Interlocked.Add(ref points[id], match.Outcome + 1);
                }
            });

            foreach (var ship in db.Ships)
            {
                Assert.That(50f * points[ship.Id] / matches[ship.Id], Is.InRange(38f, 60f), $"{ship.name}: win rate of random decks with it");
                Assert.Greater((float)picks[ship.Id] / matches[ship.Id], 1f, $"{ship.name}: the bot hardly ever drafts it");
            }
        }

        static int[] RandomDeck(int[] all, DeterministicRandom rng)
        {
            var ids = (int[])all.Clone();
            for (int i = 0; i < 4; i++)
            {
                int j = rng.NextInt(i, ids.Length);
                (ids[i], ids[j]) = (ids[j], ids[i]);
            }
            return ids.Take(4).ToArray();
        }

        /// <summary>Share of health the ally keeps minus the share the enemy keeps.</summary>
        static float Margin(ShipDefinition ally, ShipDefinition enemy, int picks, int level, ShipCatalog catalog, BalanceConfig balance)
        {
            var battle = new BattleSimulator(Squads(ally, picks, level, catalog, balance), Squads(enemy, picks, level, catalog, balance), catalog,
                balance.ticksPerSecond, balance.battleTimeoutSeconds, balance.perLevelPercent, 0, 0, balance.counterBonusPercent);
            float allyFull = battle.Health(true), enemyFull = battle.Health(false);
            battle.Resolve();
            return battle.Health(true) / allyFull - battle.Health(false) / enemyFull;
        }

        static Fleet Squads(ShipDefinition ship, int picks, int level, ShipCatalog catalog, BalanceConfig balance)
        {
            var levels = Enumerable.Repeat(level, catalog.Capacity).ToArray();
            var fleet = new Fleet(new Loadout(new[] { ship.Id }, levels), catalog, balance.squadLimit);
            fleet.AddUnits(ship.Id, picks * ship.SquadSize);
            return fleet;
        }
    }
}
