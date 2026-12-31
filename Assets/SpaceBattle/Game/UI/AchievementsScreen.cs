using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using SpaceBattle.Data;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>One star per rewarded tier, including the achievements of individual ships.</summary>
    internal static class AchievementsScreen
    {
        const TextAnchor Center = TextAnchor.MiddleCenter;
        const float Gap = 16f;

        public static void Build(RectTransform host, ScreenLayout layout, GameContent content, ProfileService profiles,
            UnityAction personal, UnityAction fleet, UnityAction back)
        {
            Header(host, "ach.title", profiles, back);
            var service = profiles.Achievements;
            int paid = service.TiersPaid, total = service.TiersTotal;
            bool wide = layout == ScreenLayout.Landscape;
            float top = (wide ? 132 : 174) + layout.ExtraHeight(host) * (wide ? .5f : .32f);
            var hero = UiFactory.Node("Achievements", host, wide ? 20 : 60, top, 960, 820);
            Medal(hero, wide, paid, total);

            const float height = 714;
            float w = wide ? 842 : 944;
            float y = (host.rect.height + (wide ? 104 : top + 820) - height) / 2;
            var menu = UiFactory.Node("Sections", host, wide ? 1004 : 68, y, w, height);
            Closest(menu, content, profiles, paid == total);
            int own = profiles.Profile.career.paid.Sum(), ownTotal = service.All.Sum(a => a.Tiers);
            var player = Section(menu, 326, "ach.personal", own, ownTotal, personal);
            UiFactory.Art(player, 34, 24, 136, 136, MenuSprite.Duel);
            var ships = Section(menu, 530, "ach.fleet", paid - own, total - ownTotal, fleet);
            int id = profiles.Profile.deck[0];
            UiFactory.ShipIcon(ships, 34, 24, 136, 136, content.Looks[id], profiles.Mastery.Equipped(id, CosmeticSlot.Paint));
        }

        static void Header(RectTransform host, string key, ProfileService profiles, UnityAction back)
        {
            float w = host.rect.width;
            UiFactory.TextButton(host, 40, 40, 230, 82, MenuSprite.Panel, Loc.Tr("common.back"), 30, Color.white, back);
            UiFactory.FitText(UiFactory.Label(host, 288, 34, w - 576, 94, Loc.Tr(key), 54, Color.white, true, Center), 30);
            UiFactory.Art(host, w - 116, 46, 70, 70, MenuSprite.Cores);
            UiFactory.FitText(UiFactory.Label(host, w - 274, 40, 150, 82, AchievementText.Number(profiles.Profile.cores),
                38, Theme.Sand, true, TextAnchor.MiddleRight), 21);
        }

        static void Medal(RectTransform hero, bool wide, int paid, int total)
        {
            MenuSkin.Glow(hero, 480, 244, 960, 580, new Color(.02f, .8f, .94f, .52f));
            var lights = UiFactory.Graphic<ResultLights>("Sparks", hero, 0, 76, 960, 350);
            lights.material = ShipMaterials.Glow;
            lights.color = Theme.Sand;
            float size = wide ? 408 : 450;
            UiFactory.Art(hero, 480 - size / 2, 242 - size / 2, size, size, MenuSprite.Achievements);
            UiFactory.Label(hero, 0, 468, 960, 114, Loc.Tr("daily.progress", paid, total), 96, Theme.Sand, true, Center);
            UiFactory.Label(hero, 0, 590, 960, 64, Loc.Tr("ach.stars"), 40, Color.white, true, Center);
            UiFactory.Bar(hero, 68, 686, 824, 20, (float)paid / Mathf.Max(1, total));
            UiFactory.FitText(UiFactory.Label(hero, 36, 738, 888, 58, Loc.Tr("ach.hint"), 32, Theme.Muted, false, Center), 23);
        }

        static RectTransform Section(RectTransform menu, float y, string key, int paid, int total, UnityAction open)
        {
            float w = menu.rect.width;
            UiFactory.Button(menu, 0, y, w, 184, MenuSprite.Panel, open, out var row);
            UiFactory.FitText(UiFactory.Label(row, 198, 29, w - 290, 66, Loc.Tr(key), 44, Color.white, true), 30);
            UiFactory.Label(row, 198, 98, w - 290, 52, Loc.Tr("ach.tiers", paid, total), 33, Theme.Muted);
            UiFactory.Label(row, w - 96, 0, 80, 174, "›", 74, Theme.Ice, false, Center);
            return row;
        }

        // Compare progress toward each next unpaid tier. Keep the catalogue order for ties.
        static void Closest(RectTransform menu, GameContent content, ProfileService profiles, bool complete)
        {
            var service = profiles.Achievements;
            Achievement best = null;
            int tier = 0, ship = -1;
            long value = 0;
            float ratio = -1;
            void Consider(Achievement a, int paid, long current, int id)
            {
                if (paid >= a.Tiers) return;
                float progress = Mathf.Clamp01((float)current / a.targets[paid]);
                if (progress <= ratio) return;
                best = a;
                tier = paid;
                ship = id;
                value = current;
                ratio = progress;
            }

            for (int i = 0; i < service.All.Count; i++)
            {
                var a = service.All[i];
                Consider(a, service.Paid(i), service.Value(a.metric), -1);
            }
            foreach (var def in content.Db.Ships)
            {
                int id = def.Id;
                if (!profiles.IsUnlocked(id)) continue;
                for (int i = 0; i < service.OfShip.Count; i++)
                {
                    var a = service.OfShip[i];
                    Consider(a, service.Paid(i, id), service.Value(a.metric, id), id);
                }
            }

            float w = menu.rect.width;
            var card = UiFactory.Art(menu, 0, 0, w, 304, MenuSprite.Panel).rectTransform;
            if (best == null)
            {
                UiFactory.Art(card, (w - 144) / 2, 28, 144, 144, complete ? MenuSprite.Trophy : MenuSprite.Lock);
                UiFactory.FitText(UiFactory.Label(card, 32, 182, w - 64, 82, Loc.Tr(complete ? "ach.complete" : "ach.unlock"),
                    46, Theme.Sand, true, Center), 28);
                return;
            }

            int target = best.targets[tier];
            UiFactory.Label(card, 40, 24, w - 262, 52, Loc.Tr(value >= target ? "ach.pending" : "ach.closest"), 33, Theme.Mint, true);
            AchievementRow.Prize(card, w - 36, 50, best.cores[tier], 60);
            string title = AchievementText.Name(best);
            if (ship >= 0) title = ShipText.ShipName(content.Db.GetById(ship)) + " · " + title;
            UiFactory.FitText(UiFactory.Label(card, 40, 82, w - 80, 68, title, 48, Color.white, true), 30);
            UiFactory.FitText(UiFactory.Label(card, 40, 152, w - 80, 54, AchievementText.Goal(best), 33, Theme.Muted), 24);
            UiFactory.Bar(card, 40, 244, w - 320, 16, ratio);
            string progress = Loc.Tr("daily.progress", AchievementText.Number(value), AchievementText.Number(target));
            UiFactory.FitText(UiFactory.Label(card, w - 268, 220, 228, 64, progress, 34, Color.white, true, TextAnchor.MiddleRight), 22);
        }

        // Keep the text and ship silhouettes readable if more rows are added to the catalogue.
        static RectTransform Grid(RectTransform host, int count, int columns, out float w, out float h)
        {
            float width = host.rect.width - 96, height = host.rect.height - 212;
            int rows = Mathf.Max(1, (count + columns - 1) / columns);
            w = (width + Gap) / columns - Gap;
            h = Mathf.Max(AchievementRow.Height, (height + Gap) / rows - Gap);
            float length = rows * (h + Gap) - Gap;
            return length > height + 1 ? UiFactory.ScrollView("Grid", host, 48, 164, width, height, length)
                : UiFactory.Node("Grid", host, 48, 164, width, height);
        }

        public static void Personal(RectTransform host, ScreenLayout layout, ProfileService profiles, UnityAction back)
        {
            Header(host, "ach.personal", profiles, back);
            var service = profiles.Achievements;
            int columns = layout == ScreenLayout.Landscape ? 2 : 1;
            var grid = Grid(host, service.All.Count, columns, out float w, out float h);
            for (int i = 0; i < service.All.Count; i++)
            {
                var a = service.All[i];
                AchievementRow.Create(grid, i % columns * (w + Gap), i / columns * (h + Gap), w,
                    a, service.Value(a.metric), service.Paid(i), h - AchievementRow.Height);
            }
        }

        public static void Fleet(RectTransform host, ScreenLayout layout, GameContent content, ProfileService profiles,
            Action<int> open, UnityAction back)
        {
            Header(host, "ach.fleet", profiles, back);
            int columns = layout == ScreenLayout.Landscape ? 3 : 2;
            var grid = Grid(host, content.Db.Count, columns, out float w, out float h);
            int total = profiles.Achievements.OfShip.Sum(a => a.Tiers);
            int i = 0;
            foreach (var def in content.Db.Ships)
            {
                int id = def.Id;
                bool unlocked = profiles.IsUnlocked(id);
                var tile = UiFactory.Art(grid, i % columns * (w + Gap), i / columns * (h + Gap), w, h, MenuSprite.Panel);
                i++;
                var card = tile.rectTransform;
                var icon = UiFactory.ShipIcon(card, 18, h / 2 - 72, 144, 144, content.Looks[id], profiles.Mastery.Equipped(id, CosmeticSlot.Paint));
                UiFactory.FitText(UiFactory.Label(card, 178, h / 2 - 62, w - 246, 60, ShipText.ShipName(def), 38,
                    unlocked ? Color.white : Theme.Muted, true), 24);
                if (unlocked)
                {
                    UiFactory.MakeButton(tile, () => open(id));
                    int paid = profiles.Achievements.Stats(id).paid.Sum();
                    AchievementRow.DrawStar(card, 176, h / 2 + 10, 44, true);
                    UiFactory.Label(card, 230, h / 2 + 8, w - 304, 50, Loc.Tr("daily.progress", paid, total), 32, Theme.Sand, true);
                    UiFactory.Label(card, w - 66, 0, 54, h - 10, "›", 60, Theme.Ice, false, Center);
                }
                else
                {
                    icon.color = new Color(.5f, .58f, .72f);
                    UiFactory.Art(card, w - 70, h / 2 - 30, 56, 56, MenuSprite.Lock);
                    UiFactory.FitText(UiFactory.Label(card, 178, h / 2 + 8, w - 250, 50, Loc.Tr("ship.locked", def.UnlockTrophies), 26, Theme.Muted), 18);
                }
            }
        }
    }
}
