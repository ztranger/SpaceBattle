namespace SpaceBattle.Core.Draft
{
    /// <summary>A single draft card: what archetype, what kind of boost, how much.</summary>
    public readonly struct DraftOffer
    {
        public readonly int ShipId;
        public readonly DraftOption Option;
        public readonly int Amount; // units added (Reinforce/Double); 1 for Upgrade

        public DraftOffer(int shipId, DraftOption option, int amount)
        {
            ShipId = shipId;
            Option = option;
            Amount = amount;
        }
    }
}
