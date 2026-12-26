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
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;

            var root = go.AddComponent<UiRoot>();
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
        // falls off-screen on any aspect ratio.
        void FitLayout() => ApplySafeArea(Screen.safeArea, Screen.width, Screen.height);

        void ApplySafeArea(Rect sa, float screenW, float screenH)
        {
            float sw = Mathf.Max(1f, screenW), sh = Mathf.Max(1f, screenH);
            safeArea.anchorMin = new Vector2(sa.xMin / sw, sa.yMin / sh);
            safeArea.anchorMax = new Vector2(sa.xMax / sw, sa.yMax / sh);
            safeArea.offsetMin = Vector2.zero;
            safeArea.offsetMax = Vector2.zero;

            float scale = Mathf.Min(sa.width / DesignWidth, sa.height / DesignHeight);
            Host.localScale = new Vector3(scale, scale, 1f);
        }

        // Screen shake for Overlay UI: nudge the whole design container by a quick
        // decaying random offset (set by explosions and match end via Juice).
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
