using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SpaceBattle.Game.UI
{
    /// <summary>
    /// Owns the runtime canvas: fits the fixed 1080x1920 design into the device safe
    /// area and applies screen shake. Screens are built inside <see cref="Host"/>.
    /// </summary>
    public sealed class UiRoot : MonoBehaviour
    {
        const float DesignWidth = 1080f, DesignHeight = 1920f;

        CanvasScaler scaler;
        RectTransform safeArea;

        public RectTransform Host { get; private set; }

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
            root.safeArea = UiFactory.Stretch("SafeArea", go.transform);
            root.Host = UiFactory.Centered("Host", root.safeArea, DesignWidth, DesignHeight);
            root.FitLayout();
            return root;
        }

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

            float scale = Mathf.Min(sa.width / DesignWidth, sa.height / DesignHeight);
            if (Mathf.Approximately(scaler.scaleFactor, scale)) return;
            scaler.scaleFactor = scale;
            // uGUI does not redraw existing text for a new scale by itself: it would stay blurry.
            foreach (var text in GetComponentsInChildren<Text>(true)) text.SetVerticesDirty();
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
