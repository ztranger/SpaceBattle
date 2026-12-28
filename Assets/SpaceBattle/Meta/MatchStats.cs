using SpaceBattle.Core.Combat;

namespace SpaceBattle.Meta
{
    /// <summary>What the player did in one finished match, for daily quests, statistics and achievements.</summary>
    public sealed class MatchStats
    {
        public int Outcome; // 1 win, 0 draw, -1 loss
        public int RoundsWon;
        public int ComebackRounds; // rounds won right after a lost one
        public int UpgradesTaken;
        public int LivesLost;
        public int[] Deck = { };
        public MatchMode Mode;
        public int[] Drafted;     // offers taken, by ship id
        public BattleTally Fleet; // what the ships did in battle
    }
}
