using System;
using SpaceBattle.Data;

namespace SpaceBattle.Meta
{
    /// <summary>Pure economy rules over a profile, driven by BalanceConfig.</summary>
    public static class Economy
    {
        public static int UpgradeCost(BalanceConfig cfg, int currentLevel) => currentLevel * cfg.upgradeCostPerLevel;

        /// <summary>Applies match rewards. outcome: 1 win, 0 draw, -1 loss.</summary>
        public static void ApplyMatchResult(PlayerProfile p, BalanceConfig cfg, int outcome, bool forTrophies = true)
        {
            int tier = League.Tier(p.trophies, cfg);
            bool win = outcome > 0;
            p.credits += (win ? cfg.winCredits : cfg.lossCredits) + tier * cfg.leagueCreditBonus;
            if (!forTrophies) return;
            int delta = win ? cfg.winTrophies : (outcome < 0 ? -cfg.lossTrophies : 0);
            p.trophies = Math.Max(0, p.trophies + delta);
            p.peakTrophies = Math.Max(p.peakTrophies, p.trophies);
        }
    }
}
