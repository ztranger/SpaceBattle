using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Ranked results with the selected ship in the deck, and its own achievements.</summary>
    internal static class ShipStatsScreen
    {
        const TextAnchor Center = TextAnchor.MiddleCenter;
        const float Gap = 14f;

        public static void Build(RectTransform host, ScreenLayout layout, GameContent content, ProfileService profiles, int ship, UnityAction back)
        {
            bool wide = layout == ScreenLayout.Landscape;
            var service = profiles.Achievements;
            var stats = service.Stats(ship);
            float width = host.rect.width;
            UiFactory.FullScreen("Shade", host, new Color(.01f, .03f, .08f, .32f));
            UiFactory.TextButton(host, 40, 40, 230, 82, MenuSprite.Panel, Loc.Tr("common.back"), 30, Color.white, back);
            UiFactory.FitText(UiFactory.Label(host, 288, 34, width - 576, 94, Loc.Tr("stats.title"), 54, Color.white, true, Center), 32);
            UiFactory.Art(host, width - 116, 46, 70, 70, MenuSprite.Cores);
            UiFactory.FitText(UiFactory.Label(host, width - 274, 40, 150, 82, AchievementText.Number(profiles.Profile.cores),
                38, Theme.Sand, true, TextAnchor.MiddleRight), 21);

            float extra = layout.ExtraHeight(host);
            float top = (wide ? 136 : 150) + extra * (wide ? .5f : .28f);
            var hero = UiFactory.Node("ShipSummary", host, wide ? 8 : 60, top, 960, 830);
            Preview(hero, content, profiles, ship);
            Results(hero, stats);

            float w = wide ? 912 : 984;
            float y = (wide ? 144 : 990) + extra * (wide ? .5f : .72f);
            var details = UiFactory.Node("ShipRecord", host, wide ? 960 : 48, y, w, 892);
            Combat(UiFactory.Art(details, 0, 0, w, 238, MenuSprite.Panel).rectTransform, stats);
            Achievements(details, service, ship);
        }

        static void Preview(RectTransform hero, GameContent content, ProfileService profiles, int ship)
        {
            var def = content.Db.GetById(ship);
            var skin = ShipSkin.Of(profiles, ship);
            Color tint = skin.Trail != null ? (Color)skin.Trail.color : Theme.Ice;
            MenuSkin.Glow(hero, 480, 208, 950, 510, new Color(tint.r * .4f, tint.g * .7f, tint.b, .58f));
            var lights = UiFactory.Graphic<ResultLights>("Sparks", hero, 0, 32, 960, 350);
            lights.material = ShipMaterials.Glow;
            lights.color = tint;
            // Angle the engine trails away from the name and the win totals.
            var preview = ShipPreview.Create(hero, new Vector2(504, 210), 396, ship, content.Looks[ship], skin);
            preview.transform.localRotation = Quaternion.Euler(0, 0, -56);
            MenuSkin.Glow(hero, 480, 548, 916, 326, new Color(.01f, .03f, .08f, .86f));

            UiFactory.FitText(UiFactory.Label(hero, 40, 425, 880, 110, ShipText.ShipName(def), 88, Theme.Sand, true, Center), 48);
            UiFactory.Label(hero, 40, 538, 880, 54, ShipText.RoleName(def.Role), 36, Theme.Ice, true, Center);
        }

        static void Results(RectTransform hero, ShipProgress stats)
        {
            string rate = stats.duels > 0 ? $"{Mathf.RoundToInt(100f * stats.wins / stats.duels)}%" : "—";
            Metric(0, "stats.duels", AchievementText.Number(stats.duels), Color.white);
            Metric(1, "stats.wins", AchievementText.Number(stats.wins), Color.white);
            Metric(2, "stats.win_rate", rate, Theme.Mint);
            if (stats.duels > 0)
                UiFactory.FitText(UiFactory.Label(hero, 34, 760, 892, 56, Loc.Tr("stats.hint"), 31, Theme.Muted, false, Center), 22);

            void Metric(int column, string key, string value, Color color)
            {
                float x = 42 + column * 292;
                if (column > 0) UiFactory.Panel(hero, x - 1, 638, 2, 98, Theme.Raised);
                UiFactory.FitText(UiFactory.Label(hero, x + 12, 618, 268, 78, value, 62, color, true, Center), 28);
                UiFactory.Label(hero, x, 696, 292, 54, Loc.Tr(key), 32, Theme.Muted, true, Center);
            }
        }

        static void Combat(RectTransform panel, ShipProgress stats)
        {
            float w = panel.rect.width;
            if (stats.duels == 0)
            {
                UiFactory.Art(panel, 38, 46, 146, 146, MenuSprite.Duel);
                UiFactory.Label(panel, 220, 32, w - 252, 66, Loc.Tr("stats.empty"), 44, Color.white, true);
                UiFactory.Label(panel, 220, 100, w - 258, 104, Loc.Tr("stats.first_duel"), 32, Theme.Muted);
                return;
            }

            UiFactory.Panel(panel, w / 2 - 1, 28, 2, 182, Theme.Raised);
            Field(24, 14, MenuSprite.Range, "stats.kills", stats.kills);
            Field(24, 122, MenuSprite.Hull, "stats.losses", stats.losses);
            Field(w / 2 + 24, 14, MenuSprite.Damage, "stats.damage", stats.damage);
            Field(w / 2 + 24, 122, MenuSprite.Trophy, "stats.best_damage", stats.bestDamage);

            void Field(float x, float y, MenuSprite icon, string key, long value)
            {
                float textWidth = w / 2 - 150;
                UiFactory.Art(panel, x, y + 8, 84, 84, icon);
                UiFactory.FitText(UiFactory.Label(panel, x + 102, y, textWidth, 44, Loc.Tr(key), 28, Theme.Muted), 21);
                UiFactory.FitText(UiFactory.Label(panel, x + 102, y + 42, textWidth, 56, AchievementText.Number(value),
                    42, Color.white, true), 18);
            }
        }

        static void Achievements(RectTransform details, AchievementService service, int ship)
        {
            float w = details.rect.width;
            int earned = service.Stats(ship).paid.Sum();
            int total = service.OfShip.Sum(a => a.Tiers);
            UiFactory.FitText(UiFactory.Label(details, 6, 258, w - 248, 64, Loc.Tr("stats.achievements"), 42, Color.white, true), 28);
            AchievementRow.DrawStar(details, w - 162, 262, 54, true);
            UiFactory.Label(details, w - 100, 258, 96, 64, Loc.Tr("daily.progress", earned, total), 36, Theme.Sand, true, TextAnchor.MiddleRight);

            int nearest = -1;
            float best = 0;
            for (int i = 0; i < service.OfShip.Count; i++)
            {
                var a = service.OfShip[i];
                int paid = service.Paid(i, ship);
                if (paid == a.Tiers) continue;
                float ratio = (float)service.Value(a.metric, ship) / a.targets[paid];
                if (ratio <= best) continue;
                best = ratio;
                nearest = i;
            }

            for (int i = 0; i < service.OfShip.Count; i++)
            {
                var a = service.OfShip[i];
                AchievementRow.Create(details, 0, 336 + i * (AchievementRow.Height + Gap), w, a,
                    service.Value(a.metric, ship), service.Paid(i, ship), 0, highlight: i == nearest);
            }
        }
    }
}
