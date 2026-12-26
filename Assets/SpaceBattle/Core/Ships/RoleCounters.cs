namespace SpaceBattle.Core.Ships
{
    /// <summary>
    /// Rock-paper-scissors counters between ship roles, as two symmetric triangles:
    ///   Swarm -> Lance -> Bulwark -> Swarm
    ///   Interceptor -> Escort -> Dreadnought -> Interceptor
    /// A ship deals bonus damage to the role it beats. Each role beats exactly one
    /// role and is beaten by exactly one, so no role is strictly best.
    /// </summary>
    public static class RoleCounters
    {
        /// <summary>The role that <paramref name="role"/> deals bonus damage to.</summary>
        public static ShipRole Prey(ShipRole role)
        {
            switch (role)
            {
                case ShipRole.Swarm: return ShipRole.Lance;
                case ShipRole.Lance: return ShipRole.Bulwark;
                case ShipRole.Bulwark: return ShipRole.Swarm;
                case ShipRole.Interceptor: return ShipRole.Escort;
                case ShipRole.Escort: return ShipRole.Dreadnought;
                case ShipRole.Dreadnought: return ShipRole.Interceptor;
                default: return role;
            }
        }

        public static bool Beats(ShipRole attacker, ShipRole target) => Prey(attacker) == target;

        /// <summary>The role that deals bonus damage to <paramref name="role"/> (its hard counter).</summary>
        public static ShipRole Predator(ShipRole role)
        {
            switch (role)
            {
                case ShipRole.Lance: return ShipRole.Swarm;
                case ShipRole.Bulwark: return ShipRole.Lance;
                case ShipRole.Swarm: return ShipRole.Bulwark;
                case ShipRole.Escort: return ShipRole.Interceptor;
                case ShipRole.Dreadnought: return ShipRole.Escort;
                case ShipRole.Interceptor: return ShipRole.Dreadnought;
                default: return role;
            }
        }
    }
}
