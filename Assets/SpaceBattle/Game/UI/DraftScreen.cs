using System;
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
            var enemy = wide ? new Rect(960, 34, 912, 166) : new Rect(48, 222, 984, 166);
            Scout(host, enemy, content, m.Rival, session.Config.RivalCommanderPercent);

            // Share the additional height between the formation and the offer cards.
            float extra = layout.ExtraHeight(host);
            float fleetExtra = extra * (wide ? 0.6f : 0.35f);
            var fleet = wide ? new Rect(56, 230, 1808, 368 + fleetExtra) : new Rect(54, 426, 972, 262 + fleetExtra);
            UiFactory.Art(host, fleet.x - 12, fleet.y - 12, fleet.width + 24, fleet.height + 24, MenuSprite.Panel);
            FleetPreview.Build(host, fleet.x, fleet.y, fleet.width, fleet.height, m.Player, content, session.Skins);
            UiFactory.Label(host, fleet.x + 24, fleet.y + 14, 600, 34, Loc.Tr("draft.your_formation"), 24, Theme.Mint, true);

            float top = (wide ? 628 : 720) + fleetExtra;
            UiFactory.Label(host, 44, top, w, 48, Loc.Tr("draft.pick_n", m.Picks - m.PicksLeft + 1, m.Picks), 40, Color.white, true, TextAnchor.MiddleCenter);
            UiFactory.Label(host, 44, top + 52, w, 34, Loc.Tr(m.Picks > session.Config.PicksPerRound ? "draft.comeback" : "draft.one_order"), 25, Theme.Muted, false, TextAnchor.MiddleCenter);

            for (int n = 0; n < m.Picks; n++)
            {
                float center = 44 + w / 2 + (n - (m.Picks - 1) / 2f) * 52;
                UiFactory.Panel(host, center - 21, top + 92, 42, 6, n <= m.Picks - m.PicksLeft ? Theme.Mint : Theme.Raised);
            }

            const float Gap = 24f;
            int count = m.Offers.Length;
            float cardsTop = top + (wide ? 118 : 120);
            float available = host.rect.height - cardsTop - 48;
            float cardW = wide ? (w - Gap * (count - 1)) / count : 992;
            float cardH = wide ? available : (available - Gap * (count - 1)) / count;
            for (int i = 0; i < count; i++)
            {
                int slot = i;
                var offer = m.Offers[i];
                var def = content.Db.GetById(offer.ShipId);

                var prey = RoleCounters.Prey(def.Role);
                bool counters = false;
                foreach (int id in m.Rival.Deck)
                    if (m.Rival.Count(id) > 0 && content.Catalog.Get(id).Role == prey) counters = true;
                string beats = Loc.Tr("ship.beats", ShipText.RoleName(prey));

                float x = wide ? 48 + i * (cardW + Gap) : 44;
                float y = wide ? cardsTop : cardsTop + i * (cardH + Gap);
                UiFactory.Button(host, x, y, cardW, cardH, counters ? MenuSprite.Active : MenuSprite.Panel, () => pick(slot), out var card);
                float size = Mathf.Min(wide ? 178 : 280, cardH - 36);
                float text = size + 30, textW = cardW - text - 20;
                float mid = cardH / 2;
                if (counters) UiFactory.Panel(card, 4, 28, 8, cardH - 56, Theme.Mint);
                MenuSkin.Glow(card, size / 2 + 14, mid, size, size, new Color(0.1f, 0.75f, 1, 0.36f));
                UiFactory.ShipIcon(card, 14, mid - size / 2, size, size, content.Looks[def.Id], session.Skins[def.Id].Paint);
                UiFactory.Label(card, text, mid - 112, textW, 60, ShipText.ShipName(def), wide ? 42 : 50, Color.white, true);
                UiFactory.Label(card, text, mid - 44, textW, 88, OfferText(offer, session.Config.PerLevelPercent), wide ? 28 : 34, Theme.Mint, true);
                UiFactory.Label(card, text, mid + 56, textW, 46, beats, wide ? 24 : 30, counters ? Theme.Sand : Theme.Muted);
            }
        }

        static void Scout(Transform host, Rect box, GameContent content, Fleet rival, int bonus)
        {
            var row = UiFactory.Art(host, box.x, box.y, box.width, box.height, MenuSprite.Panel).transform;
            int occupied = 0;
            foreach (int id in rival.Deck)
                if (rival.Count(id) > 0) occupied++;
            string empty = occupied == 0 ? "—" : "";
            string title = bonus > 0 ? Loc.Tr("draft.enemy_fleet_bonus", bonus, empty) : Loc.Tr("draft.enemy_fleet", empty);
            UiFactory.Label(row, 12, 8, box.width - 24, 40, title.TrimEnd(), 26, Theme.Sand, true, TextAnchor.MiddleCenter);
            if (occupied == 0) return;
            float w = (box.width - 32) / occupied;
            int slot = 0;
            foreach (int id in rival.Deck)
            {
                int count = rival.Count(id);
                if (count == 0) continue;
                float x = 16 + slot++ * w;
                float size = Mathf.Min(94, w * 0.38f);
                float left = x + w / 2 - Mathf.Min(w / 2, 155);
                UiFactory.ShipIcon(row, left, 98 - size / 2, size, size, content.Looks[id]);
                float textWidth = x + w - left - size - 14;
                UiFactory.FitText(UiFactory.Label(row, left + size + 8, 54, textWidth, 44,
                    ShipText.RoleName(content.Catalog.Get(id).Role), 28, Color.white, true), 16);
                UiFactory.Label(row, left + size + 8, 96, textWidth, 44, "×" + count, 30, Theme.Sand, true);
            }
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
