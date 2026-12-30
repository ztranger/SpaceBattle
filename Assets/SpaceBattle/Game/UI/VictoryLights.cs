using SpaceBattle.Game.View;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceBattle.Game.UI
{
    /// <summary>Gold sparks drifting up behind the trophy, drawn in a single mesh.</summary>
    internal sealed class VictoryLights : MaskableGraphic
    {
        void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var painter = new MeshPainter(mesh);
            Vector2 centre = rectTransform.rect.center;
            float time = Time.unscaledTime;
            for (int i = 0; i < 54; i++)
            {
                // Stable phases keep the lights moving through orientation changes.
                float t = Mathf.Repeat(time * (0.25f + i % 5 * 0.045f) + i * 0.618f, 1f);
                float x = 132 + i * 73 % 280 + 38 * t;
                var point = centre + new Vector2(i % 2 == 0 ? x : -x, (t - 0.5f) * 296);
                var gold = Theme.Sand;
                gold.a = Mathf.Sin(t * Mathf.PI);
                painter.Glow(point, 5 + i % 6, gold);
                if (i % 5 != 0) continue;
                painter.Light(point, Vector2.up, 24, 3, gold);
                painter.Light(point, Vector2.right, 15, 3, gold);
            }
        }
    }
}
