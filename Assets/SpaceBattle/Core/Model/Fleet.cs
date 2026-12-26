using System;

namespace SpaceBattle.Core.Model
{
    /// <summary>
    /// Per-match mutable fleet state: how many ships of each archetype are in the
    /// formation and their effective level for this match. Counts and levels are
    /// indexed by archetype id (array size == catalog capacity).
    /// </summary>
    public sealed class Fleet
    {
        public readonly int[] Deck;
        readonly int[] count;
        readonly int[] level;
        readonly int squadLimit;

        public int Capacity => count.Length;
        public int SquadLimit => squadLimit;

        public Fleet(Loadout loadout, int capacity, int squadLimit)
        {
            Deck = (int[])loadout.ShipIds.Clone();
            this.squadLimit = squadLimit;
            count = new int[capacity];
            level = new int[capacity];
            for (int id = 0; id < capacity; id++)
                level[id] = loadout.LevelOf(id);
        }

        public int Count(int id) => count[id];
        public int Level(int id) => level[id];

        /// <summary>Adds units up to the squad limit; returns how many were actually added.</summary>
        public int AddUnits(int id, int amount)
        {
            int before = count[id];
            count[id] = Math.Min(squadLimit, before + Math.Max(0, amount));
            return count[id] - before;
        }

        public void Upgrade(int id) => level[id]++;

        public int TotalUnits()
        {
            int total = 0;
            for (int i = 0; i < count.Length; i++) total += count[i];
            return total;
        }
    }
}
