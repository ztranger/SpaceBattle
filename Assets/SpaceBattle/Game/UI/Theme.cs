using UnityEngine;

namespace SpaceBattle.Game.UI
{
    public enum MenuSprite
    {
        Orbit, Horizon, Spaceport, Bridge, Wordmark, Launch, Confirm, Active, Panel,
        Trophy, Credits, Lock, Commander, Hull, Damage, Range, Upgrade, Duel, Settings, Defeat, Victory, Draw, Cores, Achievements
    }

    public static class Theme
    {
        public static readonly Color Ink = new Color32(9, 17, 31, 255);
        public static readonly Color Raised = new Color32(35, 58, 78, 255);
        public static readonly Color Muted = new Color32(194, 214, 242, 255);
        public static readonly Color Mint = new Color32(98, 255, 231, 255);
        public static readonly Color Sand = new Color32(255, 216, 113, 255);
        public static readonly Color Enemy = new Color32(255, 110, 110, 255);
        public static readonly Color Ice = new Color32(142, 223, 255, 255);
    }
}
