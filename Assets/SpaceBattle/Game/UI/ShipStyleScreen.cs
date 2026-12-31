using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using SpaceBattle.Data;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Mastery of one ship and its looks: paints and engine trails to put on, try on or buy.</summary>
    internal static class ShipStyleScreen
    {
        const TextAnchor Center = TextAnchor.MiddleCenter;
        const float Gap = 16f;
        const float TileHeight = 248f;

        public static void Build(RectTransform host, ScreenLayout layout, GameContent content, ProfileService profiles, int ship,
            CosmeticSlot slot, int tried, Action<CosmeticSlot> showSlot, Action<int> choose, UnityAction buy, UnityAction back)
        {
            bool wide = layout == ScreenLayout.Landscape;
            float extra = layout.ExtraHeight(host);
            var mastery = profiles.Mastery;
            var item = mastery.Get(tried);
            var worn = ShipSkin.Of(profiles, ship);
            var shown = new ShipSkin(item?.slot == CosmeticSlot.Paint ? item : worn.Paint,
                item?.slot == CosmeticSlot.Trail ? item : worn.Trail);
            string subtitle = item != null ? Loc.Tr("style.preview", CosmeticText.Full(item)) : null;
            float room = 32 + (wide ? 0 : Mathf.Min(160, extra * .36f));
            var hero = ShipSummary.Build(host, layout, content, profiles, ship, back, Loc.Tr("style.title"),
                MenuSprite.Cores, profiles.Profile.cores, room, shown, subtitle);
            Mastery(hero, mastery, ship);

            float w = wide ? 912 : 984;
            float top = (wide ? 144 : 998) + extra * (wide ? .5f : .72f);
            var menu = UiFactory.Node("Looks", host, wide ? 960 : 48, top, w, 884);
            Tab(0, CosmeticSlot.Paint, "style.paint");
            Tab((w + Gap) / 2, CosmeticSlot.Trail, "style.trail");
            Gallery(menu, content.Looks[ship], profiles, ship, slot, tried, worn, choose);
            Offer(menu, item, profiles.Profile.cores, content.Balance, mastery.IsMax(ship), worn, buy, () => showSlot(slot));

            void Tab(float x, CosmeticSlot kind, string key)
            {
                bool active = slot == kind;
                UiFactory.TextButton(menu, x, 0, (w - Gap) / 2, 96, active ? MenuSprite.Active : MenuSprite.Panel,
                    Loc.Tr(key), 36, active ? Theme.Mint : Theme.Muted, () => showSlot(kind));
            }
        }

        static void Mastery(RectTransform hero, MasteryService mastery, int ship)
        {
            int level = mastery.Level(ship);
            bool max = mastery.IsMax(ship);
            var panel = UiFactory.Art(hero, 30, hero.rect.height + 24, 900, 174, MenuSprite.Panel).rectTransform;
            UiFactory.Art(panel, 22, 23, 128, 128, MenuSprite.Commander);
            float top = max ? 38 : 14;
            UiFactory.Label(panel, 172, top, 406, 52, Loc.Tr("mastery.level", level, mastery.MaxLevel), 36, Color.white, true);
            string xp = max ? Loc.Tr("cmd.max") : Loc.Tr("mastery.xp", mastery.XpIntoLevel(ship), mastery.XpForNext(ship));
            UiFactory.FitText(UiFactory.Label(panel, 578, top, 286, 52, xp, 30, Theme.Muted, false, TextAnchor.MiddleRight), 22);
            UiFactory.Bar(panel, 172, top + 64, 692, 18, mastery.Ratio(ship));
            if (!max)
                UiFactory.FitText(UiFactory.Label(panel, 172, 106, 692, 52, Loc.Tr("mastery.next", level + 1, Gifts(mastery, level + 1)),
                    30, Theme.Sand, true), 20);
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

        static void Gallery(RectTransform menu, ShipLook look, ProfileService profiles, int ship, CosmeticSlot slot,
            int tried, ShipSkin worn, Action<int> choose)
        {
            var mastery = profiles.Mastery;
            var ids = new List<int> { 0 };
            for (int id = 1; id <= mastery.CosmeticCount; id++)
            {
                var item = mastery.Get(id);
                if (item.slot != slot) continue;
                if (item.season == 0 || item == profiles.Season.Look || mastery.Owns(ship, id)) ids.Add(id);
            }

            // Past season paints remain available after the season ends.
            int columns = slot == CosmeticSlot.Paint ? 4 : 3;
            int rows = (ids.Count + columns - 1) / columns;
            int equipped = mastery.EquippedId(ship, slot);
            float width = menu.rect.width - (rows > 2 ? 22 : 0);
            float step = TileHeight + Gap;
            float height = 2 * step - Gap;
            float w = (width + Gap) / columns - Gap;
            var grid = rows > 2 ? UiFactory.ScrollView("Gallery", menu, 0, 116, width, height, rows * step - Gap)
                : UiFactory.Node("Gallery", menu, 0, 116, width, height);
            if (rows > 2)
            {
                int selected = ids.IndexOf(tried > 0 ? tried : equipped) / columns;
                float position = Mathf.Clamp01((selected - 1f) / (rows - 2));
                grid.anchoredPosition = Vector2.up * (position * (rows - 2) * step);
                var track = UiFactory.Panel(menu, width + 12, 116, 10, height, Theme.Raised).rectTransform;
                float thumbHeight = height * height / grid.rect.height;
                var thumb = UiFactory.Panel(track, 0, 0, 10, thumbHeight, Theme.Mint).rectTransform;
                void MoveThumb(float progress) => thumb.anchoredPosition = Vector2.down * (progress * (height - thumbHeight));
                MoveThumb(position);
                grid.GetComponentInParent<ScrollRect>().onValueChanged.AddListener(value => MoveThumb(1 - value.y));
            }

            for (int i = 0; i < ids.Count; i++)
            {
                int id = ids[i];
                var item = mastery.Get(id);
                bool current = equipped == id, preview = tried > 0 && id == tried;
                var surface = current || preview ? MenuSprite.Active : MenuSprite.Panel;
                UiFactory.Button(grid, i % columns * (w + Gap), i / columns * step, w, TileHeight,
                    surface, () => choose(id), out var tile);
                if (preview || current)
                    tile.GetComponent<Image>().sprite = MenuSkin.Surface(profiles.Profile.shipArtStyle, surface,
                        preview ? Theme.Sand : Theme.Mint);
                if (slot == CosmeticSlot.Paint)
                {
                    Color tint = item != null ? (Color)item.color : Theme.Ice;
                    MenuSkin.Glow(tile, w / 2, 80, w, 160, new Color(tint.r, tint.g, tint.b, .35f));
                    UiFactory.ShipIcon(tile, w / 2 - 68, 10, 136, 136, look, item);
                }
                else
                {
                    var mini = ShipPreview.Create(tile, new Vector2(w / 2 + 38, 68), 104, ship, look, new ShipSkin(worn.Paint, item));
                    mini.transform.localRotation = Quaternion.Euler(0, 0, -64);
                }

                UiFactory.FitText(UiFactory.Label(tile, 10, 146, w - 20, 46, CosmeticText.Name(item), 34,
                    preview ? Theme.Sand : Color.white, true, Center), 23);
                if (mastery.Owns(ship, id))
                {
                    UiFactory.FitText(UiFactory.Label(tile, 8, 192, w - 16, 44, Loc.Tr(current ? "style.equipped" : "style.owned"),
                        28, current ? Theme.Mint : Theme.Muted, true, Center), 20);
                }
                else if (item.cores > 0)
                {
                    UiFactory.Art(tile, w / 2 - 46, 191, 44, 44, MenuSprite.Cores);
                    UiFactory.Label(tile, w / 2 + 4, 190, w / 2 - 12, 46, item.cores.ToString(), 30, Theme.Sand, true);
                }
                else
                {
                    UiFactory.Art(tile, w - 48, 12, 36, 36, MenuSprite.Lock);
                    string note = item.masteryLevel > 0 ? Loc.Tr("style.at_level", item.masteryLevel)
                        : item.season > 0 ? Loc.Tr("style.at_season") : Loc.Tr("style.at_commander", item.commanderLevel);
                    UiFactory.FitText(UiFactory.Label(tile, 8, 192, w - 16, 44, note, 27, Theme.Sand, false, Center), 19);
                }
            }
        }

        static void Offer(RectTransform menu, Cosmetic item, int cores, BalanceConfig balance, bool max, ShipSkin worn,
            UnityAction buy, UnityAction cancel)
        {
            float w = menu.rect.width;
            if (item == null)
            {
                string installed = Loc.Tr("style.current", CosmeticText.Name(worn.Paint), CosmeticText.Name(worn.Trail));
                UiFactory.FitText(UiFactory.Label(menu, 0, 662, w, 64, installed, 36, Color.white, true, Center), 25);
                UiFactory.Label(menu, 0, 730, w, 54, Loc.Tr("style.hint"), 30, Theme.Muted, false, Center);
                if (!max)
                    UiFactory.FitText(UiFactory.Label(menu, 0, 798, w, 56, Loc.Tr("style.xp", balance.masteryXpPerMatch,
                        balance.masteryXpWinBonus), 30, Theme.Ice, false, Center), 22);
                return;
            }

            if (item.cores <= 0)
            {
                string unlock = item.masteryLevel > 0 ? Loc.Tr("style.mastery_only", item.masteryLevel)
                    : item.season > 0 ? Loc.Tr("style.season_only") : Loc.Tr("style.commander_only", item.commanderLevel);
                UiFactory.FitText(UiFactory.Label(menu, 0, 656, w, 68, unlock, 36, Theme.Sand, true, Center), 25);
                UiFactory.TextButton(menu, 0, 752, w, 116, MenuSprite.Panel, Loc.Tr("style.cancel"), 36, Color.white, cancel);
                return;
            }

            bool ready = cores >= item.cores;
            string note = item.masteryLevel > 0 ? Loc.Tr("style.or_free", item.masteryLevel) : Loc.Tr("style.ship_only");
            UiFactory.FitText(UiFactory.Label(menu, 0, 640, w, 62, note, 32, Theme.Sand, true, Center), 22);
            UiFactory.TextButton(menu, 0, 712, 252, 120, MenuSprite.Panel, Loc.Tr("style.cancel"), 34, Color.white, cancel);
            var button = UiFactory.Button(menu, 268, 712, w - 268, 120, ready ? MenuSprite.Launch : MenuSprite.Panel,
                ready ? buy : null, out var panel);
            button.interactable = ready;
            float width = panel.rect.width;
            Color color = ready ? Theme.Ink : Theme.Muted;
            string action = Loc.Tr(ready ? "style.buy" : "style.short");
            UiFactory.FitText(UiFactory.Label(panel, 46, 0, width - 236, 120, action, 38, color, true, Center), 24);
            UiFactory.Art(panel, width - 184, 28, 64, 64, MenuSprite.Cores);
            int amount = ready ? item.cores : item.cores - cores;
            UiFactory.Label(panel, width - 110, 0, 84, 120, amount.ToString(), 40, color, true);
            if (!ready)
                UiFactory.FitText(UiFactory.Label(menu, 0, 842, w, 42, Loc.Tr("style.earn"), 28, Theme.Muted, false, Center), 19);
        }
    }
}
