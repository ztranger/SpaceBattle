using UnityEngine;

namespace SpaceBattle.Game.UI
{
    /// <summary>The two designs every screen is laid out for.</summary>
    public enum ScreenLayout
    {
        Portrait,
        Landscape
    }

    public static class ScreenLayouts
    {
        // How far past a square the window has to go to switch, so that it does not flicker around it.
        const float Hysteresis = 1.1f;

        public static Vector2 DesignSize(this ScreenLayout layout)
            => layout == ScreenLayout.Landscape ? new Vector2(1920f, 1080f) : new Vector2(1080f, 1920f);

        /// <summary>
        /// The layout for an area of the given shape. Goes by the shape and not by the
        /// device orientation, so that browser windows and split screens work the same way.
        /// </summary>
        public static ScreenLayout Choose(ScreenLayout current, float width, float height)
        {
            if (width > height * Hysteresis) return ScreenLayout.Landscape;
            if (height > width * Hysteresis) return ScreenLayout.Portrait;
            return current;
        }
    }
}
