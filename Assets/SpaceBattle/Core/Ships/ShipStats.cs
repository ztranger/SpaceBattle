using System;
using SpaceBattle.Core.Numerics;

namespace SpaceBattle.Core.Ships
{
    /// <summary>
    /// Final combat stats for a ship entering battle, after applying level and
    /// Commander-Path bonuses. Health/damage scaling uses integer percentage math
    /// and range/speed are converted to fixed point, so the result is identical on
    /// every platform (keeps the sim deterministic).
    /// </summary>
    public readonly struct ShipStats
    {
        public readonly int ArchetypeId;
        public readonly ShipRole Role;
        public readonly int SquadSize;
        public readonly int Health;
        public readonly int Damage;
        public readonly int ReloadTicks;
        public readonly int Range; // Fixed units
        public readonly int Speed; // Fixed units per second

        public ShipStats(int archetypeId, ShipRole role, int squadSize, int health, int damage, int reloadTicks, int range, int speed)
        {
            ArchetypeId = archetypeId;
            Role = role;
            SquadSize = squadSize;
            Health = health;
            Damage = damage;
            ReloadTicks = reloadTicks;
            Range = range;
            Speed = speed;
        }

        public static ShipStats FromArchetype(IShipArchetype a, int level, int perLevelPercent, int commanderPercent)
        {
            int pct = 100 + perLevelPercent * Math.Max(0, level - 1) + commanderPercent;
            int health = Math.Max(1, a.BaseHealth * pct / 100);
            int damage = Math.Max(1, a.BaseDamage * pct / 100);
            return new ShipStats(a.Id, a.Role, a.SquadSize, health, damage, a.ReloadTicks,
                Fixed.FromFloat(a.Range), Fixed.FromFloat(a.Speed));
        }
    }
}
