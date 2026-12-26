using System;
using UnityEngine;
using SpaceBattle.Core.Model;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Hub: fleet preview, currencies, Commander Path, scrollable collection, duel.</summary>
    internal static class HangarScreen
    {
        const float RowStep = 82f;

        public static void Build(AppRoot app, RectTransform host)
        {
            var p = app.Profiles.Profile;

            UiFactory.Label(host, 48, 52, 700, 40, Loc.Tr("hangar.bridge"), 30, Theme.Mint, true);
            UiFactory.Label(host, 48, 98, 700, 118, Loc.Tr("hangar.title"), 90, Color.white, true);
            UiFactory.Label(host, 48, 228, 820, 48, Loc.Tr("hangar.currencies", League.Name(p.trophies), p.trophies, p.credits), 34, Theme.Muted);

            UiFactory.Button(host, 892, 44, 140, 64, Theme.Raised, app.ToggleLanguage, out var lang);
            UiFactory.Label(lang, 0, 0, 140, 64, app.Profiles.Language.ToUpper(), 28, Theme.Mint, true, TextAnchor.MiddleCenter);

            UiFactory.Button(host, 48, 292, 984, 76, Theme.Raised, app.ShowCommanderPath, out var cmd);
            UiFactory.Label(cmd, 24, 0, 640, 76, Loc.Tr("hangar.commander_strip", app.Profiles.CommanderLevel), 28, Color.white, true);
            UiFactory.Label(cmd, 24, 0, 936, 76, $"+{app.Profiles.CommanderBonusPercent}%  ›", 28, Theme.Mint, true, TextAnchor.MiddleRight);

            UiFactory.Panel(host, 36, 388, 1008, 400, Theme.Panel);
            var formation = UiFactory.Graphic<BattleView>("Formation", host, 36, 388, 1008, 400);
            formation.PreviewFleet = PreviewFleet(app);
            UiFactory.Label(host, 60, 404, 500, 36, Loc.Tr("hangar.your_fleet"), 26, Theme.Mint, true);

            UiFactory.Label(host, 48, 806, 700, 44, Loc.Tr("hangar.collection"), 36, Color.white, true);
            UiFactory.Label(host, 720, 812, 312, 36, Loc.Tr("hangar.unlocked", Unlocked(app), app.Db.Count), 24, Theme.Muted, false, TextAnchor.MiddleRight);
            UiFactory.Label(host, 48, 854, 980, 30, Loc.Tr("hangar.collection_hint"), 24, Theme.Muted);

            var content = UiFactory.ScrollView("Collection", host, 48, 896, 984, 806, app.Db.Count * RowStep);

            float y = 0f;
            foreach (var def in app.Db.Ships)
            {
                int id = def.Id;
                bool unlocked = app.Profiles.IsUnlocked(id);
                bool inDeck = Array.IndexOf(p.deck, id) >= 0;
                string status = !unlocked
                    ? Loc.Tr("ship.locked", def.UnlockTrophies)
                    : inDeck ? Loc.Tr("ship.in_deck", p.levels[id]) : Loc.Tr("ship.reserve", p.levels[id]);

                UiFactory.Button(content, 0, y, 984, 74, Theme.Panel, () => app.ShowShipDetail(id), out var row);

                var icon = UiFactory.Graphic<BattleView>("Icon", row, 10, 4, 66, 66);
                icon.IconShipId = id;

                UiFactory.Label(row, 94, 8, 740, 32, ShipText.ShipName(id), 29, unlocked ? Color.white : Theme.Muted, true);
                UiFactory.Label(row, 94, 42, 870, 28, $"{ShipText.RoleName(def.Role)} — {status}", 22, Theme.Muted);
                y += RowStep;
            }

            UiFactory.Button(host, 48, 1738, 984, 122, Theme.Mint, app.StartDuel, out var btn);
            UiFactory.Label(btn, 0, 0, 984, 122, Loc.Tr("hangar.start_duel"), 46, Theme.Ink, true, TextAnchor.MiddleCenter);
        }

        static int Unlocked(AppRoot app)
        {
            int n = 0;
            foreach (var def in app.Db.Ships)
                if (app.Profiles.IsUnlocked(def.Id)) n++;
            return n;
        }

        static Fleet PreviewFleet(AppRoot app)
        {
            var fleet = new Fleet(app.Profiles.BuildLoadout(), app.Catalog.Capacity, app.Cfg.SquadLimit);
            foreach (int id in fleet.Deck)
                fleet.AddUnits(id, app.Catalog.Get(id).SquadSize);
            return fleet;
        }
    }
}
