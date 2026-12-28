using System.Collections.Generic;
using System.Linq;
using SpaceBattle.Core.Model;
using SpaceBattle.Core.Rng;
using SpaceBattle.Data;

namespace SpaceBattle.Meta
{
    /// <summary>
    /// The Duel of the Day: fleets and seed depend only on the date, so everyone gets the
    /// same challenge without a server. The fleets are lent, own upgrades do not count, and
    /// both sides field as many early and late ships, because late ones are stronger.
    /// </summary>
    public sealed class DailyDuel
    {
        const int ShipsPerHalf = 2;

        public readonly int Seed;
        public readonly Loadout Player;
        public readonly Loadout Rival;

        DailyDuel(int seed, Loadout player, Loadout rival)
        {
            Seed = seed;
            Player = player;
            Rival = rival;
        }

        public static DailyDuel ForDay(int day, ShipDatabase db, BalanceConfig balance)
        {
            var seeds = balance.dailyDuelSeeds;
            return FromSeed(seeds == null || seeds.Length == 0 ? day : seeds[day % seeds.Length], db, balance.dailyDuelShipLevel);
        }

        public static DailyDuel FromSeed(int seed, ShipDatabase db, int shipLevel)
        {
            var rng = new DeterministicRandom(seed);
            var ships = db.Ships.Where(s => s != null).OrderBy(s => s.UnlockTrophies).ThenBy(s => s.Id).ToList();
            var early = Shuffled(ships.Take(ships.Count / 2), rng);
            var late = Shuffled(ships.Skip(ships.Count / 2), rng);

            var player = Deck(early, late, 0);
            // A roster too small for two different fleets gives a mirror match.
            bool enough = early.Count >= 2 * ShipsPerHalf && late.Count >= 2 * ShipsPerHalf;
            var rival = enough ? Deck(early, late, ShipsPerHalf) : player;

            var levels = Enumerable.Repeat(shipLevel, ships.Max(s => s.Id) + 1).ToArray();
            return new DailyDuel(seed, new Loadout(player, levels), new Loadout(rival, levels));
        }

        static int[] Deck(List<int> early, List<int> late, int skip)
            => early.Skip(skip).Take(ShipsPerHalf).Concat(late.Skip(skip).Take(ShipsPerHalf)).ToArray();

        static List<int> Shuffled(IEnumerable<ShipDefinition> ships, DeterministicRandom rng)
        {
            var ids = ships.Select(s => s.Id).ToList();
            for (int i = ids.Count - 1; i > 0; i--)
            {
                int j = rng.NextInt(i + 1);
                (ids[i], ids[j]) = (ids[j], ids[i]);
            }
            return ids;
        }
    }
}
