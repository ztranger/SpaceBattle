using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Onboarding tip ids (bit positions in PlayerProfile.tutorialSeen).</summary>
    internal static class Tutorial
    {
        public const int Hangar = 0;
        public const int Draft = 1;
        public const int Battle = 2;
        public const int Result = 3;
    }

    /// <summary>
    /// A full-screen coach overlay: dims and blocks the screen underneath, shows a
    /// titled message, and dismisses on "Понятно". Used for the first-match tutorial.
    /// </summary>
    internal static class Coach
    {
        public static void Show(RectTransform host, string title, string body, UnityAction onDismiss)
        {
            var overlay = UiFactory.Node("Coach", host, 0, 0, 1080, 1920);
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.offsetMin = Vector2.zero;
            overlay.offsetMax = Vector2.zero;

            var dim = overlay.gameObject.AddComponent<Image>();
            dim.color = new Color(0.03f, 0.06f, 0.12f, 0.9f);
            dim.raycastTarget = true; // swallow taps meant for the screen underneath

            UiFactory.Panel(overlay, 80, 640, 920, 660, Theme.Raised);
            UiFactory.Label(overlay, 120, 690, 840, 48, Loc.Tr("tut.tag"), 28, Theme.Mint, true);
            UiFactory.Label(overlay, 120, 748, 840, 84, title, 50, Color.white, true);
            UiFactory.Label(overlay, 120, 846, 840, 290, body, 32, Theme.Muted, false, TextAnchor.UpperLeft);

            UiFactory.Button(overlay, 120, 1156, 840, 110, Theme.Mint, () =>
            {
                Object.Destroy(overlay.gameObject);
                onDismiss?.Invoke();
            }, out var ok);
            UiFactory.Label(ok, 0, 0, 840, 110, Loc.Tr("common.ok"), 40, Theme.Ink, true, TextAnchor.MiddleCenter);
        }
    }
}
