namespace SpaceBattle.Meta
{
    /// <summary>What the player can switch off. Bit positions in PlayerProfile.optionsOff: append only.</summary>
    public enum GameOption
    {
        Sound,
        Music,
        Vibration,
        Shake,
        Smooth // 60 frames per second; off is what the player sees as "battery saver"
    }
}
