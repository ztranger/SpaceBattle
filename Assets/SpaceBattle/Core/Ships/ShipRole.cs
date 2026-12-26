namespace SpaceBattle.Core.Ships
{
    /// <summary>Combat archetype of a ship. Drives the counter/synergy space in the draft.</summary>
    public enum ShipRole
    {
        Swarm,        // cheap drones, many bodies
        Interceptor,  // fast, hunts light targets
        Bulwark,      // tank, holds the line
        Lance,        // long-range single-target sniper
        Escort,       // balanced all-rounder
        Dreadnought   // heavy firepower, slow
    }
}
