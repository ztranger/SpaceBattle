using SpaceBattle.Core.Draft;
using SpaceBattle.Core.Model;
using SpaceBattle.Core.Rng;
using SpaceBattle.Core.Ships;

namespace SpaceBattle.Core.AI
{
    /// <summary>
    /// Lightweight bot draft policy: picks the offer with the best rough power
    /// value, with a little deterministic jitter so the bot is not perfectly
    /// predictable. Good enough for the M0 single-player loop; can be replaced
    /// with a stronger policy later without touching the match code.
    /// </summary>
    public static class DraftAi
    {
        public static int ChooseOffer(DraftOffer[] offers, Fleet fleet, ShipCatalog catalog, DeterministicRandom rng)
        {
            if (offers == null || offers.Length == 0) return 0;
            int best = 0;
            int bestScore = int.MinValue;
            for (int i = 0; i < offers.Length; i++)
            {
                int score = Score(offers[i], fleet, catalog) + rng.NextInt(0, 6);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }
            return best;
        }

        static int Score(DraftOffer offer, Fleet fleet, ShipCatalog catalog)
        {
            var a = catalog.Get(offer.ShipId);
            switch (offer.Option)
            {
                case DraftOption.Upgrade: return (fleet.Count(offer.ShipId) + 1) * (a.BaseDamage + a.BaseHealth / 4);
                case DraftOption.Double:  return offer.Amount * (a.BaseDamage + a.BaseHealth / 6);
                default:                  return offer.Amount * (a.BaseDamage + a.BaseHealth / 8);
            }
        }
    }
}
