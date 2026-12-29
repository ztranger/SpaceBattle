using SpaceBattle.Core.Numerics;
using SpaceBattle.Core.Ships;

namespace SpaceBattle.Core.Combat
{
    /// <summary>One ship on the battlefield. Mutable; owned by the BattleSimulator.</summary>
    public sealed class ShipInstance
    {
        public readonly int ArchetypeId;
        public readonly ShipRole Role;
        public readonly bool Ally;
        public readonly int MaxHealth;
        public readonly int Damage;
        public readonly int ReloadTicks;
        public readonly int Range; // Fixed units
        public readonly int Speed; // Fixed units per second
        public readonly int Radius; // Fixed units, independent of the selected artwork

        public int Health;
        public int Cooldown;
        public int PendingDamage;
        public int X, Y, NextX, NextY; // Fixed units on the 100x100 battlefield
        internal int PushX, PushY; // accumulated separation for the proposed move

        // Last tick's selection for the view. Recomputed before every action, never used to drive a tick.
        public int TargetIndex { get; internal set; } = -1;
        public bool InRange { get; internal set; }

        public ShipInstance(in ShipStats stats, bool ally, int cooldownOffset, int x, int y)
        {
            ArchetypeId = stats.ArchetypeId;
            Role = stats.Role;
            Ally = ally;
            MaxHealth = Health = stats.Health;
            Damage = stats.Damage;
            ReloadTicks = stats.ReloadTicks;
            Range = stats.Range;
            Speed = stats.Speed;
            Radius = stats.Role switch
            {
                ShipRole.Swarm => 5 * Fixed.One / 2,
                ShipRole.Interceptor or ShipRole.Escort => 4 * Fixed.One,
                ShipRole.Dreadnought => 11 * Fixed.One / 2,
                _ => 9 * Fixed.One / 2
            };
            X = NextX = x;
            Y = NextY = y;
            Cooldown = cooldownOffset;
        }

        public bool Alive => Health > 0;
    }
}
