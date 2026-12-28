using System;
using SpaceBattle.Core.Numerics;

namespace SpaceBattle.Core.Ships
{
    /// <summary>
    /// Final combat stats for a ship entering battle: base x level x upgrades drafted
    /// in the match x Commander Path. The factors multiply, so an upgrade or a Commander
    /// level is worth the same share at ship level 1 and at the top. Integer percent math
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

        public static ShipStats FromArchetype(IShipArchetype a, int level, int upgrades, int perLevelPercent, int commanderPercent)
        {
            long factor = (100L + perLevelPercent * Math.Max(0, level - 1)) * (100 + perLevelPercent * upgrades) * (100 + commanderPercent);
            int health = (int)Math.Max(1, a.BaseHealth * factor / 1000000);
            int damage = (int)Math.Max(1, a.BaseDamage * factor / 1000000);
            return new ShipStats(a.Id, a.Role, a.SquadSize, health, damage, a.ReloadTicks,
                Fixed.FromFloat(a.Range), Fixed.FromFloat(a.Speed));
        }
    }
}
