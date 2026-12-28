using SpaceBattle.Data;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.View
{
    /// <summary>The looks the player chose for a ship; null is the stock one.</summary>
    public readonly struct ShipSkin
    {
        public readonly Cosmetic Paint;
        public readonly Cosmetic Trail;

        public ShipSkin(Cosmetic paint, Cosmetic trail)
        {
            Paint = paint;
            Trail = trail;
        }

        public static ShipSkin Of(ProfileService profiles, int ship)
            => new ShipSkin(profiles.Mastery.Equipped(ship, CosmeticSlot.Paint), profiles.Mastery.Equipped(ship, CosmeticSlot.Trail));

        /// <summary>For the whole roster, by ship id.</summary>
        public static ShipSkin[] All(ProfileService profiles)
        {
            var skins = new ShipSkin[profiles.Profile.ships.Length];
            for (int i = 0; i < skins.Length; i++) skins[i] = Of(profiles, i);
            return skins;
        }
    }
}
