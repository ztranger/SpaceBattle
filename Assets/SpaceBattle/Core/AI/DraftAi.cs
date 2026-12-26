using System;
using SpaceBattle.Core.Draft;
using SpaceBattle.Core.Match;
using SpaceBattle.Core.Model;
using SpaceBattle.Core.Numerics;
using SpaceBattle.Core.Rng;
using SpaceBattle.Core.Ships;

namespace SpaceBattle.Core.AI
{
    /// <summary>
    /// Bot draft policy: takes the offer that adds the most fighting strength
    /// against the enemy fleet it can see, counting role counters both ways. A
    /// little deterministic jitter keeps close calls unpredictable, and
    /// mistakePercent makes weaker bots pick at random now and then.
    /// </summary>
    public static class DraftAi
    {
        const int JitterPercent = 10;

        // Fitted by simulating symmetric matches over the default roster. Re-check
        // them if ship stats or draft odds change a lot.
        const int FutureSquads = 6;
        const int UpgradeWeightPercent = 120;
        const int RangeOffset = 12 * Fixed.One;

        public static int ChooseOffer(DraftOffer[] offers, Fleet own, Fleet enemy, ShipCatalog catalog,
            MatchConfig cfg, DeterministicRandom rng, int mistakePercent = 0)
        {
            if (offers == null || offers.Length == 0) return 0;
            if (mistakePercent > 0 && rng.NextInt(100) < mistakePercent) return rng.NextInt(offers.Length);

            int best = 0;
            long bestScore = long.MinValue;
            for (int i = 0; i < offers.Length; i++)
            {
                long score = Score(offers[i], own, enemy, catalog, cfg) * (100 + rng.NextInt(JitterPercent + 1));
                if (score > bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }
            return best;
        }

        static long Score(DraftOffer offer, Fleet own, Fleet enemy, ShipCatalog catalog, MatchConfig cfg)
        {
            int id = offer.ShipId, count = own.Count(id), level = own.Level(id);
            var ship = catalog.Get(id);

            // An upgrade also lifts every ship of this class drafted later in the match,
            // so it is credited for squads that are not there yet.
            long gain = offer.Option == DraftOption.Upgrade
                ? (count + FutureSquads * ship.SquadSize) * UnitStrength(ship) * cfg.PerLevelPercent * UpgradeWeightPercent / 100
                : offer.Amount * UnitStrength(ship) * (100 + cfg.PerLevelPercent * (level - 1));

            return gain * MatchupPercent(ship.Role, enemy, catalog, cfg.CounterBonusPercent) / 100;
        }

        /// <summary>
        /// One level-1 ship's worth. Health and damage multiply each other, range means
        /// free shots before contact, and fast reload counts for less than it seems
        /// because small shots arrive late.
        /// </summary>
        static long UnitStrength(IShipArchetype ship)
            => (long)ship.BaseHealth * ship.BaseDamage * (RangeOffset + Fixed.FromFloat(ship.Range)) / Fixed.Sqrt((long)Math.Max(1, ship.ReloadTicks) << 20);

        /// <summary>100 = neutral; higher when the enemy fields this role's prey, lower for its predators.</summary>
        static int MatchupPercent(ShipRole role, Fleet enemy, ShipCatalog catalog, int counterBonusPercent)
        {
            long total = 0, prey = 0, predators = 0;
            for (int id = 0; id < enemy.Capacity; id++)
            {
                int count = enemy.Count(id);
                if (count == 0 || !catalog.Has(id)) continue;
                var other = catalog.Get(id);
                long mass = (long)count * other.BaseHealth;
                total += mass;
                if (RoleCounters.Beats(role, other.Role)) prey += mass;
                else if (RoleCounters.Beats(other.Role, role)) predators += mass;
            }
            if (total == 0) return 100;
            return Math.Max(10, 100 + (int)(counterBonusPercent * (prey - predators) / total));
        }
    }
}
