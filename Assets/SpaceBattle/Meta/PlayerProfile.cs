using System;

namespace SpaceBattle.Meta
{
    /// <summary>
    /// Serialized player save data. Kept as a flat, JsonUtility-friendly POCO;
    /// all rules/validation live in ProfileService. Bump <see cref="version"/>
    /// and add migrations when the shape changes.
    /// </summary>
    [Serializable]
    public sealed class PlayerProfile
    {
        public int version = 1;
        public int credits;
        public int trophies;
        public int peakTrophies;
        public int cores;        // premium currency
        public int commanderXp;  // Commander Path progress
        public int tutorialSeen; // bitmask of onboarding tips already shown
        public string lang = ""; // "ru" / "en" / "" = auto-detect from system
        public int[] deck = { 0, 1, 2, 3 };
        public int[] levels = { 1, 1, 1, 1, 1, 1 };
    }
}
