using SpaceBattle.Core.Combat;
using UnityEngine;

namespace SpaceBattle.Game.View
{
    /// <summary>The outer 45% of existing health is drawn as a reactive shield.</summary>
    internal struct ShieldEffects
    {
        public const float Radius = .60f;
        const float WaveLife = .52f, BreakLife = .61f;
        Vector2 normal, echo;
        float age, delay;
        bool pending, breaking;

        public static bool Intact(ShipInstance ship) => ship.Health > ship.MaxHealth * .55f;

        // A volley can arrive from several directions in one frame. Draw the shell
        // once, with a second wave for crossfire. A rupture takes priority.
        public void Strike(Vector2 direction, float travel, bool rupture)
        {
            if (pending && breaking == rupture)
            {
                if (Vector2.Dot(normal, direction) < .82f) echo = direction;
                delay = Mathf.Min(delay, travel);
                return;
            }
            normal = direction;
            echo = Vector2.zero;
            delay = travel;
            pending = true;
            breaking = rupture;
        }

        public void Advance(float dt)
        {
            if (normal == Vector2.zero) return;
            age = pending ? -delay : age + dt;
            pending = false;
            if (age >= (breaking ? BreakLife : WaveLife)) this = default;
        }

        public void Field(MeshPainter p, Vector2 center, float radius, bool ally)
        {
            if (normal == Vector2.zero || age < 0f || age >= WaveLife) return;
            // +X in the shader points towards the gun. RGB are flags, alpha is
            // remaining wave time. All ships share one material and one mesh.
            Color data = new Color(ally ? 0f : 1f, breaking ? 1f : 0f, 0f, 1f - age / WaveLife);
            float span = radius * 1.18f;
            p.Light(center, normal, span, span, data);
            if (echo == Vector2.zero) return;
            data.b = 1f;
            p.Light(center, echo, span, span, data);
        }

        public void Shatter(MeshPainter p, Vector2 center, float radius, bool ally, int index)
        {
            if (!breaking || age < .09f) return;
            float t = (age - .09f) / (BreakLife - .09f);
            Color ice = ally ? new Color(.22f, .88f, 1f) : new Color(1f, .36f, .67f);
            Color core = Color.Lerp(ice, Color.white, .65f);
            float pulse = Mathf.Clamp01(1f - t * 1.7f);
            ice.a = pulse * .85f;
            float front = radius * (1.05f + 1.1f * (1f - pulse * pulse));
            p.Light(center, Vector2.right, front, front, ice, ring: true);
            p.Light(center, Vector2.Perpendicular(normal), radius * 2.2f, radius * .15f * pulse, ice);

            // Plates peel away from the contact side first, then tumble and cool.
            for (int i = 0; i < 16; i++)
            {
                float a = i * 2.4f + index * 1.7f;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float start = .12f * (1f - Vector2.Dot(dir, normal));
                float u = (t - start) / (1f - start);
                if (u < 0f) continue;
                float fade = 1f - u;
                float speed = .55f + (i * 7 % 16) * .058f;
                Vector2 pos = center + dir * (radius * (.9f + speed * (1f - fade * fade)));
                float spin = a + u * (i % 2 == 0 ? 6f : -8f);
                Vector2 edge = new Vector2(Mathf.Cos(spin), Mathf.Sin(spin)) * (radius * .16f * fade);
                Vector2 side = Vector2.Perpendicular(edge) * (.55f + .4f * Mathf.Cos(12f * u + i));
                ice.a = .68f * fade;
                core.a = fade;
                p.Light(pos, dir, radius * .35f * fade, radius * .16f, ice);
                p.Quad(pos - edge, pos + side, pos + edge, pos - side, ice, core, ice, Color.clear);
                p.Light(pos + dir * (radius * .24f * u), dir, radius * .17f * fade, 2.1f, core);
            }
        }
    }
}
