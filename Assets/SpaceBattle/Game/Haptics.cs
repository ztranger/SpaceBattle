using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace SpaceBattle.Game
{
    /// <summary>
    /// Short taps of the phone's motor. Handheld.Vibrate is not used: it always buzzes for
    /// about half a second, which is too long for a battle.
    /// </summary>
    public static class Haptics
    {
        public static bool On = true;

        static float lastTap = float.NegativeInfinity;

        /// <summary>False on devices without a motor. The editor has none either, but shows the option.</summary>
        public static bool Supported => Application.isEditor || SystemInfo.supportsVibration;

        /// <summary>A tap for a small event; frequent ones merge.</summary>
        public static void Light()
        {
            if (Time.unscaledTime - lastTap < 0.12f) return;
            lastTap = Time.unscaledTime;
            Play(false);
        }

        /// <summary>A strong tap for the end of a duel.</summary>
        public static void Heavy() => Play(true);

        static void Play(bool heavy)
        {
            if (!On || !SystemInfo.supportsVibration) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            Vibrate(heavy ? 60 : 15, heavy ? 200 : 90);
#elif UNITY_IOS && !UNITY_EDITOR
            StarDraftHapticImpact(heavy ? 2 : 0);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject vibrator;
        static int apiLevel;

        // The permission is added by the editor's VibrationPermission.
        static void Vibrate(long milliseconds, int amplitude)
        {
            if (vibrator == null)
            {
                using (var version = new AndroidJavaClass("android.os.Build$VERSION")) apiLevel = version.GetStatic<int>("SDK_INT");
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (vibrator == null) return;
            }

            if (apiLevel < 26)
            {
                vibrator.Call("vibrate", milliseconds);
                return;
            }
            using (var effects = new AndroidJavaClass("android.os.VibrationEffect"))
            using (var effect = effects.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, amplitude))
                vibrator.Call("vibrate", effect);
        }
#elif UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        static extern void StarDraftHapticImpact(int style); // Plugins/iOS/Haptics.mm
#endif
    }
}
