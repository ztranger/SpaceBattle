namespace SpaceBattle.Meta
{
    /// <summary>Maps a trophy count to a league tier (for rewards and display).</summary>
    public static class League
    {
        static readonly int[] Mins = { 0, 200, 500, 900, 1400, 2000 };
        static readonly string[] Keys = { "league.bronze", "league.silver", "league.gold", "league.platinum", "league.diamond", "league.legend" };

        public static int Tier(int trophies)
        {
            int tier = 0;
            for (int i = 0; i < Mins.Length; i++)
                if (trophies >= Mins[i]) tier = i;
            return tier;
        }

        public static string Name(int trophies) => Loc.Tr(Keys[Tier(trophies)]);

        /// <summary>Trophies needed to reach the next tier, or -1 at the top tier.</summary>
        public static int NextThreshold(int trophies)
        {
            for (int i = 0; i < Mins.Length; i++)
                if (trophies < Mins[i]) return Mins[i];
            return -1;
        }
    }
}
