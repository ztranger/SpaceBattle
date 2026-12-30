using System.Collections.Generic;
using SpaceBattle.Core.AI;
using SpaceBattle.Core.Combat;
using SpaceBattle.Core.Draft;
using SpaceBattle.Core.Match;
using SpaceBattle.Core.Model;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game
{
    /// <summary>
    /// One duel from the player's side: sets up the rival and rules, forwards moves to
    /// the MatchController, and grants the rewards once, on the tick the match ends.
    /// </summary>
    public sealed class MatchSession
    {
        readonly ProfileService profiles;
        readonly MatchStats stats;
        readonly bool ownFleet;

        public MatchController Match { get; }
        public MatchConfig Config { get; }

        public string PlayerName { get; }

        /// <summary>The same seed always gives the same name, so everyone meets the same rival in the Duel of the Day.</summary>
        public string RivalName { get; }

        /// <summary>How the player's ships look, by ship id.</summary>
        public IReadOnlyList<ShipSkin> Skins { get; }

        /// <summary>What the match gave; null until it is finished.</summary>
        public MatchRewards Rewards { get; private set; }

        public MatchMode Mode => stats.Mode;

        /// <summary>Lives left after a won match, 0 otherwise.</summary>
        public int LivesKept => Finished && Match.Outcome > 0 ? Match.PlayerLives : 0;

        MatchSession(GameContent content, ProfileService profiles, int seed, Loadout player, Loadout rival, MatchConfig config, MatchMode mode, bool ownFleet)
        {
            this.profiles = profiles;
            Config = config;
            this.ownFleet = ownFleet;
            Skins = ShipSkin.All(profiles);
            PlayerName = profiles.Profile.name;
            var names = content.RivalNames;
            RivalName = names.Count > 0 ? names[(int)((uint)seed % (uint)names.Count)] : Loc.Tr("battle.enemy");
            int capacity = content.Catalog.Capacity;
            stats = new MatchStats { Deck = player.ShipIds, Mode = mode, Drafted = new int[capacity], Fleet = new BattleTally(capacity) };
            Match = new MatchController(seed, player, rival, content.Catalog, config);
        }

        /// <summary>A duel for trophies against a rival of the player's level.</summary>
        public static MatchSession Ranked(GameContent content, ProfileService profiles, int seed)
        {
            var rival = RivalFactory.Create(seed, profiles.Profile.trophies, content.Catalog, content.Balance.rivalCurve);
            var config = content.Balance.ToMatchConfig(profiles.CommanderBonusPercent, rival.CommanderPercent, rival.MistakePercent);
            return new MatchSession(content, profiles, seed, profiles.BuildLoadout(), rival.Loadout, config, MatchMode.Ranked, true);
        }

        /// <summary>A duel under this weekend's rule; null if there is no event now.</summary>
        public static MatchSession Weekend(GameContent content, ProfileService profiles, int seed)
        {
            var weekend = profiles.Weekend;
            if (!weekend.Active) return null;
            var balance = content.Balance;
            if (weekend.Rule.lightFleets)
            {
                var (player, enemy) = weekend.LightFleets(seed);
                var equal = balance.ToMatchConfig(rivalMistakePercent: balance.dailyDuelMistakePercent);
                weekend.Rule.ApplyTo(equal);
                return new MatchSession(content, profiles, seed, player, enemy, equal, MatchMode.Weekend, false);
            }
            var rival = RivalFactory.Create(seed, profiles.Profile.trophies, content.Catalog, balance.rivalCurve);
            var config = balance.ToMatchConfig(profiles.CommanderBonusPercent, rival.CommanderPercent, rival.MistakePercent);
            weekend.Rule.ApplyTo(config);
            return new MatchSession(content, profiles, seed, profiles.BuildLoadout(), rival.Loadout, config, MatchMode.Weekend, true);
        }

        /// <summary>Takes an attempt at the Duel of the Day; null if there are none left.</summary>
        public static MatchSession Daily(GameContent content, ProfileService profiles)
        {
            if (!profiles.Daily.TryStartDuel()) return null;
            var duel = profiles.Daily.Duel;
            var config = content.Balance.ToMatchConfig(rivalMistakePercent: content.Balance.dailyDuelMistakePercent);
            return new MatchSession(content, profiles, duel.Seed, duel.Player, duel.Rival, config, MatchMode.DailyDuel, false);
        }

        public bool Finished => Match.Phase == MatchPhase.Finished;

        public void Pick(int slot)
        {
            var offers = Match.Offers;
            if (!Match.Pick(slot)) return;
            stats.Drafted[offers[slot].ShipId]++;
            if (offers[slot].Option == DraftOption.Upgrade) stats.UpgradesTaken++;
        }

        public void NextRound() => Match.NextRound();

        /// <summary>Advances the battle by one tick.</summary>
        public void Tick()
        {
            if (Match.Phase != MatchPhase.Battle) return;
            int previousRound = Match.LastRoundWinner;
            Match.Tick();
            stats.Fleet.Count(Match.Battle);
            if (Match.Phase == MatchPhase.Battle) return;

            if (Match.LastRoundWinner > 0)
            {
                stats.RoundsWon++;
                if (previousRound < 0) stats.ComebackRounds++;
            }
            if (Finished) GrantRewards();
        }

        /// <summary>Gives up the whole duel, in a draft or in a battle. It is a defeat without any rewards.</summary>
        public void Surrender()
        {
            if (!Match.CanSurrender) return;
            Match.Surrender();
            Rewards = profiles.TakeSurrender(stats);
        }

        void GrantRewards()
        {
            stats.Outcome = Match.Outcome;
            stats.LivesLost = Config.StartingLives - Match.PlayerLives;
            Rewards = Mode == MatchMode.DailyDuel
                ? new MatchRewards { Credits = profiles.Daily.FinishDuel(LivesKept) }
                : profiles.GrantMatchRewards(Match.Outcome, Mode == MatchMode.Ranked, ownFleet);
            profiles.Weekend.OnMatchFinished(stats, Rewards);
            profiles.Daily.OnMatchFinished(stats, Rewards);
            profiles.Season.OnMatchFinished(stats, Rewards); // after the quests: they give points too
            profiles.Achievements.OnMatchFinished(stats, Rewards);
        }
    }
}
