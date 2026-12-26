namespace SpaceBattle.Core.Ships
{
    /// <summary>
    /// Engine-agnostic contract for a ship's base data. Implemented by the Data
    /// layer's ShipDefinition (a ScriptableObject) and by test doubles, so Core
    /// never depends on UnityEngine. Ids are expected to be contiguous (0..N-1).
    /// </summary>
    public interface IShipArchetype
    {
        int Id { get; }
        string DisplayName { get; }
        ShipRole Role { get; }
        int SquadSize { get; }    // how many ships one reinforcement adds
        int BaseHealth { get; }
        int BaseDamage { get; }
        int ReloadTicks { get; } // ticks between shots
        float Range { get; }
        float Speed { get; }
    }
}
