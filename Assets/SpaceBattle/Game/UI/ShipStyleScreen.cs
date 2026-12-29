using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using SpaceBattle.Core.Ships;
using SpaceBattle.Data;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Mastery of one ship and its looks: paints and engine trails to put on, try on or buy.</summary>
    internal static class ShipStyleScreen
    {
        /// <param name="tried">A cosmetic the player does not have yet, shown on the ship; 0 = none.</param>
        /// <param name="choose">Called with the slot and the cosmetic, 0 for stock.</param>
        public static void Build(RectTransform host, ScreenLayout layout, GameContent content, ProfileService profiles, int ship, int tried,
            Action<CosmeticSlot, int> choose, UnityAction buy, UnityAction back)
        {
            // Portrait: one column. Landscape: the ship and its mastery on the left, the looks on the right.
            bool wide = layout == ScreenLayout.Landscape;
            var mastery = profiles.Mastery;
            var def = content.Db.GetById(ship);
            var look = content.Looks[ship];
            var item = mastery.Get(tried);
            var worn = ShipSkin.Of(profiles, ship);
            var shown = new ShipSkin(
                item != null && item.slot == CosmeticSlot.Paint ? item : worn.Paint,
                item != null && item.slot == CosmeticSlot.Trail ? item : worn.Trail);

            UiFactory.TextButton(host, 40, 40, 230, 82, MenuSprite.Panel, Loc.Tr("common.back"), 30, Color.white, back);
            UiFactory.Label(host, wide ? 1472 : 632, 46, 400, 70, Loc.Tr("daily.cores", profiles.Profile.cores), 34, Theme.Sand, true, TextAnchor.MiddleRight);
            UiFactory.Label(host, wide ? 310 : 48, wide ? 34 : 144, 984, 94, ShipText.ShipName(def), wide ? 60 : 72, Color.white, true);

            float extra = layout.ExtraHeight(host);
            float previewExtra = wide ? extra : extra * 0.7f;
            var center = new Vector2(wide ? 428 : 540, (wide ? 390 : 426) + previewExtra / 3);
            float size = Mathf.Min(640, (wide ? 390 : 320) + previewExtra / 2);
            ShipPreview.Create(host, center, size, ship, look, shown);

            Mastery(host, 48, (wide ? 836 : 826) + previewExtra, wide ? 760 : 984, mastery, ship);

            float x = wide ? 888 : 48;
            float spacing = (wide ? extra : extra - previewExtra) / 3;
            float offerY = (wide ? 736 : 1636) + extra;
            Row(host, x, offerY - 600 - spacing * 2, CosmeticSlot.Paint, "style.paint", ship, look, mastery, profiles.Season.Look, tried, worn, choose);
            Row(host, x, offerY - 302 - spacing, CosmeticSlot.Trail, "style.trail", ship, look, mastery, profiles.Season.Look, tried, worn, choose);
            Offer(host, x, offerY, mastery, item, ship, profiles.Profile.cores, content.Balance, buy);
        }

        static void Mastery(RectTransform host, float x, float y, float w, MasteryService mastery, int ship)
        {
            int level = mastery.Level(ship);
            bool max = mastery.IsMax(ship);
            float half = (w - 184) / 2;
            var panel = UiFactory.Art(host, x, y, w, 196, MenuSprite.Panel).transform;
            UiFactory.Art(panel, 20, 34, 128, 128, MenuSprite.Commander);
            UiFactory.FitText(UiFactory.Label(panel, 160, 22, half, 50, Loc.Tr("mastery.level", level, mastery.MaxLevel), 34, Color.white, true), 20);
            string xp = max ? Loc.Tr("cmd.max") : Loc.Tr("mastery.xp", mastery.XpIntoLevel(ship), mastery.XpForNext(ship));
            UiFactory.FitText(UiFactory.Label(panel, 160 + half, 22, half, 50, xp, 26, Theme.Muted, false, TextAnchor.MiddleRight), 16);
            UiFactory.Bar(panel, 160, 84, w - 184, 30, mastery.Ratio(ship));
            if (!max) UiFactory.FitText(UiFactory.Label(panel, 160, 126, w - 184, 46, Loc.Tr("mastery.next", level + 1, Gifts(mastery, level + 1)), 28, Theme.Sand, true), 16);
        }

        /// <summary>What a mastery level gives, e.g. "engine trail: Emerald, cores +5".</summary>
        static string Gifts(MasteryService mastery, int level)
        {
            string text = "";
            for (int id = 1; id <= mastery.CosmeticCount; id++)
            {
                var item = mastery.Get(id);
                if (item.masteryLevel == level) text += (text == "" ? "" : ", ") + CosmeticText.Full(item);
            }
            int cores = mastery.CoresAt(level);
            if (cores > 0) text += (text == "" ? "" : ", ") + Loc.Tr("mastery.cores", cores);
            return text == "" ? "—" : text;
        }

        static void Row(RectTransform host, float x, float y, CosmeticSlot slot, string titleKey, int ship, ShipLook look, MasteryService mastery,
            Cosmetic season, int tried, ShipSkin worn, Action<CosmeticSlot, int> choose)
        {
            const float Gap = 10f, H = 212f, Pad = 18f;
            const int Columns = 7;
            const float Inner = 984 - 2 * Pad;
            var panel = UiFactory.Art(host, x, y, 984, 286, MenuSprite.Panel).transform;
            UiFactory.Label(panel, Pad + 6, 8, 940, 46, Loc.Tr(titleKey), 32, Theme.Mint, true);

            var ids = new List<int>();
            for (int id = 0; id <= mastery.CosmeticCount; id++)
                if (id == 0 || mastery.Get(id).slot == slot && (mastery.Get(id).season == 0 || mastery.Get(id) == season || mastery.Owns(ship, id))) ids.Add(id);

            // Usually all fit. If not, the row scrolls: a tile cut in half shows that there are more,
            // and the chosen one is brought into view.
            float w = ids.Count <= Columns ? (Inner - Gap * (Columns - 1)) / Columns : (Inner - Gap * Columns) / (Columns + 0.5f);
            float length = ids.Count * (w + Gap) - Gap;
            var row = ids.Count <= Columns ? UiFactory.Node("Row", panel, Pad, 56, Inner, H) : UiFactory.ScrollView("Row", panel, Pad, 56, Inner, H, length, true);

            int trying = tried > 0 && mastery.Get(tried).slot == slot ? tried : -1;
            int center = ids.IndexOf(trying >= 0 ? trying : mastery.EquippedId(ship, slot));
            row.anchoredPosition += Vector2.left * Mathf.Clamp(center * (w + Gap) - (Inner - w) / 2, 0, Mathf.Max(0, length - Inner));
            for (int column = 0; column < ids.Count; column++)
            {
                int id = ids[column], chosen = id;
                var item = mastery.Get(id);
                bool equipped = mastery.EquippedId(ship, slot) == id, owned = mastery.Owns(ship, id);
                bool lit = trying >= 0 ? trying == id : equipped;
                UiFactory.Button(row, column * (w + Gap), 0, w, H, lit ? MenuSprite.Active : MenuSprite.Panel, () => choose(slot, chosen), out var tile);

                if (slot == CosmeticSlot.Paint) UiFactory.ShipIcon(tile, (w - 104) / 2, 22, 104, 104, look, item);
                else ShipPreview.Create(tile, new Vector2(w / 2, 48), 62, ship, look, new ShipSkin(worn.Paint, item));

                UiFactory.FitText(UiFactory.Label(tile, 8, 136, w - 16, 34, CosmeticText.Name(item), 24, Color.white, true, TextAnchor.MiddleCenter), 14);
                string note = equipped ? Loc.Tr("style.equipped")
                    : owned ? Loc.Tr("style.owned")
                    : item.cores > 0 ? Loc.Tr("style.price", item.cores)
                    : item.masteryLevel > 0 ? Loc.Tr("style.at_level", item.masteryLevel)
                    : item.season > 0 ? Loc.Tr("style.at_season")
                    : Loc.Tr("style.at_commander", item.commanderLevel);
                UiFactory.FitText(UiFactory.Label(tile, 8, 168, w - 16, 30, note, 21, equipped ? Theme.Mint : owned ? Theme.Muted : Theme.Sand, false, TextAnchor.MiddleCenter), 13);
                if (!owned) UiFactory.Art(tile, w - 44, 10, 34, 34, MenuSprite.Lock);
            }
        }

        static void Offer(RectTransform host, float x, float y, MasteryService mastery, Cosmetic item, int ship, int cores, BalanceConfig balance, UnityAction buy)
        {
            if (item == null)
            {
                var panel = UiFactory.Art(host, x, y, 984, 150, MenuSprite.Panel).transform;
                UiFactory.Label(panel, 30, 0, 924, 150, Loc.Tr("style.hint", balance.masteryXpPerMatch, balance.masteryXpWinBonus), 28, Theme.Muted, false, TextAnchor.MiddleCenter);
                return;
            }

            string title = CosmeticText.Full(item);
            if (item.cores > 0 && item.masteryLevel > 0) title += "  ·  " + Loc.Tr("style.or_free", item.masteryLevel);
            UiFactory.FitText(UiFactory.Label(host, x, y, 984, 50, title, 32, Color.white, true, TextAnchor.MiddleCenter), 18);

            bool affordable = item.cores > 0 && cores >= item.cores;
            string text = item.cores > 0 ? Loc.Tr("style.buy", item.cores, cores)
                : item.masteryLevel > 0 ? Loc.Tr("style.mastery_only", item.masteryLevel)
                : item.season > 0 ? Loc.Tr("style.season_only")
                : Loc.Tr("style.commander_only", item.commanderLevel);
            var button = UiFactory.TextButton(host, x, y + 58, 984, 122, affordable ? MenuSprite.Launch : MenuSprite.Panel, text, 36, affordable ? Theme.Ink : Theme.Muted, affordable ? buy : null);
            button.interactable = affordable;
            if (item.cores > 0 && !affordable)
                UiFactory.FitText(UiFactory.Label(host, x, y + 186, 984, 44, Loc.Tr("style.earn"), 26, Theme.Muted, false, TextAnchor.MiddleCenter), 16);
        }
    }
}
