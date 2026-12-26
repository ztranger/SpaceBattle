using System;
using UnityEngine.UI;

namespace SpaceBattle.Game.View
{
    /// <summary>A graphic whose shapes are drawn by its owner, to put them above or below sprites.</summary>
    internal sealed class MeshLayer : MaskableGraphic
    {
        public Action<MeshPainter> Paint;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Paint?.Invoke(new MeshPainter(vh));
        }
    }
}
