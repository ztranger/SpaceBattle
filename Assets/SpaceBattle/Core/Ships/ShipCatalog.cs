using System;
using System.Collections.Generic;
using SpaceBattle.Core.Numerics;

namespace SpaceBattle.Core.Ships
{
    /// <summary>
    /// Fast id-indexed lookup of ship archetypes. Built from the Data layer's
    /// ShipDatabase (or from test doubles). Capacity == highest id + 1, so fleet
    /// arrays can be indexed directly by archetype id.
    /// </summary>
    public sealed class ShipCatalog
    {
        readonly IShipArchetype[] byId;

        public int Capacity => byId.Length;

        public ShipCatalog(IReadOnlyList<IShipArchetype> archetypes)
        {
            if (archetypes == null) throw new ArgumentNullException(nameof(archetypes));
            int max = -1;
            for (int i = 0; i < archetypes.Count; i++)
            {
                var a = archetypes[i];
                if (a != null && a.Id > max) max = a.Id;
            }
            byId = new IShipArchetype[max + 1];
            for (int i = 0; i < archetypes.Count; i++)
            {
                var a = archetypes[i];
                if (a != null) byId[a.Id] = a;
            }
        }

        public IShipArchetype Get(int id) => byId[id];
        /// <summary>Fingerprint of every stat that affects a match; changes when balance does.</summary>
        public ulong ContentHash()
        {
            var hash = new StateHash();
            foreach (var a in byId)
            {
                if (a == null) continue;
                hash.Add(a.Id);
                hash.Add((int)a.Role);
                hash.Add(a.SquadSize);
                hash.Add(a.BaseHealth);
                hash.Add(a.BaseDamage);
                hash.Add(a.ReloadTicks);
                hash.Add(Fixed.FromFloat(a.Range));
                hash.Add(Fixed.FromFloat(a.Speed));
            }
            return hash.Value;
        }

        public bool Has(int id) => (uint)id < (uint)byId.Length && byId[id] != null;
    }
}
