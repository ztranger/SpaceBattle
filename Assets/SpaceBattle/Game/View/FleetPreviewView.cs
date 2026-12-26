using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using SpaceBattle.Core.Model;
using SpaceBattle.Data;

namespace SpaceBattle.Game.View
{
    /// <summary>A fleet lined up by deck slot, for the hangar and the draft.</summary>
    public sealed class FleetPreviewView : MaskableGraphic
    {
        Fleet fleet;
        IReadOnlyList<ShipLook> looks;

        public void Show(Fleet shownFleet, IReadOnlyList<ShipLook> looksById)
        {
            fleet = shownFleet;
            looks = looksById;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (fleet == null) return;
            var paint = new MeshPainter(vh);
            var area = rectTransform.rect;
            for (int i = 0; i < fleet.Deck.Length; i++)
            {
                var look = looks[fleet.Deck[i]];
                int count = fleet.Count(fleet.Deck[i]);
                for (int n = 0; n < count; n++)
                {
                    float nx = 0.13f + i * 0.21f + (n % 3 - 1) * 0.052f;
                    float ny = 0.6f - (n / 3) * 0.16f;
                    ShipPainter.Draw(paint, new Vector2(area.xMin + nx * area.width, area.yMin + ny * area.height), 20f, look, look.color);
                }
            }
        }
    }
}
