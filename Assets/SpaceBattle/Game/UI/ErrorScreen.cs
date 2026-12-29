using UnityEngine;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Shown when generated content is missing.</summary>
    internal static class ErrorScreen
    {
        public static void Build(RectTransform host)
        {
            var message = UiFactory.Centered("Error", host, 960, 780);
            UiFactory.Label(message, 0, 0, 960, 160, Loc.Tr("error.title"), 60, Theme.Sand, true, TextAnchor.UpperLeft);
            UiFactory.Label(message, 0, 180, 960, 600, Loc.Tr("error.body"), 40, Color.white, false, TextAnchor.UpperLeft);
        }
    }
}
