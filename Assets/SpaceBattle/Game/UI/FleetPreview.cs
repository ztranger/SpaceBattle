using System.Collections.Generic;
using UnityEngine;
using SpaceBattle.Core.Model;
using SpaceBattle.Data;

namespace SpaceBattle.Game.UI
{
    /// <summary>A fleet lined up by deck slot, for the hangar and the draft.</summary>
    internal static class FleetPreview
    {
        const float Header = 50f;  // room for the panel's title
        const float MaxShip = 150f;

        public static void Build(Transform parent, float x, float y, float w, float h, Fleet fleet, IReadOnlyList<ShipLook> looks)
        {
            float slotW = w / fleet.Deck.Length, slotH = h - Header;
            for (int slot = 0; slot < fleet.Deck.Length; slot++)
            {
                int id = fleet.Deck[slot], count = fleet.Count(id);
                if (count == 0) continue;

                // The more ships in a slot, the smaller they are, so that all of them fit.
                int columns = Mathf.CeilToInt(Mathf.Sqrt(count)), rows = Mathf.CeilToInt((float)count / columns);
                float size = Mathf.Min(MaxShip, slotW * 0.92f / columns, slotH * 0.92f / rows);
                float top = y + Header + (slotH - rows * size) * 0.5f;
                for (int n = 0; n < count; n++)
                {
                    int row = n / columns, inRow = Mathf.Min(columns, count - row * columns);
                    float left = x + slot * slotW + (slotW - inRow * size) * 0.5f;
                    UiFactory.ShipIcon(parent, left + n % columns * size, top + row * size, size, size, looks[id]);
                }
            }
        }
    }
}
