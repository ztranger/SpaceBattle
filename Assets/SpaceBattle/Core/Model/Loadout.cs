using System;

namespace SpaceBattle.Core.Model
{
    /// <summary>
    /// A player's choice taken into a match: the deck (chosen archetype ids) plus
    /// the per-archetype level table (indexed by archetype id). Immutable snapshot.
    /// </summary>
    public sealed class Loadout
    {
        public readonly int[] ShipIds;
        public readonly int[] Levels;

        public Loadout(int[] shipIds, int[] levels)
        {
            ShipIds = (int[])shipIds.Clone();
            Levels = (int[])levels.Clone();
        }

        public int LevelOf(int id) => (uint)id < (uint)Levels.Length ? Math.Max(1, Levels[id]) : 1;
    }
}
