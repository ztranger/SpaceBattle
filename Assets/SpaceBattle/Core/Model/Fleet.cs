using System;
using SpaceBattle.Core.Ships;

namespace SpaceBattle.Core.Model
{
    /// <summary>
    /// Per-match mutable fleet state: how many ships of each archetype are in the
    /// formation and how often each was upgraded in this match. Everything is
    /// indexed by archetype id (array size == catalog capacity).
    /// </summary>
    public sealed class Fleet
    {
        public readonly int[] Deck;
        readonly int[] count;
        readonly int[] level;
        readonly int[] upgrades;
        readonly int[] limit;

        public int Capacity => count.Length;

        /// <param name="squadLimit">The most squads of one class. Counted in squads, so that small ships do not run out of room first.</param>
        public Fleet(Loadout loadout, ShipCatalog catalog, int squadLimit)
        {
            Deck = (int[])loadout.ShipIds.Clone();
            count = new int[catalog.Capacity];
            level = new int[catalog.Capacity];
            upgrades = new int[catalog.Capacity];
            limit = new int[catalog.Capacity];
            for (int id = 0; id < catalog.Capacity; id++)
            {
                level[id] = loadout.LevelOf(id);
                if (catalog.Has(id)) limit[id] = squadLimit * catalog.Get(id).SquadSize;
            }
        }

        public int Count(int id) => count[id];

        /// <summary>The level the ship came to the match with.</summary>
        public int Level(int id) => level[id];

        /// <summary>Upgrades drafted in this match, on top of the level.</summary>
        public int Upgrades(int id) => upgrades[id];

        /// <summary>The most ships of this class the formation holds.</summary>
        public int Limit(int id) => limit[id];

        /// <summary>Adds units up to the limit; returns how many were actually added.</summary>
        public int AddUnits(int id, int amount)
        {
            int before = count[id];
            count[id] = Math.Min(limit[id], before + Math.Max(0, amount));
            return count[id] - before;
        }

        public void Upgrade(int id) => upgrades[id]++;

        public int TotalUnits()
        {
            int total = 0;
            for (int i = 0; i < count.Length; i++) total += count[i];
            return total;
        }
    }
}
