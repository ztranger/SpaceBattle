using UnityEngine;
using SpaceBattle.Data;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>One level of a reward track: a picture of what it gives and its name, or "claimed".</summary>
    internal static class RewardTile
    {
        /// <param name="look">Shown instead of the currency; null if there is none.</param>
        /// <param name="next">The level the player is on the way to.</param>
        /// <param name="ship">The ship to show the look on.</param>
        public static void Create(Transform parent, float x, float y, float w, float h, string title, Reward reward, Cosmetic look,
            bool paid, bool next, GameContent content, int ship)
        {
            var tile = UiFactory.Art(parent, x, y, w, h, next ? MenuSprite.Active : MenuSprite.Panel).rectTransform;
            UiFactory.FitText(UiFactory.Label(tile, 4, 8, w - 8, 30, title, 22, Theme.Muted, false, TextAnchor.MiddleCenter), 14);

            if (look != null) Look(tile, w, h, look, content, ship);
            else
            {
                float icon = Mathf.Min(64, h - 80);
                float top = (h - icon) / 2;
                if (reward.Cores > 0) CoreIcon(tile, (w - icon) / 2, top, icon);
                else UiFactory.Art(tile, (w - icon) / 2, top, icon, icon, MenuSprite.Credits);
            }
            string note = paid ? Loc.Tr("daily.claimed") : look != null ? CosmeticText.Name(look) : DailyText.Reward(reward);
            UiFactory.FitText(UiFactory.Label(tile, 7, h - 42, w - 14, 34, note, 23, paid ? Theme.Muted : Theme.Sand, true, TextAnchor.MiddleCenter), 13);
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
            float size = Mathf.Min(w - 12, h - 86);
            if (item.slot == CosmeticSlot.Paint) UiFactory.ShipIcon(tile, (w - size) / 2, (h - size) / 2, size, size, look, item);
            else ShipPreview.Create(tile, new Vector2(w / 2, h / 2 - 12), 40, ship, look, new ShipSkin(null, item));
        }
    }
}
