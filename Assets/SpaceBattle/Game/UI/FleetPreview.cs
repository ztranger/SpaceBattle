using System.Collections.Generic;
using UnityEngine;
using SpaceBattle.Core.Model;
using SpaceBattle.Game.View;

namespace SpaceBattle.Game.UI
{
    /// <summary>Show the current formation, including deck slots awaiting their first order.</summary>
    internal static class FleetPreview
    {
        const float Header = 50f;  // room for the panel's title
        const float MaxShip = 190f;

        public static void Build(Transform parent, float x, float y, float w, float h, Fleet fleet, GameContent content, IReadOnlyList<ShipSkin> skins)
        {
            float slotW = w / fleet.Deck.Length, slotH = h - Header - 68;
            for (int slot = 0; slot < fleet.Deck.Length; slot++)
            {
                int id = fleet.Deck[slot], count = fleet.Count(id);
                var def = content.Db.GetById(id);
                float slotX = x + slot * slotW;
                UiFactory.Label(parent, slotX, y + h - 60, slotW, 42,
                    $"{ShipText.ShipName(def)} ×{count}", 28, count == 0 ? Theme.Muted : Theme.Mint, true, TextAnchor.MiddleCenter);
                if (count == 0)
                {
                    var ghost = UiFactory.ShipIcon(parent, slotX, y + Header, slotW, slotH, content.Looks[id], skins[id].Paint);
                    ghost.color = new Color(0.52f, 0.72f, 1, 0.40f);
                    continue;
                }

                // The more ships in a slot, the smaller they are, so that all of them fit.
                int columns = Mathf.CeilToInt(Mathf.Sqrt(count)), rows = Mathf.CeilToInt((float)count / columns);
                float size = Mathf.Min(MaxShip, slotW * 0.92f / columns, slotH * 0.92f / rows);
                float top = y + Header + (slotH - rows * size) * 0.5f;
                for (int n = 0; n < count; n++)
                {
                    int row = n / columns, inRow = Mathf.Min(columns, count - row * columns);
                    float left = x + slot * slotW + (slotW - inRow * size) * 0.5f;
                    UiFactory.ShipIcon(parent, left + n % columns * size, top + row * size, size, size, content.Looks[id], skins[id].Paint);
                }
            }
        }
    }
}
