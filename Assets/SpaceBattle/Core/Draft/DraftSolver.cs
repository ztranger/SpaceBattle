using System;
using SpaceBattle.Core.Model;
using SpaceBattle.Core.Rng;
using SpaceBattle.Core.Ships;

namespace SpaceBattle.Core.Draft
{
    /// <summary>
    /// Builds the set of offers shown for one pick. Samples distinct archetypes
    /// from the deck and chooses an offer kind per archetype based on its current
    /// count. Upgrade and Double percents are separate shares of one roll; the rest
    /// is Reinforce. Pure and deterministic given the RNG stream.
    /// </summary>
    public sealed class DraftSolver
    {
        readonly ShipCatalog catalog;
        readonly int squadLimit;
        readonly int offersPerPick;
        readonly int upgradeRollPercent;
        readonly int doubleRollPercent;

        public DraftSolver(ShipCatalog catalog, int squadLimit, int offersPerPick, int upgradeRollPercent, int doubleRollPercent)
        {
            this.catalog = catalog;
            this.squadLimit = squadLimit;
            this.offersPerPick = offersPerPick;
            this.upgradeRollPercent = upgradeRollPercent;
            this.doubleRollPercent = doubleRollPercent;
        }

        public DraftOffer[] Draw(Fleet fleet, DeterministicRandom rng)
        {
            int[] ids = (int[])fleet.Deck.Clone();
            int n = Math.Min(offersPerPick, ids.Length);
            var offers = new DraftOffer[n];
            for (int i = 0; i < n; i++)
            {
                // Partial Fisher-Yates: pick a distinct deck slot for each offer.
                int pick = rng.NextInt(i, ids.Length);
                int id = ids[pick];
                ids[pick] = ids[i];
                offers[i] = BuildOffer(fleet, id, rng);
            }
            return offers;
        }

        DraftOffer BuildOffer(Fleet fleet, int id, DeterministicRandom rng)
        {
            int count = fleet.Count(id);
            int roll = rng.NextInt(100);

            if (count >= squadLimit || (count > 0 && roll < upgradeRollPercent))
                return new DraftOffer(id, DraftOption.Upgrade, 1);

            if (count >= 2 && count <= squadLimit / 2 && roll < upgradeRollPercent + doubleRollPercent)
                return new DraftOffer(id, DraftOption.Double, count);

            int squad = catalog.Get(id).SquadSize;
            int add = Math.Min(squad, squadLimit - count);
            if (add <= 0) return new DraftOffer(id, DraftOption.Upgrade, 1);
            return new DraftOffer(id, DraftOption.Reinforce, add);
        }

        public static void Apply(Fleet fleet, DraftOffer offer)
        {
            if (offer.Option == DraftOption.Upgrade) fleet.Upgrade(offer.ShipId);
            else fleet.AddUnits(offer.ShipId, offer.Amount);
        }
    }
}
