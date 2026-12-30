using System;
using SpaceBattle.Core.Model;
using SpaceBattle.Core.Ships;

namespace SpaceBattle.Core.Match
{
    public enum ReplayStatus
    {
        Ok,             // replayed to the end, every round matched
        Malformed,      // missing or impossible data
        RulesChanged,   // recorded by a build with different match rules
        ContentChanged, // ship stats differ from the ones it was recorded with
        Diverged        // same inputs gave a different battle: a determinism bug or tampering
    }

    /// <summary>
    /// A finished match as data: everything that went in (seed, fleets, rules, picks) plus
    /// a state hash per round to check the re-simulation against. Plain serializable
    /// fields, so it can be stored or sent as JSON.
    /// A replay proves only that the match follows from its inputs. Whoever receives it
    /// must still check that the fleets and config are ones the player may use.
    /// </summary>
    [Serializable]
    public sealed class MatchReplay
    {
        /// <summary>Bump whenever Core starts to play the same inputs differently (battle, draft, bot, RNG).</summary>
        public const int CurrentRules = 4;

        public int rules;
        public ulong contentHash;
        public int seed;
        public MatchConfig config;
        public int[] playerDeck, playerLevels, rivalDeck, rivalLevels;
        public int[] picks;
        public ulong[] roundHashes;
        public int surrenderTick = -1; // tick of the last round's battle at which the player gave up, 0 if still in its draft, -1 = never

        /// <summary>Re-simulates the match. <paramref name="outcome"/> is 1 player, -1 rival, 0 draw; valid when Ok.</summary>
        public ReplayStatus Play(ShipCatalog catalog, out int outcome)
        {
            outcome = 0;
            if (rules != CurrentRules) return ReplayStatus.RulesChanged;
            if (contentHash != catalog.ContentHash()) return ReplayStatus.ContentChanged;
            if (config == null || config.TicksPerSecond < 1 || picks == null || roundHashes == null
                || !ValidFleet(playerDeck, playerLevels, catalog) || !ValidFleet(rivalDeck, rivalLevels, catalog))
                return ReplayStatus.Malformed;

            var match = new MatchController(seed, new Loadout(playerDeck, playerLevels), new Loadout(rivalDeck, rivalLevels), catalog, config);
            int nextPick = 0;
            while (match.Phase != MatchPhase.Finished)
            {
                if (match.Phase == MatchPhase.Debrief)
                {
                    match.NextRound();
                    continue;
                }

                bool surrenders = surrenderTick >= 0 && match.Round == roundHashes.Length;
                if (surrenders && surrenderTick == 0 && nextPick == picks.Length) match.Surrender();
                else if (nextPick >= picks.Length || !match.Pick(picks[nextPick++])) return ReplayStatus.Malformed;
                if (match.Phase == MatchPhase.Draft) continue;

                if (surrenders)
                {
                    while (match.Phase == MatchPhase.Battle && match.Battle.Ticks < surrenderTick) match.Tick();
                    match.Surrender();
                }
                else match.ResolveBattle();
                int round = match.RoundHashes.Count - 1;
                if (round >= roundHashes.Length || match.RoundHashes[round] != roundHashes[round]) return ReplayStatus.Diverged;
            }
            if (nextPick != picks.Length || match.RoundHashes.Count != roundHashes.Length || match.Surrendered != surrenderTick >= 0) return ReplayStatus.Malformed;

            outcome = match.Outcome;
            return ReplayStatus.Ok;
        }

        static bool ValidFleet(int[] deck, int[] levels, ShipCatalog catalog)
        {
            if (deck == null || deck.Length == 0 || levels == null) return false;
            foreach (int id in deck)
                if (!catalog.Has(id)) return false;
            return true;
        }
    }
}
