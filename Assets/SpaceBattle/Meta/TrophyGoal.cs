using SpaceBattle.Data;

namespace SpaceBattle.Meta
{
    /// <summary>The nearest thing that trophies will unlock: a ship or, when there are none left, a league.</summary>
    public sealed class TrophyGoal
    {
        /// <summary>The ship to unlock; null when the goal is a league.</summary>
        public ShipDefinition Ship;
        /// <summary>Trophies at which the goal is reached.</summary>
        public int Target;
        /// <summary>Trophies still missing.</summary>
        public int Left;
        /// <summary>Progress from the previous goal to this one, 0..1.</summary>
        public float Ratio;
    }
}
