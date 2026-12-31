using System.Collections.Generic;
using SpaceBattle.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceBattle.Game.UI
{
    // One small nine-slice per surface and style, shared by every screen and canvas.
    internal static class MenuSkin
    {
        static readonly Dictionary<(ShipArtStyle, MenuSprite, Color?), Sprite> cache = new Dictionary<(ShipArtStyle, MenuSprite, Color?), Sprite>();
        static Sprite halo, pad;

        public static Sprite Surface(ShipArtStyle style, MenuSprite art, Color? accent = null)
        {
            bool primary = art == MenuSprite.Launch || art == MenuSprite.Confirm;
            if (primary && style == ShipArtStyle.Classic) return UiFactory.SpriteFor(art);
            if (cache.TryGetValue((style, art, accent), out var sprite) && sprite != null) return sprite;

            bool toy = style == ShipArtStyle.Cartoon;
            bool steel = style == ShipArtStyle.Realistic;
            bool active = art == MenuSprite.Active;
            Color top, bottom, rim;
            if (primary)
            {
                bool launch = art == MenuSprite.Launch;
                top = launch ? (toy ? Rgb(0xffef38) : Rgb(0xff9928)) : Rgb(0x74ffec);
                bottom = launch ? (toy ? Rgb(0xff9800) : Rgb(0xff7000)) : Rgb(0x2ec6d4);
                rim = launch ? Rgb(0xffdf77) : Rgb(0xcaffff);
            }
            else if (steel)
            {
                top = active ? Rgb(0x41494e) : Rgb(0x2b3945);
                bottom = Rgb(0x101820);
                rim = active ? Rgb(0xff9426) : Rgb(0x788e9d);
            }
            else
            {
                top = toy ? Rgb(active ? 0x117dca : 0x234fa0) : Rgb(active ? 0x124562 : 0x142946);
                bottom = toy ? Rgb(0x031c52) : Rgb(0x05132a);
                rim = active ? Rgb(0x51fff3) : Rgb(toy ? 0x449eff : 0x4d779c);
                if (!toy) top.a = bottom.a = 0.88f;
            }

            if (accent.HasValue) rim = accent.Value;
            const int size = 96;
            var pixels = new Color32[size * size];
            float radius = toy ? 23 : steel ? 13 : 17;
            float depth = toy ? (primary ? 9 : 5) : 2;
            float line = accent.HasValue ? 4 : toy ? 3 : active ? 2.5f : 1.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Min(x, size - 1 - x);
                float dy = Mathf.Min(y - depth, size - 1 - y);
                float edge = Distance(dx, dy, radius, steel);
                float v = (float)y / (size - 1);
                var c = Color.Lerp(bottom, top, v);
                if (toy && edge < line + 3) c = Color.Lerp(c, Color.white, 0.26f * v);
                if (edge < line) c = Color.Lerp(rim * 0.66f, rim, v);
                if (toy && y >= size - 3) c = Color.Lerp(c, Color.white, 0.55f);
                if (edge < 0)
                {
                    c = primary ? Color.Lerp(bottom, Rgb(0x721d05), 0.55f) : Rgb(0x030d20);
                    edge = Distance(dx, Mathf.Min(y, size - 1 - y), radius, steel);
                }
                c.a *= Mathf.Clamp01(edge + 1);
                pixels[y * size + x] = c;
            }
            sprite = MakeSprite(style + "." + art, size, pixels, new Vector4(26, 34, 26, 26));
            cache[(style, art, accent)] = sprite;
            return sprite;
        }

        static float Distance(float x, float y, float radius, bool cut)
        {
            if (cut) return Mathf.Min(Mathf.Min(x, y), (x + y - radius) * 0.7071f);
            float a = Mathf.Max(0, radius - x), b = Mathf.Max(0, radius - y);
            return radius - Mathf.Sqrt(a * a + b * b);
        }

        public static void Glow(Transform host, float cx, float cy, float w, float h, Color color, bool platform = false)
        {
            if (platform && pad == null) pad = Radial(true);
            if (!platform && halo == null) halo = Radial(false);
            Image image = UiFactory.Panel(host, cx - w / 2, cy - h / 2, w, h, color);
            image.sprite = platform ? pad : halo;
        }

        static Sprite Radial(bool platform)
        {
            const int size = 128;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float r = new Vector2(x - 63.5f, y - 63.5f).magnitude / 64;
                float light = Mathf.Clamp01(1 - r);
                Color c = new Color(1, 1, 1, light * light);
                if (platform && r < 0.94f)
                    c = r > 0.82f ? Rgb(0x05244c) : r > 0.74f ? Rgb(0xadffff) : Color.Lerp(Color.white, Rgb(0x00a5ed), r * 1.3f);
                pixels[y * size + x] = c;
            }
            return MakeSprite(platform ? "Pad" : "Glow", size, pixels, Vector4.zero);
        }

        static Sprite MakeSprite(string name, int size, Color32[] pixels, Vector4 border)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect, border: border);
            sprite.name = name;
            return sprite;
        }

        static Color Rgb(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
