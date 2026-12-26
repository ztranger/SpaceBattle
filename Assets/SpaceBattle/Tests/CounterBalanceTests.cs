using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using SpaceBattle.Core.Combat;
using SpaceBattle.Core.Model;
using SpaceBattle.Core.Ships;
using SpaceBattle.Data;

namespace SpaceBattle.Tests
{
    /// <summary>
    /// Guards the shipped ship stats: the "beats: ..." hint must be true. For the same
    /// number of draft picks, a ship has to win against the ship of the role it counters
    /// from the same generation (the n-th ship of one role against the n-th of the other).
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
            var fleet = new Fleet(new Loadout(new[] { ship.Id }, levels), catalog.Capacity, balance.squadLimit);
            fleet.AddUnits(ship.Id, picks * ship.SquadSize);
            return fleet;
        }
    }
}
