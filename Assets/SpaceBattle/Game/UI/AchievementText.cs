using SpaceBattle.Data;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Localized strings for achievements.</summary>
    internal static class AchievementText
    {
        public static string Name(Achievement achievement) => Loc.Tr("achievement." + achievement.key);

        public static string Goal(Achievement achievement, int target) => Loc.Tr("achievement." + achievement.key + ".goal", Number(target));

        /// <summary>With the name of the ship if it is a ship's own.</summary>
        public static string Full(AchievementUnlock unlock, GameContent content)
        {
            string name = Name(unlock.Achievement);
            return unlock.Ship < 0 ? name : ShipText.ShipName(content.Db.GetById(unlock.Ship)) + " · " + name;
        }

        /// <summary>A number with its thousands apart, the same in every language.</summary>
        public static string Number(long value) => value.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', ' ');
    }
}
