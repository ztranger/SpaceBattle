using UnityEngine;
using UnityEngine.Events;
using SpaceBattle.Data;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Account progression: level, fleet bonus and XP toward the next level.</summary>
    internal static class CommanderPathScreen
    {
        public static void Build(RectTransform host, BalanceConfig b, ProfileService profiles, UnityAction back)
        {
            int xp = profiles.Profile.commanderXp;
            int level = profiles.CommanderLevel;
            int bonus = profiles.CommanderBonusPercent;
            bool max = CommanderPath.IsMax(level, b);
            int into = CommanderPath.XpIntoLevel(xp, b);
            int per = b.commanderXpPerLevel;
            float ratio = max ? 1f : Mathf.Clamp01((float)into / per);

            UiFactory.Button(host, 40, 40, 230, 82, Theme.Raised, back, out var backBtn);
            UiFactory.Label(backBtn, 0, 0, 230, 82, Loc.Tr("common.back"), 30, Color.white, true, TextAnchor.MiddleCenter);

            UiFactory.Label(host, 48, 160, 992, 44, Loc.Tr("cmd.tag"), 28, Theme.Mint, true);
            UiFactory.Label(host, 48, 206, 992, 112, Loc.Tr("cmd.title"), 72, Color.white, true);

            UiFactory.Panel(host, 36, 360, 1008, 360, Theme.Panel);
            UiFactory.Label(host, 72, 392, 900, 62, Loc.Tr("cmd.level", level, b.maxCommanderLevel), 56, Color.white, true);
            UiFactory.Label(host, 72, 470, 920, 50, Loc.Tr("cmd.bonus", bonus), 34, Theme.Mint, true);

            float barY = 562;
            UiFactory.Panel(host, 72, barY, 936, 44, Theme.Raised);
            UiFactory.Panel(host, 72, barY, 936f * ratio, 44, Theme.Mint);
            UiFactory.Label(host, 72, barY + 56, 920, 40, max ? Loc.Tr("cmd.max") : Loc.Tr("cmd.xp_to_next", into, per), 28, Theme.Muted);

            UiFactory.Label(host, 48, 772, 992, 220, Loc.Tr("cmd.desc", b.commanderXpPerMatch, b.commanderXpWinBonus, b.commanderBonusPerLevel), 30, Theme.Muted, false, TextAnchor.UpperLeft);
            UiFactory.Label(host, 48, 1020, 992, 56, Loc.Tr("cmd.total_xp", xp), 30, Color.white, true);

            UiFactory.Button(host, 48, 1736, 984, 124, Theme.Mint, back, out var btn);
            UiFactory.Label(btn, 0, 0, 984, 124, Loc.Tr("common.to_hangar"), 46, Theme.Ink, true, TextAnchor.MiddleCenter);
        }
    }
}
