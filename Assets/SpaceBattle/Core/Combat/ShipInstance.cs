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
        public readonly float Range;
        public readonly float Speed;

        public int Health;
        public int Cooldown;
        public int PendingDamage;
        public float X, Y, NextX, NextY;

        public ShipInstance(in ShipStats stats, bool ally, int cooldownOffset, float x, float y)
        {
            ArchetypeId = stats.ArchetypeId;
            Role = stats.Role;
            Ally = ally;
            MaxHealth = Health = stats.Health;
            Damage = stats.Damage;
            ReloadTicks = stats.ReloadTicks;
            Range = stats.Range;
            Speed = stats.Speed;
            X = NextX = x;
            Y = NextY = y;
            Cooldown = cooldownOffset;
        }

        public bool Alive => Health > 0;
    }
}
