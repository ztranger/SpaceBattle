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
    /// titled message, and dismisses on "Понятно". Used for the first-match tutorial, for news and,
    /// with a second button, for a question.
    /// </summary>
    internal static class Coach
    {
        /// <param name="yes">Text of the main button, "Понятно" by default.</param>
        /// <param name="no">Text of the second button; without it there is only one.</param>
        /// <returns>Closes the overlay for the system's "back": as "no" to a question, as read otherwise.</returns>
        public static UnityAction Show(RectTransform host, string tag, string title, string body, UnityAction onDismiss,
            string yes = null, string no = null, UnityAction onNo = null)
        {
            var overlay = UiFactory.Stretch("Coach", host);

            var dim = overlay.gameObject.AddComponent<Image>();
            dim.color = new Color(0.01f, 0.02f, 0.08f, 0.79f);
            dim.raycastTarget = true; // swallow taps meant for the screen underneath

            var card = UiFactory.Centered("Card", overlay, 920, 660);
            UiFactory.Panel(card, 14, 14, 892, 632, Theme.Ink);
            UiFactory.Art(card, 0, 0, 920, 660, MenuSprite.Active);
            UiFactory.Art(card, 370, -110, 180, 180, MenuSprite.Commander);
            UiFactory.Label(card, 40, 76, 840, 42, tag, 26, Theme.Sand, true, TextAnchor.MiddleCenter);
            UiFactory.Label(card, 40, 120, 840, 74, title, 46, Color.white, true, TextAnchor.MiddleCenter);
            UiFactory.Label(card, 52, 206, 816, 276, body, 32, Theme.Muted, false, TextAnchor.MiddleCenter);

            float x = no == null ? 140 : 376, w = no == null ? 640 : 484;
            UiFactory.TextButton(card, x, 496, w, 122, MenuSprite.Confirm, yes ?? Loc.Tr("common.ok"), 40, Theme.Ink, () => Close(overlay, onDismiss));
            if (no != null) UiFactory.TextButton(card, 60, 496, 300, 122, MenuSprite.Panel, no, 32, Color.white, () => Close(overlay, onNo));
            return () => Close(overlay, no == null ? onDismiss : onNo);
        }

        static void Close(RectTransform overlay, UnityAction then)
        {
            Object.Destroy(overlay.gameObject);
            then?.Invoke();
        }
    }
}
