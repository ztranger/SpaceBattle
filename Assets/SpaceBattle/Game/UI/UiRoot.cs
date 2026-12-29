using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using SpaceBattle.Meta;
using Random = UnityEngine.Random;

namespace SpaceBattle.Game.UI
{
    /// <summary>
    /// Owns the runtime canvas: picks the portrait or landscape design by the shape of the
    /// safe area, fits it in, applies screen shake and hears the system's "back". Screens are built inside <see cref="Host"/>.
    /// </summary>
    public sealed class UiRoot : MonoBehaviour
    {
        CanvasScaler scaler;
        RectTransform safeArea;
        Image sky;
        AspectRatioFitter cover;
        InputAction back;

        public RectTransform Host { get; private set; }

        public ScreenLayout Layout { get; private set; }
        internal ShipArtStyle Style { get; private set; }

        internal void ApplyStyle(ShipArtStyle style)
        {
            Style = style;
            var art = style == ShipArtStyle.Cartoon ? MenuSprite.Spaceport :
                style == ShipArtStyle.Realistic ? MenuSprite.Bridge : MenuSprite.Orbit;
            sky.sprite = UiFactory.SpriteFor(art);
            cover.aspectRatio = sky.sprite.rect.width / sky.sprite.rect.height;
        }

        /// <summary>Raised when the screen has turned and Host has its new size: redraw what is in it.</summary>
        public event Action LayoutChanged;

        /// <summary>Raised on Android's back button or gesture, and on Escape: Unity passes both on as this key.</summary>
        public event Action BackPressed;

        public static UiRoot Create(Transform parent)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Theme.Ink;
            }

            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetParent(parent, false);
            }

            var go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; // FitLayout sets the scale factor

            var root = go.AddComponent<UiRoot>();
            root.scaler = scaler;
            UiFactory.FullScreen("Background", go.transform, Theme.Ink);
            root.sky = UiFactory.Art(go.transform, 0, 0, 0, 0, MenuSprite.Orbit);
            root.sky.rectTransform.anchorMin = root.sky.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            root.cover = root.sky.gameObject.AddComponent<AspectRatioFitter>();
            root.ApplyStyle(ShipArtStyle.Classic);
            root.cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            UiFactory.FullScreen("Shade", go.transform, new Color(0.01f, 0.03f, 0.08f, 0.76f));
            root.safeArea = UiFactory.Stretch("SafeArea", go.transform);
            var size = root.Layout.DesignSize();
            root.Host = UiFactory.Centered("Host", root.safeArea, size.x, size.y);
            root.FitLayout();
            return root;
        }

        void Awake()
        {
            // An action, because Android's back gesture presses and releases the key at once:
            // looking at the key once a frame could miss it.
            back = new InputAction("Back", InputActionType.Button, "<Keyboard>/escape");
            back.performed += _ => BackPressed?.Invoke();
            back.Enable();
        }

        void OnDestroy() => back.Dispose();

        void Update()
        {
            FitLayout();
            ApplyShake();
        }

        // Scales the design to fit (contain) inside the safe area, centered — so nothing
        // is clipped by notches, rounded corners or the home indicator, and nothing
        // falls off-screen on any aspect ratio. The scale goes through the canvas, not
        // Host.localScale, so that text is rasterized at its on-screen size.
        void FitLayout() => ApplySafeArea(Screen.safeArea, Screen.width, Screen.height);

        /// <summary>Fits the design into the safe area of a screen of the given size, in pixels.</summary>
        public void ApplySafeArea(Rect sa, float screenW, float screenH)
        {
            // A minimized window can report an empty screen: keep the last good layout.
            if (screenW <= 0f || screenH <= 0f || sa.width <= 0f || sa.height <= 0f) return;

            safeArea.anchorMin = new Vector2(sa.xMin / screenW, sa.yMin / screenH);
            safeArea.anchorMax = new Vector2(sa.xMax / screenW, sa.yMax / screenH);
            safeArea.offsetMin = Vector2.zero;
            safeArea.offsetMax = Vector2.zero;

            var layout = ScreenLayouts.Choose(Layout, sa.width, sa.height);
            var design = layout.DesignSize();
            float scale = Mathf.Min(sa.width / design.x, sa.height / design.y);
            if (!Mathf.Approximately(scaler.scaleFactor, scale))
            {
                scaler.scaleFactor = scale;
                // uGUI does not redraw existing text for a new scale by itself: it would stay blurry.
                foreach (var text in GetComponentsInChildren<Text>(true)) text.SetVerticesDirty();
            }

            if (layout == Layout) return;
            Layout = layout;
            Host.sizeDelta = design;
            LayoutChanged?.Invoke();
        }

        // Screen shake for Overlay UI: nudge the whole design container by a quick
        // decaying random offset (set by explosions and match end via Juice). The offset
        // is in design units, so it looks the same on every screen size.
        void ApplyShake()
        {
            if (Juice.ShakeAmount > 0.1f)
            {
                Juice.ShakeAmount = Mathf.Max(0f, Juice.ShakeAmount - Time.deltaTime * 45f);
                Host.anchoredPosition = Random.insideUnitCircle * Juice.ShakeAmount;
            }
            else if (Host.anchoredPosition != Vector2.zero)
            {
                Host.anchoredPosition = Vector2.zero;
            }
        }
    }
}
