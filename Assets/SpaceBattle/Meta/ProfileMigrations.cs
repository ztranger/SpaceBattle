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
        static readonly Action<PlayerProfile>[] Steps =
        {
            p => { }, // v2 added PlayerProfile.daily: an old save starts with its defaults
            p => { }, // v3 added PlayerProfile.ships: mastery starts from zero
            p => { }, // v4 added PlayerProfile.commanderPaid: levels reached before are paid after the next match
            p => { }, // v5 added PlayerProfile.career and the ships' statistics: they count from zero
            p => { }, // v6 added PlayerProfile.season: the current one starts with the trophies as they are
            p => { }, // v7 added PlayerProfile.reminders: the player has not been asked yet
            p => { }, // v8 added PlayerProfile.optionsOff: everything is on
            p => p.shipArtStyle = ShipArtStyle.Classic, // v9 keeps the original fleet on existing saves
            p => { } // v10 added PlayerProfile.name and renames: ProfileService gives a name to those who have none
        };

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
