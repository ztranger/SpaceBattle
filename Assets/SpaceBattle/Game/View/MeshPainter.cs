using UnityEngine;
using UnityEngine.UI;

namespace SpaceBattle.Game.View
{
    /// <summary>Shapes on a UGUI VertexHelper.</summary>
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

        // BattleGlow uses [-1,1] across each axis. A zero lengthwise UV
        // gives a constant-width beam with the same soft edges as a flare.
        public void Light(Vector2 center, Vector2 axis, float length, float radius, Color32 color,
            bool beam = false, bool ring = false)
        {
            if (color.a == 0 || radius <= 0f || length <= 0f) return;
            Vector2 x = axis * length, y = Vector2.Perpendicular(axis) * radius;
            float u = beam ? 0f : 1f, offset = ring ? 4f : 0f;
            int i = vh.currentVertCount;
            vh.AddVert(center - x - y, color, new Vector2(offset - u, -1));
            vh.AddVert(center - x + y, color, new Vector2(offset - u, 1));
            vh.AddVert(center + x + y, color, new Vector2(offset + u, 1));
            vh.AddVert(center + x - y, color, new Vector2(offset + u, -1));
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }

        public void Glow(Vector2 center, float radius, Color32 color)
            => Light(center, Vector2.right, radius, radius, color);

        // Share the edge between successive sections so a curved trail has no seams.
        public void RibbonPoint(Vector2 center, Vector2 side, Color32 color, bool connect)
        {
            int i = vh.currentVertCount;
            vh.AddVert(center - side, color, new Vector2(0, -1));
            vh.AddVert(center + side, color, new Vector2(0, 1));
            if (!connect) return;
            vh.AddTriangle(i - 2, i - 1, i);
            vh.AddTriangle(i, i - 1, i + 1);
        }

        public static Vector2 OnCircle(int index, int segments)
        {
            float a = index * Mathf.PI * 2f / segments;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }
    }
}
