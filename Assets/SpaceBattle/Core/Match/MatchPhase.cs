namespace SpaceBattle.Core.Match
{
    /// <summary>The state of a match from the player's point of view.</summary>
    public enum MatchPhase
    {
        Draft,    // player is picking reinforcements
        Battle,   // auto-battle is running
        Debrief,  // round resolved, waiting to advance
        Finished  // a side ran out of lives
    }
}
