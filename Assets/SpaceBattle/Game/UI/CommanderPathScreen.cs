using UnityEngine;
using UnityEngine.Events;
using SpaceBattle.Data;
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
            float extra = layout.ExtraHeight(host);
            float badgeExtra = wide ? extra : extra / 2;
            float top = (wide ? 500 : 1428) + extra;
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

            float y = (wide ? 670 : 604) + badgeExtra;
            float badge = wide ? 340 : 280;
            UiFactory.Art(host, 540 - badge / 2, y - badge - badgeExtra / 2, badge, badge, MenuSprite.Commander);
            UiFactory.Art(host, 36, y, 1008, 360, MenuSprite.Panel);
            UiFactory.Label(host, 72, y + 32, 900, 62, Loc.Tr("cmd.level", level, b.maxCommanderLevel), 56, Color.white, true);
            UiFactory.Label(host, 72, y + 110, 920, 50, Loc.Tr("cmd.bonus", bonus), 34, Theme.Mint, true);

            float barY = y + 202;
            UiFactory.Panel(host, 72, barY, 936, 44, Theme.Raised);
            UiFactory.Panel(host, 72, barY, 936f * ratio, 44, Theme.Mint);
            UiFactory.Label(host, 72, barY + 56, 920, 40, max ? Loc.Tr("cmd.max") : Loc.Tr("cmd.xp_to_next", into, per), 28, Theme.Muted);

            float rewardsY = wide ? 48 : y + 380;
            Rewards(UiFactory.Art(host, x, rewardsY, w, top - rewardsY - (wide ? 28 : 20), MenuSprite.Panel).rectTransform, w, content, profiles);

            UiFactory.Art(host, x, top, w, wide ? 380 : 284, MenuSprite.Panel);
            UiFactory.Label(host, x + 40, top + 20, w - 80, 50, Loc.Tr("cmd.total_xp", xp), 38, Theme.Sand, true);
            UiFactory.Label(host, x + 40, top + 82, w - 80, wide ? 280 : 190, Loc.Tr("cmd.desc", b.commanderXpPerMatch, b.commanderXpWinBonus, b.commanderBonusPerLevel), 32, Theme.Muted, false, TextAnchor.UpperLeft);

            UiFactory.TextButton(host, x, (wide ? 908 : 1736) + extra, w, 124, MenuSprite.Confirm, Loc.Tr("common.to_hangar"), 46, Theme.Ink, back);
        }

        /// <summary>A tile for each level after the first: paid ones say so, the next one is lit.</summary>
        static void Rewards(RectTransform panel, float w, GameContent content, ProfileService profiles)
        {
            const float Pad = 18f, Gap = 8f, Top = 66f;
            const int Columns = 7;
            UiFactory.Label(panel, Pad + 6, 10, w - 60, 50, Loc.Tr("cmd.rewards"), 32, Theme.Mint, true);
            var b = content.Balance;
            int count = b.maxCommanderLevel - 1, rows = (count + Columns - 1) / Columns;
            if (count <= 0) return;
            float tileW = (w - 2 * Pad - Gap * (Columns - 1)) / Columns, tileH = (panel.rect.height - Top - Pad - Gap * (rows - 1)) / rows;
            for (int i = 0; i < count; i++)
            {
                int level = i + 2;
                Cosmetic look = null;
                foreach (var item in profiles.Mastery.CommanderLooks(level)) look = item;
                RewardTile.Create(panel, Pad + i % Columns * (tileW + Gap), Top + i / Columns * (tileH + Gap), tileW, tileH,
                    Loc.Tr("cmd.tile_level", level), CommanderPath.RewardAt(level, b), look,
                    level <= profiles.Profile.commanderPaid, level == profiles.Profile.commanderPaid + 1, content, profiles.Profile.deck[0]);
            }
        }
    }
}
