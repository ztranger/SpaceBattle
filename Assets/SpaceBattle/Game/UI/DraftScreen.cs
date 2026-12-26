using System;
using System.Text;
using UnityEngine;
using SpaceBattle.Core.Draft;
using SpaceBattle.Core.Model;
using SpaceBattle.Core.Ships;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Draft phase: enemy scouting, formation preview, and the offer cards.</summary>
    internal static class DraftScreen
    {
        public static void Build(RectTransform host, GameContent content, MatchSession session, Arena arena, Action<int> pick)
        {
            var m = session.Match;
            int lives = session.Config.StartingLives;

            UiFactory.Label(host, 44, 36, 992, 36, Loc.Tr("draft.tag", m.Round), 28, Theme.Mint, true);
            UiFactory.Label(host, 44, 80, 992, 72, Loc.Tr("draft.title"), 56, Color.white, true);
            UiFactory.Label(host, 48, 160, 992, 38, Loc.Tr("lives", m.PlayerLives, lives, m.RivalLives, lives), 28, Theme.Muted);
            string scout = ScoutText(content.Catalog, m.Rival);
            int rivalBonus = session.Config.RivalCommanderPercent;
            UiFactory.Label(host, 48, 204, 992, 38, rivalBonus > 0 ? Loc.Tr("draft.enemy_fleet_bonus", rivalBonus, scout) : Loc.Tr("draft.enemy_fleet", scout), 22, Theme.Sand, true);

            UiFactory.Panel(host, 36, 250, 1008, 398, Theme.Panel);
            UiFactory.Sky(host, 36, 250, 1008, 398, arena);
            UiFactory.Graphic<FleetPreviewView>("Formation", host, 36, 250, 1008, 398).Show(m.Player, content.Looks);
            UiFactory.Label(host, 60, 264, 600, 34, Loc.Tr("draft.your_formation"), 24, Theme.Mint, true);

            UiFactory.Label(host, 48, 666, 992, 48, Loc.Tr("draft.pick_n", m.Picks - m.PicksLeft + 1, m.Picks), 40, Color.white, true);
            UiFactory.Label(host, 48, 718, 992, 34, Loc.Tr(m.Picks > session.Config.PicksPerRound ? "draft.comeback" : "draft.one_order"), 25, Theme.Muted);

            for (int i = 0; i < m.Offers.Length; i++)
            {
                int slot = i;
                var offer = m.Offers[i];
                var def = content.Db.GetById(offer.ShipId);

                UiFactory.Button(host, 40, 772 + i * 150, 1000, 134, Theme.Panel, () => pick(slot), out var card);

                UiFactory.ShipIcon(card, 20, 20, 94, 94, content.Looks[offer.ShipId]);

                UiFactory.Label(card, 132, 14, 840, 44, ShipText.ShipName(def), 38, Color.white, true);
                UiFactory.Label(card, 134, 62, 850, 36, OfferText(offer), 26, Theme.Mint);
                UiFactory.Label(card, 134, 98, 850, 30, Loc.Tr("ship.beats", ShipText.RoleName(RoleCounters.Prey(def.Role))), 22, Theme.Sand);
            }
        }

        static string ScoutText(ShipCatalog catalog, Fleet rival)
        {
            var byRole = new int[6];
            for (int id = 0; id < catalog.Capacity; id++)
                if (catalog.Has(id)) byRole[(int)catalog.Get(id).Role] += rival.Count(id);

            var sb = new StringBuilder();
            for (int r = 0; r < byRole.Length; r++)
                if (byRole[r] > 0)
                {
                    if (sb.Length > 0) sb.Append("  ");
                    sb.Append(ShipText.RoleName((ShipRole)r)).Append(" ×").Append(byRole[r]);
                }
            return sb.Length > 0 ? sb.ToString() : "—";
        }

        static string OfferText(DraftOffer offer)
        {
            switch (offer.Option)
            {
                case DraftOption.Upgrade: return Loc.Tr("offer.upgrade");
                case DraftOption.Double: return Loc.Tr("offer.double", offer.Amount);
                default: return Loc.Tr("offer.reinforce", offer.Amount);
            }
        }
    }
}
