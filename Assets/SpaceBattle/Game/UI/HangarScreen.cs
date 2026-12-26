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
        const float RowStep = 82f;

        public static void Build(RectTransform host, GameContent content, ProfileService profiles,
            UnityAction startDuel, Action<int> openShip, UnityAction openCommanderPath, UnityAction toggleLanguage)
        {
            var p = profiles.Profile;

            UiFactory.Label(host, 48, 52, 700, 40, Loc.Tr("hangar.bridge"), 30, Theme.Mint, true);
            UiFactory.Label(host, 48, 98, 700, 118, Loc.Tr("hangar.title"), 90, Color.white, true);
            UiFactory.Label(host, 48, 228, 820, 48, Loc.Tr("hangar.currencies", League.Name(p.trophies), p.trophies, p.credits), 34, Theme.Muted);

            UiFactory.Button(host, 892, 44, 140, 64, Theme.Raised, toggleLanguage, out var lang);
            UiFactory.Label(lang, 0, 0, 140, 64, profiles.Language.ToUpper(), 28, Theme.Mint, true, TextAnchor.MiddleCenter);

            UiFactory.Button(host, 48, 292, 984, 76, Theme.Raised, openCommanderPath, out var cmd);
            UiFactory.Label(cmd, 24, 0, 640, 76, Loc.Tr("hangar.commander_strip", profiles.CommanderLevel), 28, Color.white, true);
            UiFactory.Label(cmd, 24, 0, 936, 76, $"+{profiles.CommanderBonusPercent}%  ›", 28, Theme.Mint, true, TextAnchor.MiddleRight);

            UiFactory.Panel(host, 36, 388, 1008, 400, Theme.Panel);
            var formation = UiFactory.Graphic<BattleView>("Formation", host, 36, 388, 1008, 400);
            formation.PreviewFleet = PreviewFleet(content, profiles);
            UiFactory.Label(host, 60, 404, 500, 36, Loc.Tr("hangar.your_fleet"), 26, Theme.Mint, true);

            UiFactory.Label(host, 48, 806, 700, 44, Loc.Tr("hangar.collection"), 36, Color.white, true);
            UiFactory.Label(host, 720, 812, 312, 36, Loc.Tr("hangar.unlocked", Unlocked(content, profiles), content.Db.Count), 24, Theme.Muted, false, TextAnchor.MiddleRight);
            UiFactory.Label(host, 48, 854, 980, 30, Loc.Tr("hangar.collection_hint"), 24, Theme.Muted);

            var list = UiFactory.ScrollView("Collection", host, 48, 896, 984, 806, content.Db.Count * RowStep);

            float y = 0f;
            foreach (var def in content.Db.Ships)
            {
                int id = def.Id;
                bool unlocked = profiles.IsUnlocked(id);
                bool inDeck = Array.IndexOf(p.deck, id) >= 0;
                string status = !unlocked
                    ? Loc.Tr("ship.locked", def.UnlockTrophies)
                    : inDeck ? Loc.Tr("ship.in_deck", p.levels[id]) : Loc.Tr("ship.reserve", p.levels[id]);

                UiFactory.Button(list, 0, y, 984, 74, Theme.Panel, () => openShip(id), out var row);

                var icon = UiFactory.Graphic<BattleView>("Icon", row, 10, 4, 66, 66);
                icon.IconShipId = id;

                UiFactory.Label(row, 94, 8, 740, 32, ShipText.ShipName(id), 29, unlocked ? Color.white : Theme.Muted, true);
                UiFactory.Label(row, 94, 42, 870, 28, $"{ShipText.RoleName(def.Role)} — {status}", 22, Theme.Muted);
                y += RowStep;
            }

            UiFactory.Button(host, 48, 1738, 984, 122, Theme.Mint, startDuel, out var btn);
            UiFactory.Label(btn, 0, 0, 984, 122, Loc.Tr("hangar.start_duel"), 46, Theme.Ink, true, TextAnchor.MiddleCenter);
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
