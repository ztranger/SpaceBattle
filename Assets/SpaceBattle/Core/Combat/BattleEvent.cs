namespace SpaceBattle.Core.Combat
{
    public enum BattleEventKind
    {
        Shot,     // Ship fired at Target for Damage
        Destroyed // Ship ran out of health
    }

    /// <summary>
    /// Something that happened during one battle tick, for views and sound to react to.
    /// Ship and Target are indexes into BattleSimulator.Ships.
    /// </summary>
    public readonly struct BattleEvent
    {
        public readonly BattleEventKind Kind;
        public readonly int Ship;
        public readonly int Target;
        public readonly int Damage;

        BattleEvent(BattleEventKind kind, int ship, int target, int damage)
        {
            Kind = kind;
            Ship = ship;
            Target = target;
            Damage = damage;
        }

        public static BattleEvent Shot(int ship, int target, int damage) => new BattleEvent(BattleEventKind.Shot, ship, target, damage);
        public static BattleEvent Destroyed(int ship) => new BattleEvent(BattleEventKind.Destroyed, ship, -1, 0);
    }
}
