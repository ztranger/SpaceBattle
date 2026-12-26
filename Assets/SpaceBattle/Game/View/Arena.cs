using UnityEngine;

namespace SpaceBattle.Game.View
{
    /// <summary>A battlefield visual theme (starfield + planet colors), tied to a league.</summary>
    public struct Arena
    {
        public Color32 Deep, Haze, Star, Planet;

        public Arena(Color32 deep, Color32 haze, Color32 star, Color32 planet)
        {
            Deep = deep;
            Haze = haze;
            Star = star;
            Planet = planet;
        }
    }

    /// <summary>One arena per league tier (Bronze .. Legend). Climbing changes the sky.</summary>
    public static class Arenas
    {
        public static readonly Arena[] ByTier =
        {
            new Arena(new Color32(22, 18, 30, 255),  new Color32(50, 36, 30, 255),  new Color32(210, 180, 150, 210), new Color32(150, 100, 70, 255)),   // Bronze
            new Arena(new Color32(14, 22, 30, 255),  new Color32(38, 54, 66, 255),  new Color32(190, 205, 220, 210), new Color32(120, 140, 160, 255)),  // Silver
            new Arena(new Color32(28, 22, 10, 255),  new Color32(70, 54, 20, 255),  new Color32(240, 215, 150, 210), new Color32(200, 160, 70, 255)),   // Gold
            new Arena(new Color32(10, 24, 28, 255),  new Color32(26, 60, 66, 255),  new Color32(170, 225, 230, 210), new Color32(90, 170, 180, 255)),   // Platinum
            new Arena(new Color32(20, 14, 34, 255),  new Color32(48, 34, 74, 255),  new Color32(200, 180, 240, 210), new Color32(150, 110, 210, 255)),  // Diamond
            new Arena(new Color32(30, 12, 16, 255),  new Color32(72, 24, 30, 255),  new Color32(245, 170, 170, 210), new Color32(210, 80, 80, 255))     // Legend
        };

        /// <summary>Behind every screen, and beside it when the window is wider or taller than the design. No planet.</summary>
        public static readonly Arena Backdrop = new Arena(new Color32(9, 17, 31, 255), new Color32(15, 27, 45, 255), new Color32(190, 205, 220, 90), new Color32(0, 0, 0, 0));

        public static Arena ForTier(int tier) => ByTier[Mathf.Clamp(tier, 0, ByTier.Length - 1)];
    }
}
