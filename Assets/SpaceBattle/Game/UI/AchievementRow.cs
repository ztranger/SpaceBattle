using UnityEngine;
using SpaceBattle.Data;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>One achievement: a star for each tier, the next goal, progress toward it and its reward.</summary>
    internal static class AchievementRow
    {
        public const float Height = 176f;

        public static void Create(Transform parent, float x, float y, float w, Achievement achievement, long value, int paid, float extra,
            bool highlight = false)
        {
            const float Text = 144f, Side = 190f, Star = 36f;
            bool complete = paid >= achievement.Tiers;
            float height = Height + extra;
            var panel = UiFactory.Art(parent, x, y, w, height, highlight ? MenuSprite.Active : MenuSprite.Panel).transform;
            var row = UiFactory.Node("Achievement", panel, 0, extra / 2, w, Height);
            UiFactory.Art(row, 22, (Height - 104) / 2, 104, 104, Icon(achievement.metric));

            float stars = achievement.Tiers * Star;
            UiFactory.FitText(UiFactory.Label(row, Text, 16, w - Text - stars - 40, 48, AchievementText.Name(achievement), 34, Color.white, true), 20);
            for (int i = 0; i < achievement.Tiers; i++) DrawStar(row, w - 26 - stars + i * Star, 22, Star, i < paid);

            int target = achievement.targets[Mathf.Min(paid, achievement.Tiers - 1)];
            float inner = w - Text - Side - 26;
            UiFactory.FitText(UiFactory.Label(row, Text, 66, inner, 40, AchievementText.Goal(achievement), 29, Theme.Muted), 19);
            if (complete)
                UiFactory.Label(row, w - 26 - Side, 66, Side, 40, Loc.Tr("ach.done"), 26, Theme.Mint, true, TextAnchor.MiddleRight);
            else Prize(row, w - 26, 86, achievement.cores[paid], 46);

            UiFactory.Bar(row, Text, 128, inner, 16, complete ? 1f : (float)value / target);
            string progress = complete ? AchievementText.Number(value) : Loc.Tr("daily.progress", AchievementText.Number(value), AchievementText.Number(target));
            UiFactory.FitText(UiFactory.Label(row, w - 26 - Side, 112, Side, 44, progress, 28, Color.white, true, TextAnchor.MiddleRight), 18);
        }

        public static void Prize(Transform parent, float right, float cy, int cores, int size)
        {
            UiFactory.Art(parent, right - size, cy - size / 2f, size, size, MenuSprite.Cores);
            UiFactory.Label(parent, right - size - 110, cy - size / 2f, 104, size, $"+{cores}",
                Mathf.RoundToInt(size * .64f), Theme.Sand, true, TextAnchor.MiddleRight);
        }

        static MenuSprite Icon(AchievementMetric metric)
        {
            switch (metric)
            {
                case AchievementMetric.Kills: return MenuSprite.Range;
                case AchievementMetric.Drafted: return MenuSprite.Upgrade;
                case AchievementMetric.Trophies: return MenuSprite.Trophy;
                case AchievementMetric.WinStreak: return MenuSprite.Damage;
                case AchievementMetric.FlawlessWins: return MenuSprite.Hull;
                case AchievementMetric.DailyDuelWins: return MenuSprite.Credits;
                case AchievementMetric.ShipsWithWins: return MenuSprite.Upgrade;
                case AchievementMetric.ActiveDays: return MenuSprite.Commander;
                default: return MenuSprite.Duel;
            }
        }

        public static void DrawStar(Transform parent, float x, float y, float size, bool lit)
        {
            var star = UiFactory.Graphic<MeshLayer>("Star", parent, x, y, size, size);
            Color color = lit ? Theme.Sand : Theme.Raised;
            star.Paint = paint =>
            {
                var center = new Vector2(size / 2, -size / 2);
                for (int i = 0; i < 10; i++) paint.Tri(center, Point(i), Point(i + 1), color);

                Vector2 Point(int i)
                {
                    float angle = Mathf.PI * (0.5f + i / 5f), radius = size * (i % 2 == 0 ? 0.46f : 0.2f);
                    return center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                }
            };
        }
    }
}
