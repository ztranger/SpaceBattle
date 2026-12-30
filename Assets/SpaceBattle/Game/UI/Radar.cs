using SpaceBattle.Game.View;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceBattle.Game.UI
{
    /// <summary>The radar of the matchmaking screen: a beam sweeps over distant signals, then a sight closes on the rival.</summary>
    internal sealed class Radar : MaskableGraphic
    {
        const float Turn = Mathf.PI * 2f;
        const float BeamSpeed = 2.6f; // radians per second, clockwise
        const float Tail = 1.2f;      // radians
        const float LockSeconds = 0.35f;
        const int Segments = 72;

        // Angle and distance from the centre, as a share of the radius. The first one turns out to be the rival.
        static readonly Vector2[] Signals =
        {
            new Vector2(0.9f, 0.68f), new Vector2(2.3f, 0.82f), new Vector2(3.5f, 0.55f),
            new Vector2(4.4f, 0.86f), new Vector2(5.6f, 0.74f)
        };

        Matchmaking search;

        public static Radar Build(Transform host, float x, float y, float size, Matchmaking search)
        {
            var radar = UiFactory.Graphic<Radar>("Radar", host, x, y, size, size);
            radar.search = search;
            return radar;
        }

        void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (search == null) return;
            var painter = new MeshPainter(mesh);
            Vector2 centre = rectTransform.rect.center;
            float radius = rectTransform.rect.width / 2;
            float locked = Mathf.Clamp01(search.SinceFound / LockSeconds);

            Dial(painter, centre, radius);

            float beam = -search.Elapsed * BeamSpeed;
            if (locked < 1f) Beam(painter, centre, radius, beam, 1f - locked);

            for (int i = 0; i < Signals.Length; i++)
            {
                // A signal lights up under the beam and dies away until the next pass.
                float since = Mathf.Repeat(Signals[i].x - beam, Turn);
                float light = since <= search.Elapsed * BeamSpeed ? 1f - since / Turn : 0f;
                var point = centre + Direction(Signals[i].x) * (Signals[i].y * radius);
                if (i == 0 && search.Session != null)
                {
                    Diamond(painter, point, 18, Theme.Sand);
                    Sight(painter, point, Mathf.Lerp(150, 48, Mathf.SmoothStep(0, 1, locked)), Fade(Theme.Sand, locked));
                }
                else Diamond(painter, point, 13, Fade(Theme.Ice, light * (1f - locked)));
            }
        }

        static void Dial(MeshPainter painter, Vector2 centre, float radius)
        {
            Color middle = Fade(Theme.Raised, 0.75f), edge = Fade(Theme.Ink, 0.75f);
            for (int i = 0; i < Segments; i++)
            {
                Vector2 a = MeshPainter.OnCircle(i, Segments), b = MeshPainter.OnCircle(i + 1, Segments);
                painter.Quad(centre, centre, centre + b * radius, centre + a * radius, middle, middle, edge, edge);
                Ring(painter, centre, a, b, radius, 4, Fade(Theme.Mint, 0.7f));
                Ring(painter, centre, a, b, radius * 0.68f, 2, Fade(Theme.Mint, 0.3f));
                Ring(painter, centre, a, b, radius * 0.36f, 2, Fade(Theme.Mint, 0.3f));
            }
            Color cross = Fade(Theme.Mint, 0.16f);
            painter.Line(centre + Vector2.left * radius, centre + Vector2.right * radius, 2, cross);
            painter.Line(centre + Vector2.down * radius, centre + Vector2.up * radius, 2, cross);
        }

        static void Ring(MeshPainter painter, Vector2 centre, Vector2 a, Vector2 b, float radius, float width, Color color)
        {
            float inner = radius - width;
            painter.Quad(centre + a * inner, centre + a * radius, centre + b * radius, centre + b * inner, color, color, color, color);
        }

        static void Beam(MeshPainter painter, Vector2 centre, float radius, float angle, float strength)
        {
            const int Steps = 20;
            for (int i = 0; i < Steps; i++)
            {
                float near = 1f - i / (float)Steps, far = 1f - (i + 1) / (float)Steps;
                Color a = Fade(Theme.Mint, 0.45f * near * near * strength), b = Fade(Theme.Mint, 0.45f * far * far * strength);
                painter.Quad(centre, centre + Direction(angle + Tail * i / Steps) * radius,
                    centre + Direction(angle + Tail * (i + 1) / Steps) * radius, centre, a, a, b, b);
            }
            painter.Line(centre, centre + Direction(angle) * radius, 4, Fade(Theme.Mint, strength));
        }

        static void Diamond(MeshPainter painter, Vector2 at, float size, Color color)
        {
            Color halo = Fade(color, color.a * 0.35f);
            foreach (var (r, tint) in new[] { (size * 1.9f, halo), (size, color) })
                painter.Quad(at + Vector2.left * r, at + Vector2.up * r, at + Vector2.right * r, at + Vector2.down * r, tint, tint, tint, tint);
        }

        /// <summary>Four corners around the target.</summary>
        static void Sight(MeshPainter painter, Vector2 at, float size, Color color)
        {
            for (int i = 0; i < 4; i++)
            {
                float x = i < 2 ? 1 : -1, y = i % 2 == 0 ? 1 : -1;
                Vector2 corner = at + new Vector2(x, y) * size;
                painter.Line(corner, corner - new Vector2(x * size * 0.6f, 0), 5, color);
                painter.Line(corner, corner - new Vector2(0, y * size * 0.6f), 5, color);
            }
        }

        static Vector2 Direction(float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

        static Color Fade(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
