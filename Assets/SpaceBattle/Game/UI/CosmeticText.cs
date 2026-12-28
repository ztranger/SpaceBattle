using SpaceBattle.Data;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Localized names of cosmetics.</summary>
    internal static class CosmeticText
    {
        /// <summary>Null is the stock look.</summary>
        public static string Name(Cosmetic item) => Loc.Tr("cosmetic." + (item != null ? item.key : "stock"));

        /// <summary>With the kind, e.g. "Paint: Cobalt".</summary>
        public static string Full(Cosmetic item) => Loc.Tr(item.slot == CosmeticSlot.Paint ? "cosmetic.paint" : "cosmetic.trail", Name(item));
    }
}
