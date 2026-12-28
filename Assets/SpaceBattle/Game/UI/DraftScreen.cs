using System;
using System.Text;
using UnityEngine;
using SpaceBattle.Core.Draft;
using SpaceBattle.Core.Model;
using SpaceBattle.Core.Ships;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Draft phase: enemy scouting, formation preview, and the offer cards.</summary>
    internal static class DraftScreen
    {
        public static void Build(RectTransform host, ScreenLayout layout, GameContent content, MatchSession session, Action<int> pick)
        {
            // Portrait: offers in a column. Landscape: offers in a row under a wide formation.
            bool wide = layout == ScreenLayout.Landscape;
            float w = wide ? 1824 : 992;
            var m = session.Match;
            int lives = session.Config.StartingLives;

            UiFactory.Label(host, 44, 36, 900, 36, Loc.Tr("draft.tag", m.Round), 28, Theme.Mint, true);
            UiFactory.Label(host, 44, 80, 900, 72, Loc.Tr("draft.title"), 56, Color.white, true);
            UiFactory.Label(host, 48, 160, 992, 38, Loc.Tr("lives", m.PlayerLives, lives, m.RivalLives, lives), 28, Theme.Muted);
            string scout = ScoutText(content.Catalog, m.Rival);
            int rivalBonus = session.Config.RivalCommanderPercent;
            string scoutText = rivalBonus > 0 ? Loc.Tr("draft.enemy_fleet_bonus", rivalBonus, scout) : Loc.Tr("draft.enemy_fleet", scout);
            if (wide)
            {
                UiFactory.Art(host, 960, 58, 912, 136, MenuSprite.Panel);
                UiFactory.Label(host, 990, 66, 852, 120, scoutText, 28, Theme.Sand, true, TextAnchor.MiddleCenter);
            }
            else UiFactory.Label(host, 48, 206, 984, 68, scoutText, 24, Theme.Sand, true);

            var fleet = wide ? new Rect(56, 230, 1808, 368) : new Rect(54, 300, 972, 350);
            UiFactory.Art(host, fleet.x - 12, fleet.y - 12, fleet.width + 24, fleet.height + 24, MenuSprite.Panel);
            FleetPreview.Build(host, fleet.x, fleet.y, fleet.width, fleet.height, m.Player, content, session.Skins);
            UiFactory.Label(host, fleet.x + 24, fleet.y + 14, 600, 34, Loc.Tr("draft.your_formation"), 24, Theme.Mint, true);

            float top = wide ? 628 : 684;
            UiFactory.Label(host, 44, top, w, 48, Loc.Tr("draft.pick_n", m.Picks - m.PicksLeft + 1, m.Picks), 40, Color.white, true, TextAnchor.MiddleCenter);
            UiFactory.Label(host, 44, top + 52, w, 34, Loc.Tr(m.Picks > session.Config.PicksPerRound ? "draft.comeback" : "draft.one_order"), 25, Theme.Muted, false, TextAnchor.MiddleCenter);

            for (int i = 0; i < m.Offers.Length; i++)
            {
                int slot = i;
                var offer = m.Offers[i];
                var def = content.Db.GetById(offer.ShipId);

                string beats = Loc.Tr("ship.beats", ShipText.RoleName(RoleCounters.Prey(def.Role)));

                const float Gap = 24f;
                int count = m.Offers.Length;
                float cardW = wide ? (w - Gap * (count - 1)) / count : 992;
                float cardH = wide ? 298 : (1072 - Gap * (count - 1)) / count;
                float x = wide ? 48 + i * (cardW + Gap) : 44;
                float y = wide ? 734 : 800 + i * (cardH + Gap);
                UiFactory.Button(host, x, y, cardW, cardH, MenuSprite.Active, () => pick(slot), out var card);
                float size = Mathf.Min(wide ? 178 : 280, cardH - 36);
                float text = size + 30, textW = cardW - text - 20;
                float mid = cardH / 2;
                UiFactory.ShipIcon(card, 14, mid - size / 2, size, size, def.Look, session.Skins[def.Id].Paint);
                UiFactory.Label(card, text, mid - 112, textW, 60, ShipText.ShipName(def), wide ? 42 : 50, Color.white, true);
                UiFactory.Label(card, text, mid - 44, textW, 88, OfferText(offer, session.Config.PerLevelPercent), wide ? 28 : 34, Theme.Mint, true);
                UiFactory.Label(card, text, mid + 56, textW, 46, beats, wide ? 24 : 30, Theme.Sand);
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

        static string OfferText(DraftOffer offer, int upgradePercent)
        {
            switch (offer.Option)
            {
                case DraftOption.Upgrade: return Loc.Tr("offer.upgrade", upgradePercent);
                case DraftOption.Double: return Loc.Tr("offer.double", offer.Amount);
                default: return Loc.Tr("offer.reinforce", offer.Amount);
            }
        }
    }
}
