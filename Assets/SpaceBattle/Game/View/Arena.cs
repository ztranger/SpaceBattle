using UnityEngine;

namespace SpaceBattle.Game.View
{
    /// <summary>Art direction for one league. Positions are normalized from the lower left.</summary>
    public readonly struct Arena
    {
        public readonly string Sky;
        public readonly int Landmark;
        public readonly Vector2 Anchor;
        public readonly float Scale;
        public readonly Color32 Light;

        public Arena(string sky, int landmark, float x, float y, float scale, Color32 light)
        {
            Sky = sky;
            Landmark = landmark;
            Anchor = new Vector2(x, y);
            Scale = scale;
            Light = light;
        }
    }

    public static class Arenas
    {
        public static readonly Arena[] ByTier =
        {
            new Arena("Bronze",   0, .86f, .83f, .46f, new Color32(255, 190, 133, 255)),
            new Arena("Silver",   1, .15f, .82f, .53f, new Color32(152, 218, 255, 255)),
            new Arena("Gold",     2, .86f, .84f, .40f, new Color32(255, 206, 106, 255)),
            new Arena("Platinum", 3, .86f, .18f, .48f, new Color32(109, 255, 212, 255)),
            new Arena("Diamond",  4, .16f, .83f, .47f, new Color32(207, 159, 255, 255)),
            new Arena("Legend",   5, .82f, .81f, .57f, new Color32(255, 131, 105, 255))
        };

        public static Arena ForTier(int tier) => ByTier[Mathf.Clamp(tier, 0, ByTier.Length - 1)];
    }
}
