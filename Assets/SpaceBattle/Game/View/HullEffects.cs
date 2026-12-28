using UnityEngine;
using SpaceBattle.Core.Combat;

namespace SpaceBattle.Game.View
{
    /// <summary>Lights in hull space and detached exhaust from damaged armor.</summary>
    internal static class HullEffects
    {
        // Per sprite: starboard light (x, y) and the centreline reactor's y.
        // Units are fractions of the unbanked sprite, +Y towards the bow.
        static readonly Vector3[] Mounts =
        {
            new Vector3(.392f, -.044f, 0),       // Spark
            new Vector3(.335f, -.131f, .224f),   // Swift
            new Vector3(.386f, -.064f, 0),       // Bastion
            new Vector3(.226f, -.361f, -.047f),  // Lance
            new Vector3(.383f, -.080f, -.006f),  // Vector
            new Vector3(.382f, -.165f, -.108f),  // Pulsar
            new Vector3(.307f, .275f, 0),        // Wasp
            new Vector3(.365f, -.198f, .25f),    // Phantom
            new Vector3(.372f, .190f, 0),        // Citadel
            new Vector3(.317f, -.159f, -.24f),   // Rift
            new Vector3(.381f, -.014f, .028f),   // Aegis
            new Vector3(.342f, .015f, .045f)     // Leviathan
        };

        static readonly Color Port = new Color32(255, 43, 51, 255);
        static readonly Color Starboard = new Color32(27, 255, 170, 255);
        static readonly Color Ember = new Color32(255, 91, 14, 255);
        static readonly Color Hot = new Color32(255, 216, 112, 255);
        public const float LeakLife = .68f;

        public static bool Critical(ShipInstance ship) => ship.Alive && ship.Health <= ship.MaxHealth * .35f;

        public static void Lights(MeshPainter p, ShipInstance ship, RectTransform sprite,
            Color hull, int index, float bank, float time)
        {
            int id = ship.ArchetypeId;
            Vector3 mount = id >= 0 && id < Mounts.Length ? Mounts[id] : Mounts[0];
            float size = sprite.sizeDelta.x;
            Vector2 center = sprite.localPosition;
            Vector2 up = sprite.localRotation * Vector3.up;
            Vector2 right = sprite.localRotation * Vector3.right;
            Vector2 wing = center + up * (mount.y * size);
            Vector2 span = right * (mount.x * size);
            float phase = index * 2.4f;
            float beat = .5f + .5f * Mathf.Cos(time * 4.1f + phase);
            float radius = Mathf.Clamp(size * .085f, 4.8f, 8f);

            // A short double flash, staggered across the fleet.
            float cycle = Mathf.Repeat(time + index * .37f, 1.65f);
            float blink = Mathf.Clamp01(1f - 10f * Mathf.Min(Mathf.Abs(cycle - .12f), Mathf.Abs(cycle - .36f)));
            Beacon(p, wing - span, Port, radius, blink);
            Beacon(p, wing + span, Starboard, radius, blink);
            if (Mathf.Abs(bank) > .05f)
            {
                // Light catches the raised wing during a turn.
                Vector2 high = wing + span * (.72f * Mathf.Sign(bank));
                p.Light(high, right.normalized, size * .19f, radius, new Color(.6f, .83f, 1f, .55f * Mathf.Abs(bank)));
            }

            Vector2 reactor = center + up * (mount.z * size);
            Color energy = Color.Lerp(hull, ship.Ally ? Color.cyan : Ember, .48f);
            energy.a = .27f + .55f * beat;
            p.Glow(reactor, size * (.15f + beat * .11f), energy);
            p.Glow(reactor, radius, new Color(1f, 1f, 1f, .24f + beat * .62f));
            if (Critical(ship))
            {
                Vector2 breach = Breach(ship, sprite, index);
                float flicker = .8f + .2f * Mathf.Sin(time * 36f + phase);
                p.Glow(breach, radius * 2.6f * flicker, Ember);
                p.Glow(breach, radius * flicker, Hot);
            }
        }

        static void Beacon(MeshPainter p, Vector2 center, Color light, float radius, float blink)
        {
            light.a = .26f + .74f * blink;
            p.Glow(center, radius * (1.1f + 1.35f * blink), light);
            p.Glow(center, radius * .73f, new Color(1, 1, 1, blink));
        }

        static Vector2 Breach(ShipInstance ship, RectTransform sprite, int index)
        {
            float x = ship.ArchetypeId == 6 ? .03f : .10f; // Wasp has a narrow waist.
            var mount = new Vector3(index % 2 == 0 ? x : -x, -.12f, 0);
            return sprite.localPosition + sprite.localRotation * (mount * sprite.sizeDelta.x);
        }

        public struct Leak
        {
            public Vector2 Origin, Velocity;
            public float Size, Born;
        }

        public static Leak Emit(ShipInstance ship, RectTransform sprite, int index, float time)
        {
            float side = index % 2 == 0 ? 1f : -1f;
            float scatter = .38f * Mathf.Sin(time * 29f + index * 2.4f);
            return new Leak
            {
                Origin = Breach(ship, sprite, index),
                Velocity = sprite.localRotation * new Vector3(side * (.73f + scatter), -1.03f, 0),
                Size = sprite.sizeDelta.x, Born = time
            };
        }

        public static void Smoke(MeshPainter p, in Leak leak, float time)
        {
            float age = time - leak.Born;
            float t = age / LeakLife;
            Vector2 center = leak.Origin + leak.Velocity * (leak.Size * age);
            float radius = leak.Size * (.12f + .34f * t);
            float fade = (1f - t) * Mathf.Min(1f, t * 7f);
            p.Glow(center, radius, new Color(.46f, .51f, .61f, fade * .62f));
            p.Glow(center - Vector2.up * (radius * .14f), radius * .87f, new Color(.06f, .05f, .11f, fade * .87f));
        }

        public static void Sparks(MeshPainter p, in Leak leak, float time)
        {
            float t = (time - leak.Born) / .31f;
            if (t >= 1f) return;
            Vector2 pos = leak.Origin + leak.Velocity * (leak.Size * .56f * t);
            Color spark = Color.Lerp(Hot, Ember, t);
            spark.a = 1f - t * t;
            p.Light(pos, leak.Velocity.normalized, 8f * (1f - t), 2.9f, spark);
            p.Glow(pos, 5f, spark);
        }
    }
}
