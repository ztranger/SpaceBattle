using System;
using SpaceBattle.Data;

namespace SpaceBattle.Meta
{
    /// <summary>Maps a trophy count to a league tier (for rewards and display). Thresholds live in BalanceConfig.</summary>
    public static class League
    {
        static readonly string[] Keys = { "league.bronze", "league.silver", "league.gold", "league.platinum", "league.diamond", "league.legend" };

        public static int Count => Keys.Length;

        /// <summary>Always a valid league: thresholds beyond the last league are ignored, none at all means Bronze.</summary>
        public static int Tier(int trophies, BalanceConfig cfg)
        {
            int[] mins = cfg.leagueTrophies;
            int count = mins == null ? 0 : Math.Min(mins.Length, Keys.Length);
            int tier = 0;
            for (int i = 0; i < count; i++)
                if (trophies >= mins[i]) tier = i;
            return tier;
        }

        public static string Name(int trophies, BalanceConfig cfg) => Loc.Tr(Keys[Tier(trophies, cfg)]);
    }
}
