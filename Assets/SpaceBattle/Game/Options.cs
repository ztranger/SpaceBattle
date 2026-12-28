using UnityEngine;
using SpaceBattle.Meta;

namespace SpaceBattle.Game
{
    /// <summary>Passes the player's options on to what they control.</summary>
    public static class Options
    {
        const int SmoothFps = 60, SavingFps = 30;

        /// <summary>False in a browser: it sets the pace itself.</summary>
        public static bool FrameRateSupported => Application.isEditor || Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer;

        public static void Apply(ProfileService profiles)
        {
            Sfx.SoundOn = profiles.IsOn(GameOption.Sound);
            Sfx.MusicOn = profiles.IsOn(GameOption.Music);
            Haptics.On = profiles.IsOn(GameOption.Vibration);
            Juice.On = profiles.IsOn(GameOption.Shake);
            // Only drawing gets rarer: battles are simulated in fixed ticks.
            if (FrameRateSupported) Application.targetFrameRate = profiles.IsOn(GameOption.Smooth) ? SmoothFps : SavingFps;
        }
    }
}
