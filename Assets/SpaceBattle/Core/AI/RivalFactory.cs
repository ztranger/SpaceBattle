using System;
using System.Collections.Generic;
using SpaceBattle.Core.Match;
using SpaceBattle.Core.Model;
using SpaceBattle.Core.Rng;
using SpaceBattle.Core.Ships;

namespace SpaceBattle.Core.AI
{
    /// <summary>Everything a match needs to know about the bot opponent.</summary>
    public sealed class RivalSetup
    {
        public readonly Loadout Loadout;
        public readonly int CommanderPercent;
        public readonly int MistakePercent;

        public RivalSetup(Loadout loadout, int commanderPercent, int mistakePercent)
        {
            Loadout = loadout;
            CommanderPercent = commanderPercent;
            MistakePercent = mistakePercent;
        }
    }

    /// <summary>
    /// Builds the bot opponent from the difficulty curve. Deterministic: the same
    /// seed, trophies and curve always give the same rival.
    /// </summary>
    public static class RivalFactory
    {
        const int SeedSalt = 0x1234567; // keeps the deck roll apart from the match RNG stream
        const int FallbackDeckSize = 4;

        public static RivalSetup Create(int seed, int trophies, ShipCatalog catalog, IReadOnlyList<RivalStep> curve)
        {
            var step = StepFor(trophies, curve);
            var rng = new DeterministicRandom(seed ^ SeedSalt);

            var levels = new int[catalog.Capacity];
            for (int i = 0; i < levels.Length; i++) levels[i] = Math.Max(1, step.shipLevel);

            return new RivalSetup(new Loadout(ChooseDeck(step, catalog, rng), levels), step.commanderPercent, step.mistakePercent);
        }

        /// <summary>The last step whose threshold is reached (the first one if none is).</summary>
        public static RivalStep StepFor(int trophies, IReadOnlyList<RivalStep> curve)
        {
            if (curve == null || curve.Count == 0) return new RivalStep();
            var step = curve[0];
            for (int i = 1; i < curve.Count; i++)
                if (trophies >= curve[i].minTrophies) step = curve[i];
            return step;
        }

        static int[] ChooseDeck(RivalStep step, ShipCatalog catalog, DeterministicRandom rng)
        {
            var playable = new List<int[]>();
            if (step.decks != null)
                foreach (var deck in step.decks)
                    if (IsPlayable(deck, catalog)) playable.Add(deck.shipIds);
            if (playable.Count > 0) return playable[rng.NextInt(playable.Count)];

            // Misconfigured curve: still give the player an opponent.
            var fallback = new List<int>();
            for (int id = 0; id < catalog.Capacity && fallback.Count < FallbackDeckSize; id++)
                if (catalog.Has(id)) fallback.Add(id);
            return fallback.ToArray();
        }

        static bool IsPlayable(RivalDeck deck, ShipCatalog catalog)
        {
            if (deck == null || deck.shipIds == null || deck.shipIds.Length == 0) return false;
            foreach (int id in deck.shipIds)
                if (!catalog.Has(id)) return false;
            return true;
        }
    }
}
