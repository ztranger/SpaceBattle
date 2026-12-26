using UnityEngine;
using UnityEngine.UI;

namespace SpaceBattle.Game.View
{
    /// <summary>
    /// The arena backdrop: gradient, planet and stars. A separate graphic, so the live
    /// battle on top of it does not rebuild it every frame.
    /// </summary>
    public sealed class SkyView : MaskableGraphic
    {
        Arena arena = Arenas.ForTier(0);

        public void Show(Arena theme)
        {
            arena = theme;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var paint = new MeshPainter(vh);
            var area = rectTransform.rect;
            Vector2 P(float nx, float ny) => new Vector2(area.xMin + nx * area.width, area.yMin + ny * area.height);

            paint.Quad(P(0, 0), P(0, 1), P(1, 1), P(1, 0), arena.Deep, arena.Haze, arena.Deep, arena.Haze);
            if (arena.Planet.a > 0) Planet(paint, P(0.82f, 0.74f), Mathf.Min(area.width, area.height) * 0.11f);

            for (int n = 1; n <= 90; n++)
            {
                var p = P((n * 67 % 113) / 113f, (n * n * 11 % 127) / 127f);
                float r = n % 7 == 0 ? 2.4f : 1.3f;
                paint.Tri(p + Vector2.up * r, p + Vector2.right * r, p - Vector2.one * r, arena.Star);
            }
        }

        void Planet(MeshPainter paint, Vector2 c, float radius)
        {
            const int seg = 30;
            Color lit = arena.Planet, dark = Color.Lerp(lit, arena.Deep, 0.6f);
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                paint.Tri(c, c + MeshPainter.OnCircle(i, seg) * radius, c + MeshPainter.OnCircle(i + 1, seg) * radius,
                    Color.Lerp(dark, lit, 0.5f + 0.5f * Mathf.Cos(a - 0.8f)));
            }
        }
    }
}
