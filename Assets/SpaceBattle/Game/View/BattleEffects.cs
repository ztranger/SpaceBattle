using UnityEngine;
using SpaceBattle.Core.Ships;

namespace SpaceBattle.Game.View
{
    // All distances are in canvas units. One quad per glow, streak or shock wave.
    internal static class BattleEffects
    {
        public const float ShotLife = 0.22f;
        public const float BlastLife = 0.74f;

        public struct Shot
        {
            public Vector2 Nose, Hit, ContactOffset;
            public Color Color, Armor;
            public ShipRole Role;
            public float Age, Power, Phase;
            public bool Shielded;
            public int Target;

            public bool Heavy => Role == ShipRole.Dreadnought || Role == ShipRole.Bulwark;
            public float Flight => Role == ShipRole.Lance ? 0f : ShotLife * .88f / (Heavy ? 1.65f : 2.3f);
        }

        public struct Blast
        {
            public Vector2 Center;
            public float Age, Size, Phase;
            public Color Hull;
        }

        static readonly Color Fire = new Color32(255, 74, 12, 255);
        static readonly Color Gold = new Color32(255, 174, 48, 255);
        static readonly Color Hot = new Color32(255, 241, 183, 255);

        static Color Fade(Color c, float opacity)
        {
            c.a = Mathf.Clamp01(opacity);
            return c;
        }

        public static void UpgradePulse(MeshPainter p, Vector2 center, float size, Color tint, float glow)
        {
            float radius = size * (.58f + .56f * (1f - glow * glow));
            p.Light(center, Vector2.right, radius, radius, Fade(tint, glow * 1.6f), ring: true);
            p.Glow(center, size * .95f, Fade(tint, .65f * glow * glow));
        }

        // Screen-up for both fleets. Draw on the alpha layer so the dark edge stays
        // legible even over a white hull or a bright engine trail.
        public static void UpgradeArrows(MeshPainter p, Vector2 center, float size, Color tint, float glow)
        {
            float width = Mathf.Clamp(size * .25f, 14f, 23f);
            float rise = 1f - glow * glow;
            var peak = center + Vector2.up * (width * .65f + size * .48f * rise);
            var left = new Vector2(-width, -width * .55f);
            var right = new Vector2(width, left.y);
            var depth = Vector2.down * (width * .38f);
            float opacity = Mathf.Clamp01(glow * 4f);
            var edge = Fade(new Color32(5, 14, 30, 255), opacity);
            var color = Fade(tint, opacity);
            var core = Fade(Color.white, opacity);
            for (int i = 0; i < 2; i++)
            {
                var top = peak + Vector2.up * 2f;
                var bottom = peak + depth + Vector2.down * 2f;
                p.Quad(top + left, top, bottom, bottom + left, edge, edge, edge, edge);
                p.Quad(top, top + right, bottom + right, bottom, edge, edge, edge, edge);
                p.Quad(peak + left, peak, peak + depth, peak + depth + left, color, core, color, color);
                p.Quad(peak, peak + right, peak + depth + right, peak + depth, core, color, color, color);
                peak += Vector2.down * (width * .75f);
            }
        }

        public static void Tracer(MeshPainter p, in Shot shot)
        {
            Vector2 delta = shot.Hit - shot.Nose;
            float distance = delta.magnitude;
            if (distance < 1f) return;
            Vector2 axis = delta / distance;
            Vector2 center = (shot.Nose + shot.Hit) * 0.5f;
            float t = shot.Age / ShotLife;
            float fade = (1f - t) * (1f - t);
            float power = shot.Power;
            bool lance = shot.Role == ShipRole.Lance;
            bool heavy = shot.Heavy;

            // Hits are instantaneous in the simulation. Keep a faint connection
            // from the first frame and run a brighter pulse down it.
            float beam = fade * (lance ? 1f : 0.46f);
            p.Light(center, axis, distance * 0.5f, power * 15f, Fade(shot.Color, beam * 0.65f), beam: true);
            p.Light(center, axis, distance * 0.5f, power * 4f, Fade(shot.Color, beam), beam: true);
            if (lance)
            {
                p.Light(center, axis, distance * 0.5f, 2.8f, Fade(Color.white, 1f - t), beam: true);
                return;
            }

            float travel = Mathf.Clamp01(0.12f + .88f * shot.Age / shot.Flight);
            Vector2 head = shot.Nose + delta * travel;
            float tail = Mathf.Min(distance * travel, heavy ? 115f : 76f);
            float pulse = Mathf.Clamp01(2f - t * 2.6f);
            Vector2 trail = head - axis * (tail * 0.45f);
            p.Light(trail, axis, tail * 0.8f, power * 9f, Fade(shot.Color, pulse));
            p.Light(trail, axis, tail * 0.65f, power * 3.8f, Fade(Color.white, pulse));
            p.Glow(head, power * (heavy ? 26f : 15f), Fade(shot.Color, pulse));
            p.Light(head, axis, power * 14f, power * (heavy ? 8f : 4f), Fade(Color.white, pulse));
        }

        public static void Flashes(MeshPainter p, in Shot shot)
        {
            float t = shot.Age / ShotLife;
            float flash = Mathf.Clamp01(1f - 2f * t);
            float size = shot.Power;
            var axis = (shot.Hit - shot.Nose).normalized;
            if (flash > 0f)
            {
                p.Glow(shot.Nose, size * 36f, Fade(shot.Color, flash));
                p.Light(shot.Nose, axis, size * 31f, size * 6f, Fade(Color.white, flash));
                p.Light(shot.Nose, axis, size * 4f, size * 19f, Fade(Hot, flash));
            }

            if (shot.Shielded)
            {
                if (shot.Age < shot.Flight) return;
                float contact = 1f - (shot.Age - shot.Flight) / (ShotLife - shot.Flight);
                p.Glow(shot.Hit, size * 24f, Fade(Color.white, contact));
                p.Light(shot.Hit, Vector2.Perpendicular(axis), size * 19f, 3f, Fade(Color.white, contact));
                return;
            }
            float hit = 1f - t;
            p.Glow(shot.Hit, size * 38f, Fade(shot.Color, hit));
            p.Glow(shot.Hit, size * 14f, Fade(Color.white, hit));
            // Short sparks fan back off the struck side of the hull.
            for (int i = 0; i < 5; i++)
            {
                float angle = (i - 2) * 0.7f;
                Vector2 dir = -axis * Mathf.Cos(angle) + Vector2.Perpendicular(axis) * Mathf.Sin(angle);
                float reach = (i % 2 == 0 ? 32f : 52f) * size;
                Vector2 tip = shot.Hit + dir * (reach * t);
                p.Light(tip, dir, size * 13f * hit, 2.7f, Fade(Hot, hit));
            }
        }

        // Peel two metal flakes off the struck face, with a bright tumbling edge.
        public static void ArmorChips(MeshPainter p, in Shot shot)
        {
            float t = Mathf.Clamp01(shot.Age / ShotLife);
            Vector2 normal = (shot.Nose - shot.Hit).normalized;
            for (int i = 0; i < 2; i++)
            {
                float phase = shot.Phase + i * 2.4f;
                Vector2 dir = normal * (.43f + .26f * Mathf.Cos(phase))
                    + Vector2.Perpendicular(normal) * (i == 0 ? .9f : -.72f);
                Vector2 pos = shot.Hit + dir * (shot.Power * 56f * t * (1.45f - .45f * t));
                float angle = phase + (i == 0 ? 9f : -7f) * t;
                Vector2 edge = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (shot.Power * 5f * (1f - .6f * t));
                Vector2 side = Vector2.Perpendicular(edge) * .63f;
                float alpha = Mathf.Clamp01((1f - t) * 2.5f);
                p.Tri(pos - edge + side, pos + edge, pos - edge - side, Fade(new Color32(34, 39, 61, 255), alpha));
                p.Tri(pos - edge + side, pos + edge, pos - edge, Fade(Color.Lerp(Hot, shot.Armor, t), alpha));
            }
        }

        public static void Explosion(MeshPainter p, in Blast b)
        {
            float t = b.Age / BlastLife;
            float fade = 1f - t;
            float r = b.Size;
            Vector2 c = b.Center;
            float wave = Mathf.Min(1f, 1.65f * t);
            float radius = r * (0.25f + 1.18f * (1f - (1f - wave) * (1f - wave)));
            p.Light(c, Vector2.right, radius, radius, Fade(Gold, 1f - wave), ring: true);
            p.Glow(c, r * 1.45f, Fade(Fire, 0.65f * fade * fade));

            // Offset secondary bursts break up the outline as the core cools.
            for (int i = 0; i < 7; i++)
            {
                float age = t - i * 0.026f;
                if (age < 0f || age >= 0.62f) continue;
                float k = age / 0.62f;
                float angle = b.Phase + i * (6f * Mathf.PI / 7f);
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 pos = c + dir * (r * (0.10f + k * (0.32f + i % 3 * 0.22f)));
                float size = r * (0.19f + 0.27f * Mathf.Sin(Mathf.PI * k));
                p.Glow(pos, size, Fade(Fire, 1f - k));
                p.Glow(pos, size * 0.55f, Fade(Color.Lerp(Hot, Gold, k), 1f - k));
            }

            float flash = Mathf.Clamp01(1f - t * 3.2f);
            p.Glow(c, r * 0.86f, Fade(Gold, flash));
            p.Glow(c, r * 0.48f, Fade(Color.white, flash));
            p.Light(c, Vector2.right, r * 1.7f, r * 0.09f, Fade(Hot, flash));
            p.Light(c, Vector2.up, r * 0.85f, r * 0.06f, Fade(Hot, flash));

            // Each fragment has a stable launch angle and slows as it cools.
            for (int i = 0; i < 19; i++)
            {
                float angle = b.Phase + i * 2.4f + 0.24f * Mathf.Sin(i * 5.3f);
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float speed = 0.56f + (i * 7 % 19) * 0.065f;
                Vector2 pos = c + dir * (r * speed * (1f - fade * fade * fade));
                Color tint = i % 4 == 0 ? b.Hull : Gold;
                float length = r * speed * (0.025f + 0.25f * fade * fade);
                p.Light(pos, dir, length, 4f, Fade(tint, fade));
                p.Glow(pos + dir * length * 0.45f, 4.5f, Fade(Hot, fade));
            }
        }

        // Dark, spinning pieces of hull need the regular alpha-blended layer.
        public static void Fragments(MeshPainter p, in Blast b)
        {
            float t = b.Age / BlastLife;
            float fade = 1f - t;
            for (int i = 0; i < 6; i++)
            {
                float angle = b.Phase + 2.4f * i;
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float reach = b.Size * (0.72f + i % 3 * 0.38f);
                Vector2 pos = b.Center + dir * (reach * (1f - fade * fade));
                float spin = angle + (i % 2 == 0 ? 1f : -1f) * t * (8f + i);
                Vector2 edge = new Vector2(Mathf.Cos(spin), Mathf.Sin(spin)) * (b.Size * 0.068f * fade);
                Vector2 side = Vector2.Perpendicular(edge) * 0.62f;
                float alpha = Mathf.Min(1f, 10f * t) * fade;
                p.Tri(pos - edge + side, pos + edge, pos - edge - side, Fade(new Color32(42, 33, 54, 255), alpha));
                p.Tri(pos - edge + side, pos + edge, pos - edge, Fade(Color.Lerp(Gold, b.Hull, t), alpha));
            }
        }
    }
}
