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
        public static void Build(AppRoot app, RectTransform host)
        {
            var m = app.Match;
            int lives = app.Cfg.StartingLives;

            UiFactory.Label(host, 44, 36, 992, 36, Loc.Tr("draft.tag", m.Round), 28, Theme.Mint, true);
            UiFactory.Label(host, 44, 80, 992, 72, Loc.Tr("draft.title"), 56, Color.white, true);
            UiFactory.Label(host, 48, 160, 992, 38, Loc.Tr("lives", m.PlayerLives, lives, m.RivalLives, lives), 28, Theme.Muted);
            UiFactory.Label(host, 48, 204, 992, 38, Loc.Tr("draft.enemy_fleet", ScoutText(app, m.Rival)), 26, Theme.Sand, true);

            UiFactory.Panel(host, 36, 250, 1008, 398, Theme.Panel);
            var formation = UiFactory.Graphic<BattleView>("Formation", host, 36, 250, 1008, 398);
            formation.PreviewFleet = m.Player;
            UiFactory.Label(host, 60, 264, 600, 34, Loc.Tr("draft.your_formation"), 24, Theme.Mint, true);

            UiFactory.Label(host, 48, 666, 992, 48, Loc.Tr("draft.pick_n", m.Picks - m.PicksLeft + 1, m.Picks), 40, Color.white, true);
            UiFactory.Label(host, 48, 718, 992, 34, Loc.Tr(m.Picks == app.Cfg.ComebackPicks ? "draft.comeback" : "draft.one_order"), 25, Theme.Muted);

            for (int i = 0; i < m.Offers.Length; i++)
            {
                int slot = i;
                var offer = m.Offers[i];
                var def = app.Db.GetById(offer.ShipId);

                UiFactory.Button(host, 40, 772 + i * 150, 1000, 134, Theme.Panel, () => app.Pick(slot), out var card);

                var icon = UiFactory.Graphic<BattleView>("Icon", card, 20, 20, 94, 94);
                icon.IconShipId = offer.ShipId;

                UiFactory.Label(card, 132, 14, 840, 44, ShipText.ShipName(offer.ShipId), 38, Color.white, true);
                UiFactory.Label(card, 134, 62, 850, 36, OfferText(offer), 26, Theme.Mint);
                if (def != null)
                    UiFactory.Label(card, 134, 98, 850, 30, Loc.Tr("ship.beats", ShipText.RoleName(RoleCounters.Prey(def.Role))), 22, Theme.Sand);
            }
        }

        static string ScoutText(AppRoot app, Fleet rival)
        {
            var byRole = new int[6];
            for (int id = 0; id < app.Catalog.Capacity; id++)
                if (app.Catalog.Has(id)) byRole[(int)app.Catalog.Get(id).Role] += rival.Count(id);

            var sb = new StringBuilder();
            for (int r = 0; r < byRole.Length; r++)
                if (byRole[r] > 0)
                {
                    if (sb.Length > 0) sb.Append("    ");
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
