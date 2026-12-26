using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using SpaceBattle.Core.Combat;
using SpaceBattle.Core.Model;

namespace SpaceBattle.Game.View
{
    /// <summary>
    /// Zero-art procedural renderer with juice: interpolated ship movement, muzzle
    /// flashes and tracers, hit flashes, and fading death explosions. Three modes:
    ///   IconShipId >= 0  -> a single ship (cards);
    ///   Battle != null   -> the live auto-battle (driven by Advance each frame);
    ///   PreviewFleet     -> a static formation.
    /// </summary>
    public sealed class BattleView : MaskableGraphic
    {
        public BattleSimulator Battle;
        public Fleet PreviewFleet;
        public int IconShipId = -1;
        public float Alpha = 1f; // sub-tick interpolation factor, set by BattleScreen

        const float BoomLife = 0.45f;

        static readonly Color32[] Paint =
        {
            new Color32(90, 237, 211, 255), new Color32(141, 188, 255, 255),
            new Color32(251, 193, 104, 255), new Color32(194, 162, 255, 255),
            new Color32(216, 228, 107, 255), new Color32(255, 142, 175, 255),
            new Color32(120, 220, 170, 255), new Color32(120, 160, 230, 255),
            new Color32(240, 170, 110, 255), new Color32(168, 140, 240, 255),
            new Color32(198, 224, 130, 255), new Color32(240, 120, 150, 255)
        };
        static readonly Color32 EnemyTint = new Color32(255, 110, 110, 255);

        /// <summary>Current arena theme (set by ScreenRouter from the player's league).</summary>
        public static Arena Current = Arenas.ForTier(0);

        struct Boom { public Vector2 Pos; public float Age; public Color32 Color; }
        readonly List<Boom> booms = new List<Boom>();
        readonly HashSet<ShipInstance> dead = new HashSet<ShipInstance>();

        VertexHelper vh;
        Rect area;

        /// <summary>Advances visual effects one frame; called by BattleScreen during battle.</summary>
        public void Advance(float dt)
        {
            area = rectTransform.rect;
            if (Battle != null)
            {
                foreach (var s in Battle.Ships)
                    if (!s.Alive && dead.Add(s))
                    {
                        booms.Add(new Boom { Pos = Map(s), Age = 0f, Color = Tint(s.ArchetypeId, !s.Ally) });
                        Sfx.Explosion();
                        Juice.Shake(7f);
                    }
            }
            for (int i = booms.Count - 1; i >= 0; i--)
            {
                var b = booms[i];
                b.Age += dt;
                if (b.Age >= BoomLife) booms.RemoveAt(i);
                else booms[i] = b;
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper v)
        {
            vh = v;
            vh.Clear();
            area = rectTransform.rect;

            if (IconShipId >= 0)
            {
                Ship(P(0.5f, 0.52f), Mathf.Min(area.width, area.height) * 0.34f, IconShipId, false, 0f);
                vh = null;
                return;
            }

            Sky();
            if (Battle != null) DrawBattle();
            else if (PreviewFleet != null) DrawPreview();
            vh = null;
        }

        Vector2 P(float nx, float ny) => new Vector2(area.xMin + nx * area.width, area.yMin + ny * area.height);

        Vector2 Map(ShipInstance s)
        {
            float x = Mathf.Lerp(s.PrevX, s.X, Alpha);
            float y = Mathf.Lerp(s.PrevY, s.Y, Alpha);
            return P(0.05f + x * 0.009f, 0.06f + y * 0.0088f);
        }

        Color32 Tint(int id, bool enemy) => enemy ? EnemyTint : Paint[(uint)id < (uint)Paint.Length ? id : 0];

        void DrawBattle()
        {
            foreach (var s in Battle.Ships)
            {
                if (!s.Alive || s.Target == null) continue;
                var from = Map(s);
                var c = Tint(s.ArchetypeId, !s.Ally);
                Line(from, Map(s.Target), 3.4f, new Color32(c.r, c.g, c.b, 235));
                Disc(from, 4.4f, new Color32(255, 245, 220, 230)); // muzzle flash
            }
            foreach (var s in Battle.Ships)
            {
                if (!s.Alive) continue;
                var p = Map(s);
                float flash = Mathf.Clamp01(s.HitFlash / 3f) * 0.85f;
                Ship(p, 15f, s.ArchetypeId, !s.Ally, s.Ally ? 0f : Mathf.PI, flash);
                float hp = (float)s.Health / s.MaxHealth;
                Line(p + new Vector2(-14f, 22f), p + new Vector2(-14f + 28f * hp, 22f), 3.5f, Tint(s.ArchetypeId, !s.Ally));
            }
            DrawBooms();
        }

        void DrawBooms()
        {
            for (int i = 0; i < booms.Count; i++)
            {
                var b = booms[i];
                float k = b.Age / BoomLife;
                byte a = (byte)(255 * (1f - k));
                Ring(b.Pos, Mathf.Lerp(3f, 30f, k), 2.6f, new Color32(b.Color.r, b.Color.g, b.Color.b, a));
                if (k < 0.45f)
                {
                    float cf = 1f - k / 0.45f;
                    Disc(b.Pos, Mathf.Lerp(2f, 11f, k / 0.45f), new Color32(255, 240, 210, (byte)(230 * cf)));
                }
            }
        }

        void DrawPreview()
        {
            var deck = PreviewFleet.Deck;
            for (int i = 0; i < deck.Length; i++)
            {
                int id = deck[i];
                int count = PreviewFleet.Count(id);
                for (int n = 0; n < count; n++)
                {
                    float nx = 0.13f + i * 0.21f + (n % 3 - 1) * 0.052f;
                    float ny = 0.6f - (n / 3) * 0.16f;
                    Ship(P(nx, ny), 20f, id, false, 0f);
                }
            }
        }

        void Sky()
        {
            var arena = Current;
            Color deep = arena.Deep, haze = arena.Haze;
            int i = vh.currentVertCount;
            vh.AddVert(P(0, 0), deep, Vector2.zero);
            vh.AddVert(P(0, 1), haze, Vector2.zero);
            vh.AddVert(P(1, 1), deep, Vector2.zero);
            vh.AddVert(P(1, 0), haze, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);

            Planet(P(0.82f, 0.74f), Mathf.Min(area.width, area.height) * 0.11f, arena.Planet, arena.Deep);

            for (int n = 1; n <= 90; n++)
            {
                var p = P((n * 67 % 113) / 113f, (n * n * 11 % 127) / 127f);
                float r = n % 7 == 0 ? 2.4f : 1.3f;
                Tri(p + Vector2.up * r, p + Vector2.right * r, p - Vector2.one * r, arena.Star);
            }
        }

        void Planet(Vector2 c, float radius, Color32 body, Color32 shadeTo)
        {
            const int seg = 30;
            Color lit = body, dark = Color.Lerp(body, (Color)shadeTo, 0.6f);
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                var v0 = c + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * radius;
                var v1 = c + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * radius;
                Tri(c, v0, v1, Color.Lerp(dark, lit, 0.5f + 0.5f * Mathf.Cos(a0 - 0.8f)));
            }
        }

        void Ship(Vector2 p, float size, int id, bool enemy, float angle, float flash = 0f)
        {
            Color tint = Tint(id, enemy);
            if (flash > 0f) tint = Color.Lerp(tint, Color.white, flash);
            var right = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * size;
            var up = new Vector2(-right.y, right.x);
            Vector2 V(float x, float y) => p + right * x + up * y;

            float wing = id == 2 ? 0.77f : id == 3 ? 0.38f : 0.62f;
            float nose = id == 3 || id == 5 ? 1.15f : 0.9f;
            float sweep = id % 2 == 0 ? -0.38f : -0.8f;
            var shadow = Color.Lerp(tint, new Color32(17, 30, 54, 255), 0.58f);

            Tri(V(-0.2f, -0.5f), V(0f, -1.16f), V(0.2f, -0.5f), tint);
            Tri(V(0f, 0.52f), V(-wing, sweep), V(-0.15f, -0.62f), tint);
            Tri(V(0f, 0.52f), V(wing, sweep), V(0.15f, -0.62f), shadow);
            Tri(V(0f, nose), V(-0.24f, -0.63f), V(0f, -0.46f), Color.Lerp(tint, Color.white, 0.58f));
            Tri(V(0f, nose), V(0f, -0.46f), V(0.24f, -0.63f), tint);
            Tri(V(0f, 0.47f), V(-0.12f, 0.05f), V(0.12f, 0.05f), shadow);
        }

        void Ring(Vector2 c, float radius, float width, Color color)
        {
            const int seg = 16;
            Vector2 prev = c + new Vector2(radius, 0f);
            for (int i = 1; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                var p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                Line(prev, p, width, color);
                prev = p;
            }
        }

        void Disc(Vector2 c, float radius, Color color)
        {
            const int seg = 12;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                Tri(c, c + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * radius, c + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * radius, color);
            }
        }

        void Line(Vector2 a, Vector2 b, float width, Color color)
        {
            Vector2 dir = b - a;
            if (dir.sqrMagnitude < 0.0001f) return;
            Vector2 off = Vector2.Perpendicular(dir.normalized) * (width * 0.5f);
            Tri(a - off, a + off, b + off, color);
            Tri(a - off, b + off, b - off, color);
        }

        void Tri(Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            int i = vh.currentVertCount;
            vh.AddVert(a, color, Vector2.zero);
            vh.AddVert(b, color, Vector2.zero);
            vh.AddVert(c, color, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
        }
    }
}
