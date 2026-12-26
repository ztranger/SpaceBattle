namespace SpaceBattle.Core.Draft
{
    /// <summary>The kind of reinforcement a draft offer grants.</summary>
    public enum DraftOption
    {
        Reinforce, // add a squad of ships of this archetype
        Double,    // double the current count of this archetype
        Upgrade    // +1 level to this archetype for the rest of the match
    }
}
