using UnityEngine;
using UnityEngine.UI;
using SpaceBattle.Data;

namespace SpaceBattle.Game.View
{
    /// <summary>A single ship, for cards and lists.</summary>
    public sealed class ShipIconView : MaskableGraphic
    {
        ShipLook look;

        public void Show(in ShipLook ship)
        {
            look = ship;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var area = rectTransform.rect;
            var center = new Vector2(area.xMin + 0.5f * area.width, area.yMin + 0.52f * area.height);
            ShipPainter.Draw(new MeshPainter(vh), center, Mathf.Min(area.width, area.height) * 0.34f, look, look.color);
        }
    }
}
