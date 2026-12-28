#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
#endif

namespace SpaceBattle.Game
{
    /// <summary>Leaves the app the way Android's own apps do on "back" from their first screen.</summary>
    public static class AppExit
    {
        /// <summary>
        /// Hides the app without closing it: after an accidental "back" the player returns to the
        /// same place at once. Only Android has the button; elsewhere this does nothing.
        /// </summary>
        public static void Minimize()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                activity.Call<bool>("moveTaskToBack", true);
#endif
        }
    }
}
