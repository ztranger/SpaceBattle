using UnityEngine;
using UnityEngine.Events;
using SpaceBattle.Data;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Account progression: level, fleet bonus, XP toward the next level and what each level gives.</summary>
    internal static class CommanderPathScreen
    {
        public static void Build(RectTransform host, ScreenLayout layout, GameContent content, ProfileService profiles, UnityAction back)
        {
            // Portrait: one column. Landscape: the progress on the left, rewards and the explanation on the right.
            bool wide = layout == ScreenLayout.Landscape;
            var b = content.Balance;
            float x = wide ? 1092 : 48, w = wide ? 780 : 984; // the text column
            float top = wide ? 500 : 1428;
            int xp = profiles.Profile.commanderXp;
            int level = profiles.CommanderLevel;
            int bonus = profiles.CommanderBonusPercent;
            bool max = CommanderPath.IsMax(level, b);
            int into = CommanderPath.XpIntoLevel(xp, b);
            int per = b.commanderXpPerLevel;
            float ratio = max ? 1f : Mathf.Clamp01((float)into / per);

            UiFactory.TextButton(host, 40, 40, 230, 82, MenuSprite.Panel, Loc.Tr("common.back"), 30, Color.white, back);

            UiFactory.Label(host, 48, 160, 992, 44, Loc.Tr("cmd.tag"), 28, Theme.Mint, true);
            UiFactory.Label(host, 48, 206, 992, 112, Loc.Tr("cmd.title"), 72, Color.white, true);

            float y = wide ? 670 : 604;
            float badge = wide ? 340 : 280;
            UiFactory.Art(host, 540 - badge / 2, y - badge, badge, badge, MenuSprite.Commander);
            UiFactory.Art(host, 36, y, 1008, 360, MenuSprite.Panel);
            UiFactory.Label(host, 72, y + 32, 900, 62, Loc.Tr("cmd.level", level, b.maxCommanderLevel), 56, Color.white, true);
            UiFactory.Label(host, 72, y + 110, 920, 50, Loc.Tr("cmd.bonus", bonus), 34, Theme.Mint, true);

            float barY = y + 202;
            UiFactory.Panel(host, 72, barY, 936, 44, Theme.Raised);
            UiFactory.Panel(host, 72, barY, 936f * ratio, 44, Theme.Mint);
            UiFactory.Label(host, 72, barY + 56, 920, 40, max ? Loc.Tr("cmd.max") : Loc.Tr("cmd.xp_to_next", into, per), 28, Theme.Muted);

            Rewards(UiFactory.Art(host, x, wide ? 48 : 984, w, 424, MenuSprite.Panel).transform, w, content, profiles);

            UiFactory.Art(host, x, top, w, wide ? 380 : 284, MenuSprite.Panel);
            UiFactory.Label(host, x + 40, top + 20, w - 80, 50, Loc.Tr("cmd.total_xp", xp), 38, Theme.Sand, true);
            UiFactory.Label(host, x + 40, top + 82, w - 80, wide ? 280 : 190, Loc.Tr("cmd.desc", b.commanderXpPerMatch, b.commanderXpWinBonus, b.commanderBonusPerLevel), 32, Theme.Muted, false, TextAnchor.UpperLeft);

            UiFactory.TextButton(host, x, wide ? 908 : 1736, w, 124, MenuSprite.Confirm, Loc.Tr("common.to_hangar"), 46, Theme.Ink, back);
        }

        /// <summary>A tile for each level after the first: paid ones say so, the next one is lit.</summary>
        static void Rewards(Transform panel, float w, GameContent content, ProfileService profiles)
        {
            const float Pad = 18f, Gap = 8f, Top = 66f;
            const int Columns = 7;
            UiFactory.Label(panel, Pad + 6, 10, w - 60, 50, Loc.Tr("cmd.rewards"), 32, Theme.Mint, true);
            var b = content.Balance;
            int count = b.maxCommanderLevel - 1, rows = (count + Columns - 1) / Columns;
            if (count <= 0) return;
            float tileW = (w - 2 * Pad - Gap * (Columns - 1)) / Columns, tileH = (424 - Top - Pad - Gap * (rows - 1)) / rows;
            for (int i = 0; i < count; i++)
            {
                int level = i + 2;
                bool paid = level <= profiles.Profile.commanderPaid;
                var tile = UiFactory.Art(panel, Pad + i % Columns * (tileW + Gap), Top + i / Columns * (tileH + Gap), tileW, tileH,
                    level == profiles.Profile.commanderPaid + 1 ? MenuSprite.Active : MenuSprite.Panel).rectTransform;
                UiFactory.FitText(UiFactory.Label(tile, 4, 8, tileW - 8, 30, Loc.Tr("cmd.tile_level", level), 22, Theme.Muted, false, TextAnchor.MiddleCenter), 14);

                Cosmetic look = null;
                foreach (var item in profiles.Mastery.CommanderLooks(level)) look = item;
                string note = paid ? Loc.Tr("daily.claimed") : look != null ? CosmeticText.Name(look) : null;
                if (look != null) Look(tile, tileW, tileH, look, content, profiles.Profile.deck[0]);
                else
                {
                    var reward = CommanderPath.RewardAt(level, b);
                    bool cores = reward.Cores > 0;
                    float icon = Mathf.Min(64, tileH - 80);
                    if (cores) CoreIcon(tile, (tileW - icon) / 2, 40, icon);
                    else UiFactory.Art(tile, (tileW - icon) / 2, 40, icon, icon, MenuSprite.Credits);
                    note = note ?? DailyText.Reward(reward);
                }
                UiFactory.FitText(UiFactory.Label(tile, 7, tileH - 42, tileW - 14, 34, note, 23, paid ? Theme.Muted : Theme.Sand, true, TextAnchor.MiddleCenter), 13);
            }
        }

        static void CoreIcon(Transform parent, float x, float y, float size)
        {
            var orb = UiFactory.Graphic<MeshLayer>("Core", parent, x, y, size, size);
            orb.material = ShipMaterials.Glow;
            var center = new Vector2(size / 2, -size / 2);
            orb.Paint = paint =>
            {
                paint.Glow(center, size * 0.85f, new Color32(40, 170, 255, 230));
                paint.Glow(center, size * 0.55f, new Color32(98, 255, 231, 255));
                paint.Glow(center, size * 0.3f, Color.white);
            };
        }

        static void Look(RectTransform tile, float w, float h, Cosmetic item, GameContent content, int ship)
        {
            var look = content.Looks[ship];
            float size = h - 86;
            if (item.slot == CosmeticSlot.Paint) UiFactory.ShipIcon(tile, (w - size) / 2, 40, size, size, look, item);
            else ShipPreview.Create(tile, new Vector2(w / 2, 58), 40, ship, look, new ShipSkin(null, item));
        }
    }
}
