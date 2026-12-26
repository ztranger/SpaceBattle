using UnityEngine;
using SpaceBattle.Data;

namespace SpaceBattle.Game.View
{
    /// <summary>Draws one procedural ship from its ShipLook.</summary>
    internal static class ShipPainter
    {
        static readonly Color ShadowTone = new Color32(17, 30, 54, 255);

        /// <param name="angle">Heading in radians; 0 points up.</param>
        /// <param name="flash">0..1, how much the hull is whitened by a hit.</param>
        public static void Draw(MeshPainter paint, Vector2 p, float size, in ShipLook look, Color tint, float angle = 0f, float flash = 0f)
        {
            if (flash > 0f) tint = Color.Lerp(tint, Color.white, flash);
            var right = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * size;
            var up = new Vector2(-right.y, right.x);
            Vector2 V(float x, float y) => p + right * x + up * y;

            float wing = look.wing, nose = look.nose, sweep = look.sweep;
            var shadow = Color.Lerp(tint, ShadowTone, 0.58f);

            paint.Tri(V(-0.2f, -0.5f), V(0f, -1.16f), V(0.2f, -0.5f), tint);
            paint.Tri(V(0f, 0.52f), V(-wing, sweep), V(-0.15f, -0.62f), tint);
            paint.Tri(V(0f, 0.52f), V(wing, sweep), V(0.15f, -0.62f), shadow);
            paint.Tri(V(0f, nose), V(-0.24f, -0.63f), V(0f, -0.46f), Color.Lerp(tint, Color.white, 0.58f));
            paint.Tri(V(0f, nose), V(0f, -0.46f), V(0.24f, -0.63f), tint);
            paint.Tri(V(0f, 0.47f), V(-0.12f, 0.05f), V(0.12f, 0.05f), shadow);
        }
    }
}
