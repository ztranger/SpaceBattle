using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using SpaceBattle.Data;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>
    /// Thin helpers to build the runtime UGUI. Elements are laid out in the design space of
    /// the current ScreenLayout, with the origin at the top-left and y growing downward.
    /// UiRoot fits that space into the safe area through the CanvasScaler's scale factor.
    /// </summary>
    public static class UiFactory
    {
        // The built-in font has no Cyrillic of its own, and WebGL has no system fonts to borrow it from.
        static Font regular, bold;
        public static Font Regular => regular != null ? regular : (regular = Resources.Load<Font>("Fonts/Roboto-Regular"));
        public static Font Bold => bold != null ? bold : (bold = Resources.Load<Font>("Fonts/Roboto-Bold"));

        public static RectTransform FullScreen(string name, Transform parent, Color bg)
        {
            var rt = NewRect(name, parent);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = rt.gameObject.AddComponent<Image>();
            img.color = bg;
            img.raycastTarget = false;
            return rt;
        }

        /// <summary>A transparent rect that stretches to fill its parent.</summary>
        public static RectTransform Stretch(string name, Transform parent)
        {
            var rt = NewRect(name, parent);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>A fixed-size rect centered in its parent (the design container).</summary>
        public static RectTransform Centered(string name, Transform parent, float w, float h)
        {
            var rt = NewRect(name, parent);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static RectTransform Node(string name, Transform parent, float x, float y, float w, float h)
        {
            var rt = NewRect(name, parent);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static Image Panel(Transform parent, float x, float y, float w, float h, Color color)
        {
            var img = Node("Panel", parent, x, y, w, h).gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Text Label(Transform parent, float x, float y, float w, float h, string text, int size, Color color,
            bool bold = false, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            var t = Node("Label", parent, x, y, w, h).gameObject.AddComponent<Text>();
            t.font = bold ? Bold : Regular;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        /// <summary>
        /// Shrinks a label, down to minSize, so that it stays on one line. The built-in
        /// best fit would rather keep the size and wrap.
        /// </summary>
        public static void FitText(Text text, int minSize)
        {
            float width = text.rectTransform.rect.width, needed = text.preferredWidth;
            if (needed <= width) return;
            text.fontSize = Mathf.Max(minSize, Mathf.FloorToInt(text.fontSize * width / needed));
            // Glyph widths are rounded, so they do not shrink exactly in proportion.
            while (text.fontSize > minSize && text.preferredWidth > width) text.fontSize--;
        }

        /// <summary>A progress bar; ratio is 0..1.</summary>
        public static void Bar(Transform parent, float x, float y, float w, float h, float ratio)
        {
            Panel(parent, x, y, w, h, Theme.Raised);
            Panel(parent, x, y, w * Mathf.Clamp01(ratio), h, Theme.Mint);
        }

        static readonly Dictionary<MenuSprite, Sprite> sprites = new Dictionary<MenuSprite, Sprite>();

        internal static Sprite SpriteFor(MenuSprite art)
        {
            if (!sprites.TryGetValue(art, out var sprite) || sprite == null)
                sprites[art] = sprite = Resources.Load<Sprite>("Menu/" + art);
            return sprite;
        }

        public static Image Art(Transform parent, float x, float y, float w, float h, MenuSprite art)
        {
            var image = Graphic<Image>(art.ToString(), parent, x, y, w, h);
            bool surface = art == MenuSprite.Launch || art == MenuSprite.Confirm ||
                art == MenuSprite.Panel || art == MenuSprite.Active;
            var style = surface ? parent.GetComponentInParent<UiRoot>()?.Style ?? ShipArtStyle.Classic : ShipArtStyle.Classic;
            var sprite = surface ? MenuSkin.Surface(style, art) : SpriteFor(art);
            image.sprite = sprite;
            if (sprite != null && sprite.border != Vector4.zero)
            {
                image.type = Image.Type.Sliced;
                // Keep the bevels small on compact controls and the corners square on tall cards.
                bool primary = art == MenuSprite.Launch || art == MenuSprite.Confirm;
                image.pixelsPerUnitMultiplier = primary && style == ShipArtStyle.Classic ? 1.8f : 1f;
            }
            else
            {
                image.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                image.rectTransform.anchoredPosition = new Vector2(x + w / 2, -y - h / 2);
                image.preserveAspect = true;
            }
            return image;
        }

        public static Button Button(Transform parent, float x, float y, float w, float h, MenuSprite art, UnityAction onClick, out RectTransform rect)
        {
            var img = Art(parent, x, y, w, h, art);
            rect = img.rectTransform;
            return MakeButton(img, onClick);
        }

        public static Button MakeButton(Image img, UnityAction onClick)
        {
            img.raycastTarget = true;
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.highlightedColor = new Color(0.86f, 1f, 1f);
            colors.pressedColor = new Color(0.58f, 0.72f, 0.85f);
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            btn.onClick.AddListener(Sfx.Click);
            if (onClick != null) btn.onClick.AddListener(onClick);
            return btn;
        }

        /// <summary>A button with a centered bold caption.</summary>
        public static Button TextButton(Transform parent, float x, float y, float w, float h, MenuSprite art, string text, int size, Color textColor, UnityAction onClick)
        {
            var btn = Button(parent, x, y, w, h, art, onClick, out var rect);
            Label(rect, 0, 0, w, h, text, size, textColor, true, TextAnchor.MiddleCenter);
            return btn;
        }

        /// <summary>A field to type one line into.</summary>
        /// <param name="allows">Which characters it takes.</param>
        public static InputField TextField(Transform parent, float x, float y, float w, float h, string text, int size, int limit, Predicate<char> allows)
        {
            var back = Art(parent, x, y, w, h, MenuSprite.Active);
            back.raycastTarget = true;
            var label = Label(back.transform, 36, 0, w - 72, h, "", size, Color.white, true);
            label.supportRichText = false;
            var field = back.gameObject.AddComponent<InputField>();
            field.targetGraphic = back;
            field.textComponent = label;
            field.characterLimit = limit;
            field.onValidateInput = (_, __, c) => allows(c) ? c : '\0';
            field.customCaretColor = true;
            field.caretColor = Theme.Mint;
            field.caretWidth = 4;
            field.selectionColor = new Color(Theme.Mint.r, Theme.Mint.g, Theme.Mint.b, 0.35f);
            field.text = text;
            return field;
        }

        /// <summary>The way to the settings: a gear on a small plate.</summary>
        public static Button SettingsButton(Transform parent, float x, float y, float w, float h, UnityAction onClick)
        {
            var btn = Button(parent, x, y, w, h, MenuSprite.Panel, onClick, out var rect);
            float size = h - 14;
            Art(rect, (w - size) / 2, 7, size, size, MenuSprite.Settings);
            return btn;
        }

        /// <summary>
        /// Creates a UI Graphic (e.g. BattleView) with an explicit CanvasRenderer.
        /// Graphic's [RequireComponent(CanvasRenderer)] is not reliably honored by
        /// runtime AddComponent, and a Graphic without a CanvasRenderer draws nothing.
        /// </summary>
        public static T Graphic<T>(string name, Transform parent, float x, float y, float w, float h) where T : Graphic
        {
            var node = Node(name, parent, x, y, w, h);
            node.gameObject.AddComponent<CanvasRenderer>();
            var g = node.gameObject.AddComponent<T>();
            g.raycastTarget = false;
            return g;
        }

        /// <param name="paint">The player's choice for the hull; null for the stock look.</param>
        public static Image ShipIcon(Transform parent, float x, float y, float w, float h, in ShipLook look, Cosmetic paint = null)
        {
            var icon = Graphic<Image>("Icon", parent, x, y, w, h);
            // preserveAspect aligns the sprite to the pivot, so the pivot has to be the center.
            icon.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            icon.rectTransform.anchoredPosition = new Vector2(x + w / 2f, -y - h / 2f);
            icon.sprite = look.sprite;
            if (paint != null) icon.material = ShipMaterials.Icon(paint);
            icon.preserveAspect = true;
            return icon;
        }

        public static SkyView Sky(Transform parent, float x, float y, float w, float h, Arena arena)
        {
            var sky = Graphic<SkyView>("Sky", parent, x, y, w, h);
            sky.Show(arena);
            return sky;
        }

        /// <summary>
        /// Creates a scroll view, vertical unless told otherwise, and returns its content
        /// RectTransform (top-left origin, y downward). Length is that of all the content.
        /// </summary>
        public static RectTransform ScrollView(string name, Transform parent, float x, float y, float w, float h, float length, bool horizontal = false)
        {
            var viewport = Node(name, parent, x, y, w, h);
            var catcher = viewport.gameObject.AddComponent<Image>();
            catcher.color = new Color(0f, 0f, 0f, 0f); // invisible, but receives drags
            catcher.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();

            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            var content = horizontal
                ? Node("Content", viewport, 0, 0, Mathf.Max(w, length), h)
                : Node("Content", viewport, 0, 0, w, Mathf.Max(h, length));
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = horizontal;
            scroll.vertical = !horizontal;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 35f;
            scroll.decelerationRate = 0.12f;
            return content;
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }
    }
}
