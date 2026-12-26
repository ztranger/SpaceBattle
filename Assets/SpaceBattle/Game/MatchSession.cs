using SpaceBattle.Core.AI;
using SpaceBattle.Core.Match;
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
        bool rewardsGranted;

        public MatchController Match { get; }
        public MatchConfig Config { get; }
        public int CreditReward { get; private set; }
        public int TrophyReward { get; private set; }

        public MatchSession(GameContent content, ProfileService profiles, int seed)
        {
            this.profiles = profiles;
            var rival = RivalFactory.Create(seed, profiles.Profile.trophies, content.Catalog, content.Balance.rivalCurve);
            Config = content.Balance.ToMatchConfig(profiles.CommanderBonusPercent, rival.CommanderPercent, rival.MistakePercent);
            Match = new MatchController(seed, profiles.BuildLoadout(), rival.Loadout, content.Catalog, Config);
        }

        public bool Finished => Match.Phase == MatchPhase.Finished;

        public void Pick(int slot) => Match.Pick(slot);

        public void NextRound() => Match.NextRound();

        /// <summary>Advances the battle by one tick.</summary>
        public void Tick()
        {
            Match.Tick();
            if (Finished) GrantRewards();
        }

        void GrantRewards()
        {
            if (rewardsGranted) return;
            rewardsGranted = true;
            int credits = profiles.Profile.credits, trophies = profiles.Profile.trophies;
            profiles.GrantMatchRewards(Match.Outcome);
            CreditReward = profiles.Profile.credits - credits;
            TrophyReward = profiles.Profile.trophies - trophies;
        }
    }
}
