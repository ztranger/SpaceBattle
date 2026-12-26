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
            var overlay = UiFactory.Stretch("Coach", host);

            var dim = overlay.gameObject.AddComponent<Image>();
            dim.color = new Color(0.03f, 0.06f, 0.12f, 0.9f);
            dim.raycastTarget = true; // swallow taps meant for the screen underneath

            var card = UiFactory.Centered("Card", overlay, 920, 660);
            UiFactory.Panel(card, 0, 0, 920, 660, Theme.Raised);
            UiFactory.Label(card, 40, 50, 840, 48, Loc.Tr("tut.tag"), 28, Theme.Mint, true);
            UiFactory.Label(card, 40, 108, 840, 84, title, 50, Color.white, true);
            UiFactory.Label(card, 40, 206, 840, 290, body, 32, Theme.Muted, false, TextAnchor.UpperLeft);

            UiFactory.Button(card, 40, 516, 840, 110, Theme.Mint, () =>
            {
                Object.Destroy(overlay.gameObject);
                onDismiss?.Invoke();
            }, out var ok);
            UiFactory.Label(ok, 0, 0, 840, 110, Loc.Tr("common.ok"), 40, Theme.Ink, true, TextAnchor.MiddleCenter);
        }
    }
}
