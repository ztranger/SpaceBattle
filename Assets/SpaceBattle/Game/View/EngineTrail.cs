using System.Collections.Generic;
using UnityEngine;

namespace SpaceBattle.Game.View
{
    /// <summary>One short pose history drives all nozzles of a ship, in battle canvas space.</summary>
    internal sealed class EngineTrail
    {
        const float Lifetime = 0.62f;
        const float SampleInterval = 0.033f;

        // Offsets from the sprite centre in fractions of its square, +Y towards the stern.
        // Use the art ID: ships with the same combat role have different engine layouts.
        static readonly Vector2[][] Mounts =
        {
            new[] { new Vector2(0, .41f) },                                      // Spark
            Pair(.069f, .285f),                                                  // Swift
            Pair(.165f, .22f),                                                   // Bastion
            new[] { new Vector2(0, .41f) },                                      // Lance
            Pair(.094f, .41f),                                                   // Vector
            new[] { new Vector2(-.18f, .40f), new Vector2(0, .40f), new Vector2(.18f, .40f) }, // Pulsar
            new[] { new Vector2(0, .39f) },                                      // Wasp
            Pair(.125f, .105f),                                                  // Phantom
            new[] { new Vector2(-.207f, .41f), new Vector2(-.069f, .41f),
                    new Vector2(.069f, .41f), new Vector2(.207f, .41f) },         // Citadel
            Pair(.13f, .425f),                                                   // Rift
            Pair(.105f, .38f),                                                   // Aegis
            new[] { new Vector2(-.225f, .405f), new Vector2(-.145f, .40f), new Vector2(-.064f, .39f),
                    new Vector2(.064f, .39f), new Vector2(.145f, .40f), new Vector2(.225f, .405f) } // Leviathan
        };

        static Vector2[] Pair(float x, float y) => new[] { new Vector2(-x, y), new Vector2(x, y) };

        struct Pose
        {
            public Vector2 Position, Back;
            public float Time, Beam;
            public Vector2 Right => Vector2.Perpendicular(Back);
            public Vector2 Nozzle(Vector2 mount) => Position + Back * mount.y + Right * (mount.x * Beam);
        }

        readonly List<Pose> history = new List<Pose>(22);
        readonly Vector2[] mounts;
        readonly Color jet, tail, core;
        readonly float size, radius, phase;
        Pose head;
        float time, power;
        bool alive, moving;

        /// <param name="paint">Color of the player's choice instead of the fleet's own.</param>
        public EngineTrail(int id, bool ally, float size, int index, Color? paint = null)
        {
            mounts = id >= 0 && id < Mounts.Length ? Mounts[id] : Mounts[0];
            this.size = size;
            radius = Mathf.Clamp(size * .11f / Mathf.Sqrt(mounts.Length), 4.5f, 9f);
            phase = index * 2.4f;
            jet = ally ? new Color32(38, 222, 255, 255) : new Color32(255, 112, 30, 255);
            tail = ally ? new Color32(42, 91, 255, 255) : new Color32(255, 32, 65, 255);
            core = ally ? new Color32(202, 255, 255, 255) : new Color32(255, 242, 174, 255);
            if (paint == null) return;
            jet = paint.Value;
            Color.RGBToHSV(jet, out float hue, out float saturation, out float value);
            tail = Color.HSVToRGB(hue, Mathf.Min(1f, saturation * 1.25f), value * .8f);
            core = Color.Lerp(jet, Color.white, .75f);
        }

        /// <summary>Moves the whole wake, for a ship that flies in place.</summary>
        public void Drift(Vector2 offset)
        {
            for (int i = 0; i < history.Count; i++)
            {
                Pose pose = history[i];
                pose.Position += offset;
                history[i] = pose;
            }
            head.Position += offset;
        }

        void Age(float dt)
        {
            time += dt;
            while (history.Count > 0 && time - history[0].Time >= Lifetime)
                history.RemoveAt(0);

            // Diffuse abrupt changes of bearing along the wake. Keep the live nozzle fixed.
            float blend = Mathf.Min(.45f, dt * 8f);
            for (int i = 1; i < history.Count; i++)
            {
                Pose pose = history[i];
                Vector2 next = i + 1 < history.Count ? history[i + 1].Back : moving ? head.Back : pose.Back;
                pose.Back = Vector2.Lerp(pose.Back, (history[i - 1].Back + next) * .5f, blend).normalized;
                history[i] = pose;
            }
        }

        public void Coast(float dt)
        {
            if (moving) history.Add(head);
            Age(dt);
            alive = moving = false;
        }

        public void Advance(float dt, Vector2 position, Vector2 back, float beam)
        {
            if (alive && dt <= 0f) return;
            Age(dt);
            // Actual interpolated displacement excludes aiming in place and the final frozen tick.
            float distance = (position - head.Position).magnitude;
            bool travelling = alive && dt < Lifetime && distance > .001f;
            if (travelling && (!moving || history.Count == 0))
            {
                history.Clear();
                history.Add(head);
            }
            else if (moving && dt < Lifetime && (!travelling || head.Time - history[history.Count - 1].Time >= SampleInterval))
                history.Add(head);

            moving = travelling;
            alive = true;
            head = new Pose { Position = position, Back = back, Beam = beam, Time = time };
            float throttle = moving ? Mathf.Clamp(.36f + distance / (dt * 260f), .45f, 1f) : 0f;
            power = Mathf.MoveTowards(power, throttle, dt * (moving ? 9f : 5f));
        }

        public void Paint(MeshPainter p)
        {
            if (!alive && history.Count == 0) return;
            for (int i = 0; i < mounts.Length; i++)
            {
                Vector2 mount = mounts[i] * size;
                if (history.Count > 0) PaintTrail(p, mount);
                if (!alive) continue;

                Vector2 origin = head.Nozzle(mount);
                float pulse = 1f + .085f * Mathf.Sin(time * 29f + phase + i) + .05f * Mathf.Sin(time * 47f + phase);
                float length = size * (.06f + .32f * power) * pulse;
                float heat = (.42f + .58f * power) * pulse;
                Color halo = jet;
                halo.a = heat * .84f;
                Color hot = core;
                hot.a = Mathf.Clamp01(heat * 1.4f);
                p.Glow(origin, radius * (2.1f + power), halo);
                p.Light(origin + head.Back * (length * .38f), head.Back, length, radius * 1.56f, halo);
                p.Light(origin + head.Back * (length * .24f), head.Back, length * .64f, radius * .85f, hot);
                p.Glow(origin + head.Back * (radius * .38f), radius, hot);
            }
        }

        void PaintTrail(MeshPainter p, Vector2 mount)
        {
            // Older exhaust drifts away along its original bearing, even after a turn or a kill.
            for (int i = 0; i < history.Count + (moving ? 1 : 0); i++)
            {
                Pose pose = i < history.Count ? history[i] : head;
                float t = Mathf.Clamp01((time - pose.Time) / Lifetime);
                Vector2 center = pose.Nozzle(mount) + pose.Back * (size * .68f * t);
                Color color = Color.Lerp(jet, tail, t * 1.5f);
                color.a = i == 0 ? 0f : .91f * (1f - t) * (1f - t);
                if (!moving) color.a *= Mathf.Clamp01((history.Count - 1 - i) * .5f);
                p.RibbonPoint(center, pose.Right * (radius * (1.7f - 1.35f * t)), color, i > 0);
            }
        }
    }
}
