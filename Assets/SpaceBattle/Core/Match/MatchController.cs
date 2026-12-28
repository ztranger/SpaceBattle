using System;
using System.Collections.Generic;
using SpaceBattle.Core.AI;
using SpaceBattle.Core.Combat;
using SpaceBattle.Core.Draft;
using SpaceBattle.Core.Model;
using SpaceBattle.Core.Numerics;
using SpaceBattle.Core.Rng;
using SpaceBattle.Core.Ships;

namespace SpaceBattle.Core.Match
{
    /// <summary>
    /// The match finite-state machine: Draft -> Battle -> Debrief -> (repeat) ->
    /// Finished. Pure C#, no UnityEngine, fully driven by a single seed. The rival
    /// drafts automatically; the player drafts via Pick(). The battle is advanced
    /// via Tick() (or ResolveBattle()). Lives drive the end condition.
    /// </summary>
    public sealed class MatchController
    {
        readonly int seed;
        readonly Loadout playerLoadout, rivalLoadout;
        readonly List<int> picks = new List<int>();
        readonly List<ulong> roundHashes = new List<ulong>();
        readonly DeterministicRandom rng;
        readonly ShipCatalog catalog;
        readonly MatchConfig cfg;
        readonly DraftSolver solver;

        public Fleet Player { get; }
        public Fleet Rival { get; }
        public int PlayerLives { get; private set; }
        public int RivalLives { get; private set; }
        public int Round { get; private set; }
        public int Picks { get; private set; }
        public int PicksLeft { get; private set; }
        public MatchPhase Phase { get; private set; }

        /// <summary>Result of the last resolved round: 1 player, -1 rival, 0 draw.</summary>
        public int LastRoundWinner { get; private set; }

        public DraftOffer[] Offers { get; private set; } = Array.Empty<DraftOffer>();
        public BattleSimulator Battle { get; private set; }

        /// <summary>State hash at the end of every resolved battle.</summary>
        public IReadOnlyList<ulong> RoundHashes => roundHashes;

        public MatchController(int seed, Loadout playerLoadout, Loadout rivalLoadout, ShipCatalog catalog, MatchConfig cfg)
        {
            this.seed = seed;
            this.playerLoadout = playerLoadout;
            this.rivalLoadout = rivalLoadout;
            this.rng = new DeterministicRandom(seed);
            this.catalog = catalog;
            this.cfg = cfg;
            this.solver = new DraftSolver(catalog, cfg.OffersPerPick, cfg.UpgradeRollPercent, cfg.DoubleRollPercent);

            Player = new Fleet(playerLoadout, catalog, cfg.SquadLimit);
            Rival = new Fleet(rivalLoadout, catalog, cfg.SquadLimit);
            PlayerLives = RivalLives = cfg.StartingLives;
            BeginRound();
        }

        bool PlayerBehind => Round > 1 && LastRoundWinner < 0; // player lost the previous round
        bool RivalBehind => Round > 1 && LastRoundWinner > 0;

        void BeginRound()
        {
            Round++;

            // Rival drafts its whole round up front, so it only sees the fleet the
            // player finished the previous round with.
            int rivalPicks = RivalBehind ? cfg.ComebackPicks : cfg.PicksPerRound;
            for (int i = 0; i < rivalPicks; i++)
            {
                var rivalOffers = solver.Draw(Rival, rng);
                DraftSolver.Apply(Rival, rivalOffers[DraftAi.ChooseOffer(rivalOffers, Rival, Player, catalog, cfg, rng, cfg.RivalMistakePercent)]);
            }

            // Player drafts interactively (comeback bonus = an extra pick when behind).
            Picks = PlayerBehind ? cfg.ComebackPicks : cfg.PicksPerRound;
            PicksLeft = Picks;
            Offers = solver.Draw(Player, rng);
            Phase = MatchPhase.Draft;
        }

        /// <summary>Takes one of the current offers; false if there is no such offer now.</summary>
        public bool Pick(int slot)
        {
            if (Phase != MatchPhase.Draft || (uint)slot >= (uint)Offers.Length) return false;

            picks.Add(slot);
            DraftSolver.Apply(Player, Offers[slot]);

            if (--PicksLeft > 0)
            {
                Offers = solver.Draw(Player, rng);
                return true;
            }

            Offers = Array.Empty<DraftOffer>();
            Battle = new BattleSimulator(Player, Rival, catalog,
                cfg.TicksPerSecond, cfg.BattleTimeoutSeconds, cfg.PerLevelPercent,
                cfg.CommanderPercent, cfg.RivalCommanderPercent, cfg.CounterBonusPercent);
            Phase = MatchPhase.Battle;
            return true;
        }

        /// <summary>Advances the battle by one tick; resolves the round when it ends.</summary>
        public void Tick()
        {
            if (Phase != MatchPhase.Battle) return;
            if (!Battle.Step()) return;

            LastRoundWinner = Math.Sign(Battle.Health(true) - Battle.Health(false));
            if (LastRoundWinner <= 0) PlayerLives--; // player didn't win -> loses a life (draw: both)
            if (LastRoundWinner >= 0) RivalLives--;

            Phase = (PlayerLives <= 0 || RivalLives <= 0) ? MatchPhase.Finished : MatchPhase.Debrief;
            roundHashes.Add(ComputeStateHash());
        }

        /// <summary>Runs the current battle to completion.</summary>
        public void ResolveBattle()
        {
            while (Phase == MatchPhase.Battle) Tick();
        }

        public void NextRound()
        {
            if (Phase != MatchPhase.Debrief) return;
            BeginRound();
        }

        /// <summary>Fingerprint of the whole match state: equal in two runs that went the same way.</summary>
        public ulong ComputeStateHash()
        {
            var hash = new StateHash();
            hash.Add((int)Phase);
            hash.Add(Round);
            hash.Add(PlayerLives);
            hash.Add(RivalLives);
            foreach (var fleet in new[] { Player, Rival })
                for (int id = 0; id < fleet.Capacity; id++)
                {
                    hash.Add(fleet.Count(id));
                    hash.Add(fleet.Level(id));
                    hash.Add(fleet.Upgrades(id));
                }
            rng.AddTo(ref hash);
            Battle?.AddTo(ref hash);
            return hash.Value;
        }

        /// <summary>The finished match as data that can be stored, sent and re-simulated.</summary>
        public MatchReplay ToReplay()
        {
            if (Phase != MatchPhase.Finished) throw new InvalidOperationException("Only a finished match has a replay.");
            return new MatchReplay
            {
                rules = MatchReplay.CurrentRules,
                contentHash = catalog.ContentHash(),
                seed = seed,
                config = cfg,
                playerDeck = playerLoadout.ShipIds,
                playerLevels = playerLoadout.Levels,
                rivalDeck = rivalLoadout.ShipIds,
                rivalLevels = rivalLoadout.Levels,
                picks = picks.ToArray(),
                roundHashes = roundHashes.ToArray()
            };
        }

        /// <summary>Final match result: 1 player, -1 rival, 0 draw. Valid once Finished.</summary>
        public int Outcome => Math.Sign(PlayerLives - RivalLives);
    }
}
