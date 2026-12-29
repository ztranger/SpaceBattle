using System;
using UnityEngine;
using UnityEngine.Events;
using SpaceBattle.Core.Ships;
using SpaceBattle.Data;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    internal static class ShipDetailScreen
    {
        public static void Build(RectTransform host, ScreenLayout layout, GameContent content, ProfileService profiles, int id,
            UnityAction back, UnityAction upgrade, UnityAction addToDeck, UnityAction openStyle, UnityAction openStats)
        {
            bool wide = layout == ScreenLayout.Landscape;
            float x = wide ? 888 : 48;
            float extra = layout.ExtraHeight(host);
            float top = wide ? 238 + extra / 2 : 952 + extra;
            var def = content.Db.GetById(id);
            var p = profiles.Profile;
            int level = p.levels[id];
            bool unlocked = profiles.IsUnlocked(id);
            var stats = ShipStats.FromArchetype(def, level, 0, content.Balance.perLevelPercent, 0);
            bool maxed = level >= content.Balance.maxShipLevel;
            var next = unlocked && !maxed
                ? ShipStats.FromArchetype(def, level + 1, 0, content.Balance.perLevelPercent, 0) : stats;

            UiFactory.TextButton(host, 40, 40, 230, 82, MenuSprite.Panel, Loc.Tr("common.back"), 30, Color.white, back);
            UiFactory.Label(host, x, wide ? 44 : 144, 984, 108, ShipText.ShipName(def), 78, Color.white, true);
            UiFactory.Label(host, x + 4, wide ? 152 : 252, 980, 48, ShipText.RoleName(def.Role), 36, Theme.Mint, true);
            var paint = profiles.Mastery.Equipped(id, CosmeticSlot.Paint);
            float room = unlocked ? 110 : 0; // for the mastery strip under the ship
            if (wide) UiFactory.ShipIcon(host, 48, 152, 760, 880 + extra - room, content.Looks[id], paint);
            else
            {
                float width = Mathf.Min(984, 616 + extra);
                UiFactory.ShipIcon(host, (host.rect.width - width) / 2, 306, width, 616 + extra - room, content.Looks[id], paint);
            }
            if (unlocked)
            {
                const float StatsW = 210f;
                float stripY = (wide ? 940 : 836) + extra, stripW = (wide ? 760 : 984) - StatsW - 12;
                Mastery(host, 48, stripY, stripW, profiles.Mastery, id, openStyle);
                UiFactory.Button(host, 60 + stripW, stripY, StatsW, 98, MenuSprite.Active, openStats, out var button);
                UiFactory.FitText(UiFactory.Label(button, 14, 0, StatsW - 28, 98, Loc.Tr("stats.open"), 32, Theme.Mint, true, TextAnchor.MiddleCenter), 18);
            }

            UiFactory.Art(host, x, top, 984, 494, MenuSprite.Panel);
            UiFactory.Label(host, x + 38, top + 24, 908, 60, Loc.Tr("detail.level_squad", level, content.Balance.maxShipLevel, def.SquadSize), 36, Color.white, true);
            Stat(host, x + 32, top + 108, MenuSprite.Hull, "detail.hull", stats.Health, next.Health - stats.Health);
            Stat(host, x + 344, top + 108, MenuSprite.Damage, "detail.damage", stats.Damage, next.Damage - stats.Damage);
            Stat(host, x + 656, top + 108, MenuSprite.Range, "detail.range", Mathf.RoundToInt(def.Range));
            UiFactory.Label(host, x + 38, top + 264, 908, 80, Loc.Tr("detail.counters", ShipText.RoleName(RoleCounters.Prey(def.Role)), ShipText.RoleName(RoleCounters.Predator(def.Role))), 28, Theme.Mint);
            UiFactory.Label(host, x + 38, top + 354, 908, 108, ShipText.ShipDescription(def), 32, Theme.Muted, false, TextAnchor.UpperLeft);

            float buttons = (wide ? 772 : 1540) + extra;
            if (!unlocked)
            {
                UiFactory.Art(host, x, buttons, 984, 228, MenuSprite.Panel);
                UiFactory.Art(host, x + 34, buttons + 46, 136, 136, MenuSprite.Lock);
                UiFactory.Label(host, x + 194, buttons + 14, 748, 200, Loc.Tr("detail.locked", def.UnlockTrophies, p.peakTrophies), 32, Theme.Sand, true);
                return;
            }

            int cost = profiles.UpgradeCost(id);
            string upgradeText = maxed ? Loc.Tr("cmd.max") : Loc.Tr("detail.upgrade", cost, p.credits);
            Action(host, x, buttons, upgradeText, upgrade, !maxed && p.credits >= cost, MenuSprite.Launch);
            bool inDeck = Array.IndexOf(p.deck, id) >= 0;
            Action(host, x, buttons + 144, Loc.Tr(inDeck ? "detail.in_deck" : "detail.add_to_deck"), addToDeck, !inDeck, MenuSprite.Confirm);
        }

        static void Mastery(Transform host, float x, float y, float w, MasteryService mastery, int id, UnityAction open)
        {
            UiFactory.Button(host, x, y, w, 98, MenuSprite.Active, open, out var strip);
            UiFactory.Art(strip, 14, 9, 80, 80, MenuSprite.Commander);
            UiFactory.FitText(UiFactory.Label(strip, 106, 10, w - 266, 42, Loc.Tr("mastery.level", mastery.Level(id), mastery.MaxLevel), 28, Color.white, true), 18);
            UiFactory.Bar(strip, 106, 58, w - 266, 18, mastery.Ratio(id));
            UiFactory.FitText(UiFactory.Label(strip, w - 150, 0, 100, 98, Loc.Tr("style.open"), 32, Theme.Mint, true, TextAnchor.MiddleRight), 20);
            UiFactory.Label(strip, w - 44, 0, 24, 98, "›", 40, Theme.Mint, true, TextAnchor.MiddleCenter);
        }

        static void Stat(Transform host, float x, float y, MenuSprite icon, string label, int value, int gain = 0)
        {
            UiFactory.Art(host, x, y, 296, 136, MenuSprite.Active);
            UiFactory.Art(host, x + 16, y + 24, 88, 88, icon);
            UiFactory.Label(host, x + 118, y + 18, 168, 40, Loc.Tr(label), 26, Theme.Muted);
            UiFactory.FitText(UiFactory.Label(host, x + 118, y + 58, gain > 0 ? 88 : 160, 56, value.ToString(), 42, Color.white, true), 22);
            if (gain > 0)
                UiFactory.FitText(UiFactory.Label(host, x + 208, y + 60, 74, 54, "+" + gain, 30, Theme.Mint, true), 18);
        }

        static void Action(RectTransform host, float x, float y, string text, UnityAction onClick, bool enabled, MenuSprite art)
        {
            var btn = UiFactory.TextButton(host, x, y, 984, 122, enabled ? art : MenuSprite.Panel, text, 36, enabled ? Theme.Ink : Theme.Muted, enabled ? onClick : null);
            btn.interactable = enabled;
        }
    }
}
