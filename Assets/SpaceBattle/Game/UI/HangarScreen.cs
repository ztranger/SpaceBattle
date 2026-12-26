using System;
using UnityEngine;
using UnityEngine.Events;
using SpaceBattle.Core.Model;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Hub: fleet preview, currencies, Commander Path, scrollable collection, duel.</summary>
    internal static class HangarScreen
    {
        public static void Build(RectTransform host, ScreenLayout layout, GameContent content, ProfileService profiles, Arena arena,
            UnityAction startDuel, Action<int> openShip, UnityAction openCommanderPath, UnityAction toggleLanguage)
        {
            // Portrait: one column. Landscape: the fleet on the left, the collection on the right.
            bool wide = layout == ScreenLayout.Landscape;
            float w = wide ? 888 : 984;                 // width of a column
            float left = 48, right = wide ? 984 : 48;   // where the fleet and the collection start
            var p = profiles.Profile;

            UiFactory.Label(host, left, 52, 700, 40, Loc.Tr("hangar.bridge"), 30, Theme.Mint, true);
            UiFactory.Label(host, left, 98, 700, 118, Loc.Tr("hangar.title"), 90, Color.white, true);
            UiFactory.Label(host, left, 228, 820, 48, Loc.Tr("hangar.currencies", profiles.LeagueName, p.trophies, p.credits), 34, Theme.Muted);

            UiFactory.TextButton(host, left + w - 140, 44, 140, 64, Theme.Raised, profiles.Language.ToUpper(), 28, Theme.Mint, toggleLanguage);

            UiFactory.Button(host, left, 292, w, 76, Theme.Raised, openCommanderPath, out var cmd);
            UiFactory.Label(cmd, 24, 0, 640, 76, Loc.Tr("hangar.commander_strip", profiles.CommanderLevel), 28, Color.white, true);
            UiFactory.Label(cmd, 24, 0, w - 48, 76, $"+{profiles.CommanderBonusPercent}%  ›", 28, Theme.Mint, true, TextAnchor.MiddleRight);

            var fleet = wide ? new Rect(left, 392, w, 494) : new Rect(36, 388, 1008, 400);
            UiFactory.Panel(host, fleet.x, fleet.y, fleet.width, fleet.height, Theme.Panel);
            UiFactory.Sky(host, fleet.x, fleet.y, fleet.width, fleet.height, arena);
            FleetPreview.Build(host, fleet.x, fleet.y, fleet.width, fleet.height, PreviewFleet(content, profiles), content.Looks);
            UiFactory.Label(host, fleet.x + 24, fleet.y + 16, 500, 36, Loc.Tr("hangar.your_fleet"), 26, Theme.Mint, true);

            float top = wide ? 48 : 806;
            UiFactory.Label(host, right, top, 560, 44, Loc.Tr("hangar.collection"), 36, Color.white, true);
            UiFactory.Label(host, right + w - 312, top + 6, 312, 36, Loc.Tr("hangar.unlocked", Unlocked(content, profiles), content.Db.Count), 24, Theme.Muted, false, TextAnchor.MiddleRight);
            UiFactory.Label(host, right, top + 48, w, 30, Loc.Tr("hangar.collection_hint"), 24, Theme.Muted);

            const float Gap = 16f;
            int columns = wide ? 2 : 1;
            float cardW = wide ? (w - Gap) / 2 : w, cardH = wide ? 134 : 74;
            float step = cardH + (wide ? Gap : 8);
            int rows = (content.Db.Count + columns - 1) / columns;
            var list = UiFactory.ScrollView("Collection", host, right, top + 90, w, wide ? 894 : 806, rows * step);

            int n = 0;
            foreach (var def in content.Db.Ships)
            {
                int id = def.Id;
                bool unlocked = profiles.IsUnlocked(id);
                bool inDeck = Array.IndexOf(p.deck, id) >= 0;
                string status = !unlocked
                    ? Loc.Tr("ship.locked", def.UnlockTrophies)
                    : inDeck ? Loc.Tr("ship.in_deck", p.levels[id]) : Loc.Tr("ship.reserve", p.levels[id]);

                UiFactory.Button(list, n % columns * (cardW + Gap), n / columns * step, cardW, cardH, Theme.Panel, () => openShip(id), out var card);

                var nameColor = unlocked ? Color.white : Theme.Muted;
                if (wide)
                {
                    UiFactory.ShipIcon(card, 10, 12, 110, 110, def.Look);
                    UiFactory.Label(card, 134, 18, cardW - 144, 36, ShipText.ShipName(def), 30, nameColor, true);
                    UiFactory.Label(card, 134, 56, cardW - 144, 28, ShipText.RoleName(def.Role), 22, Theme.Mint);
                    UiFactory.Label(card, 134, 86, cardW - 144, 28, status, 22, Theme.Muted);
                }
                else
                {
                    UiFactory.ShipIcon(card, 10, 4, 66, 66, def.Look);
                    UiFactory.Label(card, 94, 8, 740, 32, ShipText.ShipName(def), 29, nameColor, true);
                    UiFactory.Label(card, 94, 42, 870, 28, $"{ShipText.RoleName(def.Role)} — {status}", 22, Theme.Muted);
                }
                n++;
            }

            UiFactory.TextButton(host, left, wide ? 910 : 1738, w, 122, Theme.Mint, Loc.Tr("hangar.start_duel"), 46, Theme.Ink, startDuel);
        }

        static int Unlocked(GameContent content, ProfileService profiles)
        {
            int n = 0;
            foreach (var def in content.Db.Ships)
                if (profiles.IsUnlocked(def.Id)) n++;
            return n;
        }

        static Fleet PreviewFleet(GameContent content, ProfileService profiles)
        {
            var fleet = new Fleet(profiles.BuildLoadout(), content.Catalog.Capacity, content.Balance.squadLimit);
            foreach (int id in fleet.Deck)
                fleet.AddUnits(id, content.Catalog.Get(id).SquadSize);
            return fleet;
        }
    }
}
