namespace SpaceBattle.Meta
{
    /// <summary>What the player did in one finished match, for daily quests.</summary>
    public sealed class MatchStats
    {
        public int Outcome; // 1 win, 0 draw, -1 loss
        public int RoundsWon;
        public int ComebackRounds; // rounds won right after a lost one
        public int UpgradesTaken;
        public int[] Deck = { };
        public bool DailyDuel;
    }
}
