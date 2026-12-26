using UnityEngine;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Shown when generated content is missing.</summary>
    internal static class ErrorScreen
    {
        public static void Build(AppRoot app, RectTransform host)
        {
            UiFactory.Label(host, 60, 180, 960, 160, Loc.Tr("error.title"), 60, Theme.Sand, true, TextAnchor.UpperLeft);
            UiFactory.Label(host, 60, 360, 960, 600, Loc.Tr("error.body"), 40, Color.white, false, TextAnchor.UpperLeft);
        }
    }
}
