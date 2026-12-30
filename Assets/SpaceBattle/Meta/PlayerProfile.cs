using System;

namespace SpaceBattle.Meta
{
    /// <summary>
    /// Serialized player save data. Kept as a flat, JsonUtility-friendly POCO;
    /// all rules/validation live in ProfileService. To change the
    /// shape, add a step to ProfileMigrations.
    /// </summary>
    [Serializable]
    public sealed class PlayerProfile
    {
        public int version = 1;
        public string name = ""; // empty until ProfileService gives one
        public int renames;      // how many times the player has changed it
        public int credits;
        public int trophies;
        public int peakTrophies;
        public int cores;        // premium currency
        public int commanderXp;  // Commander Path progress
        public int commanderPaid = 1; // the Path's level up to which its rewards are paid
        public int tutorialSeen; // bitmask of onboarding tips already shown
        public string lang = ""; // "ru" / "en" / "" = auto-detect from system
        public ShipArtStyle shipArtStyle;
        public int[] deck = { 0, 1, 2, 3 };
        public int[] levels = { 1, 1, 1, 1, 1, 1 };
        public ShipProgress[] ships = { }; // by ship id
        public DailyState daily = new DailyState();
        public CareerState career = new CareerState();
        public SeasonState season = new SeasonState();
        public ReminderChoice reminders;
        public int optionsOff;   // bitmask of GameOption: what the player switched off
    }
}
