using UnityEngine;
using UnityEngine.UI;

namespace SpaceBattle.Game.View
{
    /// <summary>Painted league sky. Only the scenery moves, never the field or the HUD.</summary>
    public sealed class SkyView : RawImage
    {
        const string Art = "Arenas/";
        // Normalized anchor and diameter relative to the shorter side.
        static readonly Vector3[] Belt =
        {
            new Vector3(.06f, .29f, .135f), new Vector3(.14f, .19f, .06f),
            new Vector3(.21f, .13f, .034f), new Vector3(.09f, .38f, .041f),
            new Vector3(.94f, .55f, .075f), new Vector3(.875f, .51f, .033f),
            new Vector3(.96f, .64f, .106f), new Vector3(.29f, .94f, .065f)
        };

        Arena arena;
        RawImage landmark;
        readonly RawImage[] rocks = new RawImage[Belt.Length];
        MeshLayer stars, dust;
        static Material glow;
        Vector2 drift;
        float clock;

        public void Show(Arena theme)
        {
            arena = theme;
            texture = Resources.Load<Texture2D>(Art + theme.Sky);
            color = new Color(.88f, .88f, .94f);
            if (landmark == null)
            {
                if (glow == null) glow = new Material(Resources.Load<Shader>("BattleGlow"));
                stars = Lights("Stars");
                stars.Paint = p => PaintLights(p, false);
                landmark = Layer<RawImage>("Landmark");
                landmark.texture = Resources.Load<Texture2D>(Art + "Landmarks");
                Texture2D debris = Resources.Load<Texture2D>(Art + "Debris");
                for (int i = 0; i < rocks.Length; i++)
                {
                    rocks[i] = Layer<RawImage>("Asteroid");
                    rocks[i].texture = debris;
                }
                dust = Lights("Dust");
                dust.Paint = p => PaintLights(p, true);
                var shade = Layer<MeshLayer>("HudShade");
                Stretch(shade.rectTransform);
                shade.Paint = PaintShade;
            }
            landmark.uvRect = Cell(theme.Landmark);
            landmark.color = new Color(.62f, .65f, .74f, .94f);
            for (int i = 0; i < rocks.Length; i++)
            {
                rocks[i].uvRect = Cell((i * 5 + theme.Landmark + 1) % 6);
                Color tint = Color.Lerp(Color.white, theme.Light, .64f);
                tint.a = .77f;
                rocks[i].color = tint;
            }
            Animate(Time.time);
        }

        // A small inset keeps filtering inside each cell of the two 3x2 atlases.
        static Rect Cell(int index)
        {
            const float pad = .008f;
            return new Rect((index % 3 + pad) / 3, (1 - index / 3 + pad) / 2,
                (1 - 2 * pad) / 3, (1 - 2 * pad) / 2);
        }

        T Layer<T>(string label) where T : MaskableGraphic
        {
            var node = new GameObject(label, typeof(RectTransform), typeof(CanvasRenderer));
            node.transform.SetParent(transform, false);
            var layer = node.AddComponent<T>();
            layer.raycastTarget = false;
            return layer;
        }

        MeshLayer Lights(string label)
        {
            var layer = Layer<MeshLayer>(label);
            Stretch(layer.rectTransform);
            layer.material = glow;
            return layer;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        void Update() => Animate(Time.time);

        void Animate(float seconds)
        {
            if (landmark == null) return;
            Vector2 size = rectTransform.rect.size;
            float unit = Mathf.Min(size.x, size.y);
            if (unit <= 0f) return;
            clock = seconds;
            // All depths share one slow camera path. Global time keeps it continuous on redraw.
            drift = new Vector2(Mathf.Sin(clock * .30f), .65f * Mathf.Sin(clock * .41f + .8f)) * unit;
            float span = Mathf.Max(size.x, size.y) * 1.06f;
            // Preserve a band of painted clouds even on very wide screens.
            Vector2 crop = Vector2.Max(size / span, Vector2.one * .71f);
            uvRect = new Rect((Vector2.one - crop) * .5f - drift * (.014f / span), crop);

            Place(landmark.rectTransform, arena.Anchor, unit * arena.Scale, size, .034f, false);
            for (int i = 0; i < rocks.Length; i++)
            {
                Vector3 rock = Belt[i];
                Vector2 anchor = rock;
                if (arena.Anchor.x < .5f) anchor.x = 1 - anchor.x;
                if (arena.Anchor.y < .5f) anchor.y = 1 - anchor.y;
                float depth = .042f + rock.z * .29f;
                var rt = rocks[i].rectTransform;
                Place(rt, anchor, unit * rock.z, size, depth, true);
                float spin = (i % 2 == 0 ? 1f : -1f) * (2f + i * .47f);
                rt.localRotation = Quaternion.Euler(0, 0, i * 58f + clock * spin);
            }
            stars.SetVerticesDirty();
            dust.SetVerticesDirty();
        }

        void Place(RectTransform rt, Vector2 anchor, float diameter, Vector2 field, float depth, bool rotating)
        {
            // Reserve the entire orbit, including the corners of a spinning rock.
            float radius = diameter * (rotating ? .708f : .5f);
            float travel = depth * Mathf.Min(field.x, field.y);
            float x = Mathf.Min(.5f, (radius + travel) / field.x);
            float y = Mathf.Min(.5f, (radius + .65f * travel) / field.y);
            anchor.x = Mathf.Clamp(anchor.x, x, 1f - x);
            anchor.y = Mathf.Clamp(anchor.y, y, 1f - y);
            if (rt.anchorMin != anchor) rt.anchorMin = rt.anchorMax = anchor;
            if (rt.sizeDelta.x != diameter) rt.sizeDelta = Vector2.one * diameter;
            rt.anchoredPosition = drift * depth;
        }

        void PaintLights(MeshPainter p, bool near)
        {
            var area = stars.rectTransform.rect;
            if (area.width <= 0f || area.height <= 0f) return;
            Vector2 offset = drift * (near ? .16f : .024f);
            int count = near ? 32 : 78;
            for (int n = 1; n <= count; n++)
            {
                float phase = n * 2.4f;
                float x = Mathf.Repeat(n * .618034f + (near ? .2f - clock * .016f : 0f) + offset.x / area.width, 1f);
                float y = Mathf.Repeat(n * n * .414214f + (near ? clock * .007f : 0f) + offset.y / area.height, 1f);
                Vector2 point = area.min + Vector2.Scale(area.size, new Vector2(x, y));
                float edge = Mathf.Min(area.width * Mathf.Min(x, 1 - x), area.height * Mathf.Min(y, 1 - y));
                if (edge < 13f) continue;
                Color light = near ? (Color)arena.Light : Color.Lerp(arena.Light, Color.white, .65f);
                light.a = Mathf.Clamp01((edge - 13f) / 32f) * (.58f + .29f * Mathf.Sin(phase + clock * (1.2f + n % 3 * .4f)));
                if (near)
                {
                    light.a *= .53f;
                    p.Glow(point, 4f + n % 5, light);
                }
                else
                {
                    p.Glow(point, 2.6f + n % 3, light);
                    if (n % 11 != 0) continue;
                    p.Light(point, Vector2.right, 12, 1.8f, light);
                    p.Light(point, Vector2.up, 8, 1.8f, light);
                }
            }
        }

        void PaintShade(MeshPainter p)
        {
            var half = rectTransform.rect.size * .5f;
            Color32 shade = new Color32(3, 7, 24, 192);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector2 left = new Vector2(-half.x, sign * half.y);
                Vector2 right = new Vector2(half.x, sign * half.y);
                Vector2 inset = Vector2.down * (sign * 114);
                p.Quad(left, right, right + inset, left + inset, shade, shade, Color.clear, Color.clear);
            }
        }
    }
}
