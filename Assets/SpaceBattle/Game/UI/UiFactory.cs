using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using SpaceBattle.Data;
using SpaceBattle.Game.View;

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

        public static Button Button(Transform parent, float x, float y, float w, float h, Color color, UnityAction onClick, out RectTransform rect)
        {
            rect = Node("Button", parent, x, y, w, h);
            var img = rect.gameObject.AddComponent<Image>();
            img.color = color;
            var btn = rect.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(Sfx.Click);
            if (onClick != null) btn.onClick.AddListener(onClick);
            return btn;
        }

        /// <summary>A button with a centered bold caption.</summary>
        public static Button TextButton(Transform parent, float x, float y, float w, float h, Color color, string text, int size, Color textColor, UnityAction onClick)
        {
            var btn = Button(parent, x, y, w, h, color, onClick, out var rect);
            Label(rect, 0, 0, w, h, text, size, textColor, true, TextAnchor.MiddleCenter);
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

        public static Image ShipIcon(Transform parent, float x, float y, float w, float h, in ShipLook look)
        {
            var icon = Graphic<Image>("Icon", parent, x, y, w, h);
            // preserveAspect aligns the sprite to the pivot, so the pivot has to be the center.
            icon.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            icon.rectTransform.anchoredPosition = new Vector2(x + w / 2f, -y - h / 2f);
            icon.sprite = look.sprite;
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
        /// Creates a vertical scroll view and returns its content RectTransform
        /// (top-left origin, y downward). Add children at y = index * rowHeight.
        /// </summary>
        public static RectTransform ScrollView(string name, Transform parent, float x, float y, float w, float h, float contentHeight)
        {
            var viewport = Node(name, parent, x, y, w, h);
            var catcher = viewport.gameObject.AddComponent<Image>();
            catcher.color = new Color(0f, 0f, 0f, 0f); // invisible, but receives drags
            catcher.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();

            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            var content = Node("Content", viewport, 0, 0, w, Mathf.Max(h, contentHeight));
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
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
