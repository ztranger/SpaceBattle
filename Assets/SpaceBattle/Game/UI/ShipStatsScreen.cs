using UnityEngine;
using UnityEngine.Events;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>What one ship has done in all its duels, and its own achievements.</summary>
    internal static class ShipStatsScreen
    {
        const float Gap = 14f;

        public static void Build(RectTransform host, ScreenLayout layout, GameContent content, ProfileService profiles, int ship, UnityAction back)
        {
            // Portrait: one column. Landscape: the ship and its numbers on the left, achievements on the right.
            bool wide = layout == ScreenLayout.Landscape;
            var service = profiles.Achievements;
            var def = content.Db.GetById(ship);

            UiFactory.TextButton(host, 40, 40, 230, 82, MenuSprite.Panel, Loc.Tr("common.back"), 30, Color.white, back);
            UiFactory.Label(host, (wide ? 1872 : 1032) - 400, 40, 400, 82, Loc.Tr("daily.cores", profiles.Profile.cores), 32, Theme.Sand, true, TextAnchor.MiddleRight);
            UiFactory.Label(host, wide ? 310 : 48, wide ? 34 : 136, 984, 94, ShipText.ShipName(def), wide ? 60 : 72, Color.white, true);
            UiFactory.Label(host, 52, wide ? 136 : 226, 700, 44, Loc.Tr("stats.title"), 34, Theme.Mint, true);

            float extra = layout.ExtraHeight(host);
            float previewExtra = wide ? extra : extra * 0.6f;
            float size = Mathf.Min(640, (wide ? 340 : 300) + previewExtra / 2);
            var center = new Vector2(wide ? 428 : 540, (wide ? 360 : 420) + previewExtra / 3);
            ShipPreview.Create(host, center, size, ship, content.Looks[ship], ShipSkin.Of(profiles, ship));

            Numbers(host, 48, (wide ? 700 : 736) + previewExtra, wide ? 760 : 984, service.Stats(ship));

            float x = wide ? 888 : 48, y = wide ? 136 : 1050 + previewExtra;
            float rowExtra = (wide ? extra : extra - previewExtra) / Mathf.Max(1, service.OfShip.Count);
            UiFactory.Label(host, x + 4, y, 980, 52, Loc.Tr("stats.achievements"), 36, Theme.Mint, true);
            y += 64;
            for (int i = 0; i < service.OfShip.Count; i++, y += AchievementRow.Height + Gap + rowExtra)
            {
                var achievement = service.OfShip[i];
                AchievementRow.Create(host, x, y, 984, achievement, service.Value(achievement.metric, ship), service.Paid(i, ship), rowExtra);
            }
            var hint = UiFactory.Art(host, x, y, 984, 112, MenuSprite.Panel).transform;
            UiFactory.Label(hint, 30, 0, 924, 112, Loc.Tr("stats.hint"), 26, Theme.Muted, false, TextAnchor.MiddleCenter);
        }

        static void Numbers(Transform host, float x, float y, float w, ShipProgress s)
        {
            string wins = s.duels > 0 ? Loc.Tr("stats.wins_value", s.wins, Mathf.RoundToInt(100f * s.wins / s.duels)) : "0";
            var tiles = new (string label, string value, MenuSprite icon)[]
            {
                ("stats.duels", AchievementText.Number(s.duels), MenuSprite.Duel),
                ("stats.wins", wins, MenuSprite.Trophy),
                ("stats.kills", AchievementText.Number(s.kills), MenuSprite.Range),
                ("stats.damage", AchievementText.Number(s.damage), MenuSprite.Damage),
                ("stats.best_damage", AchievementText.Number(s.bestDamage), MenuSprite.Upgrade),
                ("stats.losses", AchievementText.Number(s.losses), MenuSprite.Hull)
            };
            const int Columns = 3;
            const float H = 140f;
            float tileW = (w - Gap * (Columns - 1)) / Columns;
            for (int i = 0; i < tiles.Length; i++)
            {
                var (label, value, icon) = tiles[i];
                var tile = UiFactory.Art(host, x + i % Columns * (tileW + Gap), y + i / Columns * (H + Gap), tileW, H, MenuSprite.Panel).transform;
                UiFactory.Art(tile, 14, 34, 72, 72, icon);
                UiFactory.FitText(UiFactory.Label(tile, 98, 20, tileW - 112, 38, Loc.Tr(label), 26, Theme.Muted), 15);
                UiFactory.FitText(UiFactory.Label(tile, 98, 60, tileW - 112, 56, value, 40, Color.white, true), 20);
            }
        }
    }
}
