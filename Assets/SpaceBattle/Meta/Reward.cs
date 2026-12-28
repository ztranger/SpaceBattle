namespace SpaceBattle.Meta
{
    /// <summary>An amount of currency given to the player.</summary>
    public readonly struct Reward
    {
        public readonly int Credits;
        public readonly int Cores;

        public Reward(int credits, int cores = 0)
        {
            Credits = credits;
            Cores = cores;
        }
    }
}
