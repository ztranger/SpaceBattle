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
        const TextAnchor Center = TextAnchor.MiddleCenter;

        public static void Build(RectTransform host, ScreenLayout layout, GameContent content, ProfileService profiles, int id,
            UnityAction back, UnityAction upgrade, UnityAction addToDeck, UnityAction openStyle, UnityAction openStats)
        {
            var def = content.Db.GetById(id);
            var p = profiles.Profile;
            int level = p.levels[id];
            bool unlocked = profiles.IsUnlocked(id);
            bool maxed = level >= content.Balance.maxShipLevel;
            bool wide = layout == ScreenLayout.Landscape;
            float extra = layout.ExtraHeight(host);

            float extraRoom = (unlocked ? 60 : 180) + (wide ? 0 : Mathf.Min(160, extra * .36f));
            var hero = ShipSummary.Build(host, layout, content, profiles, id, back, Loc.Tr("detail.title"),
                MenuSprite.Credits, p.credits, extraRoom);
            UiFactory.FitText(UiFactory.Label(hero, 28, hero.rect.height + 6, 904, 62, ShipText.ShipDescription(def),
                32, Theme.Muted, false, Center), 24);
            if (unlocked) Links(hero, profiles.Mastery, id, openStyle, openStats);

            float w = wide ? 912 : 984;
            float top = (wide ? 154 : 1034) + extra * (wide ? .5f : .72f);
            var details = UiFactory.Node("ShipDetails", host, wide ? 960 : 48, top, w, 840);
            Attributes(details, def, content.Balance, level, unlocked && !maxed);
            Matchups(details, content, def.Role);

            if (!unlocked)
            {
                Unlock(details, p.peakTrophies, def.UnlockTrophies);
                return;
            }

            if (maxed) Status(details, 552, Loc.Tr("cmd.max"), Theme.Sand);
            else Upgrade(details, level, profiles.UpgradeCost(id), p.credits, upgrade);

            if (Array.IndexOf(p.deck, id) >= 0) Status(details, 706, Loc.Tr("detail.in_deck"), Theme.Mint);
            else UiFactory.TextButton(details, 0, 706, w, 134, MenuSprite.Confirm, Loc.Tr("detail.add_to_deck"), 42, Theme.Ink, addToDeck);
        }

        static void Links(RectTransform hero, MasteryService mastery, int id, UnityAction style, UnityAction stats)
        {
            float y = hero.rect.height + 98;
            UiFactory.Button(hero, 20, y, 582, 116, MenuSprite.Panel, style, out var strip);
            UiFactory.Art(strip, 18, 14, 88, 88, MenuSprite.Commander);
            UiFactory.FitText(UiFactory.Label(strip, 122, 16, 286, 46, Loc.Tr("mastery.level", mastery.Level(id), mastery.MaxLevel),
                30, Color.white, true), 22);
            UiFactory.Bar(strip, 122, 74, 286, 14, mastery.Ratio(id));
            UiFactory.Label(strip, 416, 0, 132, 116, Loc.Tr("style.open"), 32, Theme.Mint, true, Center);
            UiFactory.Label(strip, 540, 0, 32, 116, "›", 44, Theme.Mint, true, Center);

            UiFactory.Button(hero, 620, y, 320, 116, MenuSprite.Panel, stats, out var record);
            UiFactory.Label(record, 12, 0, 258, 116, Loc.Tr("stats.open"), 32, Theme.Mint, true, Center);
            UiFactory.Label(record, 266, 0, 40, 116, "›", 44, Theme.Mint, true, Center);
        }

        static void Attributes(RectTransform parent, ShipDefinition def, BalanceConfig balance, int level, bool canImprove)
        {
            float w = parent.rect.width;
            var panel = UiFactory.Art(parent, 0, 0, w, 340, MenuSprite.Panel).rectTransform;
            UiFactory.Label(panel, 36, 16, w / 2, 60, Loc.Tr("cmd.level", level, balance.maxShipLevel), 40, Color.white, true);
            UiFactory.Label(panel, w / 2, 16, w / 2 - 36, 60, Loc.Tr("detail.squad", def.SquadSize), 34, Theme.Ice, true, TextAnchor.MiddleRight);
            UiFactory.Bar(panel, 36, 90, w - 72, 12, (float)level / balance.maxShipLevel);

            var stats = ShipStats.FromArchetype(def, level, 0, balance.perLevelPercent, 0);
            var next = canImprove ? ShipStats.FromArchetype(def, level + 1, 0, balance.perLevelPercent, 0) : stats;
            Stat(0, MenuSprite.Hull, "detail.hull", stats.Health, next.Health - stats.Health);
            Stat(1, MenuSprite.Damage, "detail.damage", stats.Damage, next.Damage - stats.Damage);
            Stat(2, MenuSprite.Range, "detail.range", Mathf.RoundToInt(def.Range));

            void Stat(int index, MenuSprite icon, string label, int value, int gain = 0)
            {
                float column = (w - 48) / 3;
                float x = 24 + index * column;
                if (index > 0) UiFactory.Panel(panel, x - 1, 142, 2, 158, Theme.Raised);
                UiFactory.Art(panel, x + column / 2 - 44, 120, 88, 88, icon);
                UiFactory.Label(panel, x, 206, column, 46, Loc.Tr(label), 32, Theme.Muted, false, Center);
                var number = UiFactory.Label(panel, x, 250, column, 70, AchievementText.Number(value), 54, Color.white, true, Center);
                if (gain <= 0) return;
                var bonus = UiFactory.Label(panel, x, 256, column, 64, "+" + gain, 36, Theme.Mint, true);
                float bonusWidth = bonus.preferredWidth + 14;
                number.rectTransform.sizeDelta = new Vector2(column - bonusWidth, 70);
                bonus.rectTransform.anchoredPosition = new Vector2(x + (column - bonusWidth + number.preferredWidth) / 2 + 14, -256);
                bonus.rectTransform.sizeDelta = new Vector2(bonusWidth, 64);
            }
        }

        static void Matchups(RectTransform parent, GameContent content, ShipRole role)
        {
            float w = parent.rect.width;
            var panel = UiFactory.Art(parent, 0, 360, w, 164, MenuSprite.Panel).rectTransform;
            UiFactory.Panel(panel, w / 2 - 1, 28, 2, 108, Theme.Raised);
            Matchup(0, RoleCounters.Prey(role), "detail.strong", Theme.Mint);
            Matchup(w / 2, RoleCounters.Predator(role), "detail.weak", Theme.Enemy);

            void Matchup(float x, ShipRole other, string label, Color tint)
            {
                MenuSkin.Glow(panel, x + 84, 82, 166, 160, new Color(tint.r, tint.g, tint.b, .26f));
                foreach (var ship in content.Db.Ships)
                {
                    if (ship == null || ship.Role != other) continue;
                    UiFactory.ShipIcon(panel, x + 24, 22, 120, 120, content.Looks[ship.Id]);
                    break;
                }
                UiFactory.Label(panel, x + 162, 26, w / 2 - 182, 50, Loc.Tr(label), 30, tint, true);
                UiFactory.FitText(UiFactory.Label(panel, x + 162, 76, w / 2 - 182, 60, ShipText.RoleName(other), 38, Color.white, true), 24);
            }
        }

        static void Upgrade(RectTransform parent, int level, int cost, int credits, UnityAction upgrade)
        {
            float w = parent.rect.width;
            bool ready = credits >= cost;
            var button = UiFactory.Button(parent, 0, 552, w, 134, ready ? MenuSprite.Launch : MenuSprite.Panel,
                ready ? upgrade : null, out var row);
            button.interactable = ready;
            Color color = ready ? Theme.Ink : Theme.Muted;
            UiFactory.Label(row, 72, ready ? 0 : 12, w - 340, ready ? 134 : 60, Loc.Tr("detail.upgrade", level + 1), 42, color, true);
            if (!ready)
                UiFactory.Label(row, 72, 74, w - 340, 44, Loc.Tr("detail.short", AchievementText.Number(cost - credits)), 30, Theme.Sand);
            UiFactory.Art(row, w - 256, 30, 74, 74, MenuSprite.Credits);
            UiFactory.FitText(UiFactory.Label(row, w - 170, 0, 118, 134, AchievementText.Number(cost), 46, color, true), 24);
        }

        static void Status(RectTransform parent, float y, string text, Color color)
        {
            float w = parent.rect.width;
            UiFactory.Label(parent, 0, y, w, 134, text, 38, color, true, Center);
            UiFactory.Panel(parent, 60, y + 66, 150, 2, Theme.Raised);
            UiFactory.Panel(parent, w - 210, y + 66, 150, 2, Theme.Raised);
        }

        static void Unlock(RectTransform parent, int peak, int target)
        {
            float w = parent.rect.width;
            var panel = UiFactory.Art(parent, 0, 552, w, 288, MenuSprite.Panel).rectTransform;
            UiFactory.Art(panel, 36, 60, 160, 160, MenuSprite.Lock);
            UiFactory.Label(panel, 226, 36, w - 254, 70, Loc.Tr("detail.locked", target), 42, Theme.Sand, true);
            UiFactory.Label(panel, 226, 126, w - 468, 52, Loc.Tr("detail.peak"), 32, Theme.Muted);
            UiFactory.Label(panel, w - 246, 126, 202, 52, Loc.Tr("daily.progress", peak, target), 36, Color.white, true, TextAnchor.MiddleRight);
            UiFactory.Bar(panel, 226, 200, w - 270, 20, (float)peak / target);
        }
    }
}
