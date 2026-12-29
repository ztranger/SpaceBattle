using UnityEngine;
using UnityEngine.Events;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>The player's own achievements. Those of each ship are on its statistics screen.</summary>
    internal static class AchievementsScreen
    {
        public static void Build(RectTransform host, ScreenLayout layout, ProfileService profiles, UnityAction back)
        {
            // Portrait: one column. Landscape: two.
            bool wide = layout == ScreenLayout.Landscape;
            var service = profiles.Achievements;
            float right = wide ? 1872 : 1032;

            UiFactory.TextButton(host, 40, 40, 230, 82, MenuSprite.Panel, Loc.Tr("common.back"), 30, Color.white, back);
            UiFactory.Label(host, right - 400, 40, 400, 82, Loc.Tr("daily.cores", profiles.Profile.cores), 32, Theme.Sand, true, TextAnchor.MiddleRight);
            UiFactory.Label(host, wide ? 310 : 48, wide ? 36 : 136, 800, 90, Loc.Tr("ach.title"), wide ? 60 : 68, Color.white, true);

            int tiers = 0;
            foreach (var a in service.OfShip) tiers += a.Tiers;
            UiFactory.FitText(UiFactory.Label(host, 48, wide ? 136 : 226, wide ? 560 : 984, 44, Loc.Tr("ach.tiers", service.TiersPaid, service.TiersTotal), 30, Theme.Mint, true), 20);
            UiFactory.Label(host, wide ? 620 : 48, wide ? 136 : 270, right - (wide ? 620 : 48), wide ? 44 : 76, Loc.Tr("ach.hint", tiers), wide ? 24 : 26, Theme.Muted, false, wide ? TextAnchor.MiddleRight : TextAnchor.UpperLeft);

            const float Gap = 14f;
            int columns = wide ? 2 : 1;
            float top = wide ? 212 : 356, w = (right - 48 - Gap * (columns - 1)) / columns;
            int rows = (service.All.Count + columns - 1) / columns;
            float extra = layout.ExtraHeight(host) / Mathf.Max(1, rows);
            for (int i = 0; i < service.All.Count; i++)
            {
                var achievement = service.All[i];
                AchievementRow.Create(host, 48 + i % columns * (w + Gap), top + i / columns * (AchievementRow.Height + Gap + extra), w,
                    achievement, service.Value(achievement.metric), service.Paid(i), extra);
            }
        }
    }
}
