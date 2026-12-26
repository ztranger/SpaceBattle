using System;

namespace SpaceBattle.Core.Match
{
    /// <summary>One deck the bot may bring (archetype ids).</summary>
    [Serializable]
    public sealed class RivalDeck
    {
        public int[] shipIds;

        public RivalDeck() { }
        public RivalDeck(params int[] shipIds) { this.shipIds = shipIds; }
    }

    /// <summary>
    /// One step of the difficulty curve: what the bot fields once the player has
    /// at least <see cref="minTrophies"/>. Steps are listed in ascending order.
    /// </summary>
    [Serializable]
    public sealed class RivalStep
    {
        public int minTrophies;
        public int shipLevel = 1;
        public int commanderPercent; // the bot's own Commander Path bonus
        public int mistakePercent;   // chance that a draft pick is random
        public RivalDeck[] decks;
    }
}
