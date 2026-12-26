using UnityEngine;
using UnityEngine.UI;

namespace SpaceBattle.Game.View
{
    /// <summary>Flat-colored shapes on top of a UGUI VertexHelper.</summary>
    internal readonly struct MeshPainter
    {
        readonly VertexHelper vh;

        public MeshPainter(VertexHelper vh) { this.vh = vh; }

        public void Tri(Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            int i = vh.currentVertCount;
            vh.AddVert(a, color, Vector2.zero);
            vh.AddVert(b, color, Vector2.zero);
            vh.AddVert(c, color, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
        }

        /// <summary>A quad with its own color per corner, in order around the edge.</summary>
        public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ca, Color cb, Color cc, Color cd)
        {
            int i = vh.currentVertCount;
            vh.AddVert(a, ca, Vector2.zero);
            vh.AddVert(b, cb, Vector2.zero);
            vh.AddVert(c, cc, Vector2.zero);
            vh.AddVert(d, cd, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }

        public void Line(Vector2 a, Vector2 b, float width, Color color)
        {
            Vector2 dir = b - a;
            if (dir.sqrMagnitude < 0.0001f) return;
            Vector2 off = Vector2.Perpendicular(dir.normalized) * (width * 0.5f);
            Tri(a - off, a + off, b + off, color);
            Tri(a - off, b + off, b - off, color);
        }

        public void Ring(Vector2 c, float radius, float width, Color color)
        {
            const int seg = 16;
            Vector2 prev = c + new Vector2(radius, 0f);
            for (int i = 1; i <= seg; i++)
            {
                var p = c + OnCircle(i, seg) * radius;
                Line(prev, p, width, color);
                prev = p;
            }
        }

        public void Disc(Vector2 c, float radius, Color color)
        {
            const int seg = 12;
            for (int i = 0; i < seg; i++)
                Tri(c, c + OnCircle(i, seg) * radius, c + OnCircle(i + 1, seg) * radius, color);
        }

        public static Vector2 OnCircle(int index, int segments)
        {
            float a = index * Mathf.PI * 2f / segments;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }
    }
}
