using System.Globalization;
using SpaceBattle.Data;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Localized strings for the rules of the weekend event.</summary>
    internal static class WeekendText
    {
        public static string Name(WeekendRule rule) => Loc.Tr("weekend." + rule.key);

        /// <summary>Each text uses only the numbers its rule changes.</summary>
        public static string Rules(WeekendRule rule)
            => Loc.Tr("weekend." + rule.key + ".desc", Factor(rule.counterBonusPercent), rule.startingLives, rule.upgradeRollPercent, rule.squadLimit);

        /// <summary>A bonus as a multiplier: 50 gives "1.5".</summary>
        public static string Factor(int bonusPercent) => (1f + bonusPercent / 100f).ToString("0.##", CultureInfo.InvariantCulture);
    }
}
