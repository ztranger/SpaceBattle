using System;
using SpaceBattle.Data;

namespace SpaceBattle.Meta
{
    /// <summary>
    /// Account-wide Commander Path math: XP -> level -> fleet bonus. Level starts
    /// at 1 (no bonus); each level above adds a flat percentage to all ships' health
    /// and damage in battle. Values come from BalanceConfig.
    /// </summary>
    public static class CommanderPath
    {
        public static int Level(int xp, BalanceConfig cfg)
        {
            int per = Math.Max(1, cfg.commanderXpPerLevel);
            return Math.Min(cfg.maxCommanderLevel, 1 + Math.Max(0, xp) / per);
        }

        public static bool IsMax(int level, BalanceConfig cfg) => level >= cfg.maxCommanderLevel;

        public static int BonusPercent(int level, BalanceConfig cfg) => Math.Max(0, (level - 1) * cfg.commanderBonusPerLevel);

        /// <summary>XP accumulated within the current level (full when at max level).</summary>
        public static int XpIntoLevel(int xp, BalanceConfig cfg)
        {
            int per = Math.Max(1, cfg.commanderXpPerLevel);
            if (IsMax(Level(xp, cfg), cfg)) return per;
            return Math.Max(0, xp) % per;
        }
    }
}
