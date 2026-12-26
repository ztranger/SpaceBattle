using System;
using System.Collections.Generic;

namespace SpaceBattle.Meta
{
    /// <summary>
    /// Upgrades old saves to the current profile shape. To change the shape, append
    /// one step to <see cref="Steps"/>; never edit or reorder released steps.
    /// Steps[0] upgrades v1 to v2, Steps[1] upgrades v2 to v3, and so on.
    /// </summary>
    public static class ProfileMigrations
    {
        static readonly Action<PlayerProfile>[] Steps = { };

        public static int CurrentVersion => Steps.Length + 1;

        public static void Upgrade(PlayerProfile profile) => Upgrade(profile, Steps);

        public static void Upgrade(PlayerProfile profile, IReadOnlyList<Action<PlayerProfile>> steps)
        {
            while (profile.version <= steps.Count)
            {
                steps[profile.version - 1](profile);
                profile.version++;
            }
        }
    }
}
