using UnityEngine;

namespace SpaceBattle.Game
{
    /// <summary>Screen-shake accumulator, shared between the battle visuals and UiRoot.</summary>
    public static class Juice
    {
        public static bool On = true;
        public static float ShakeAmount;

        public static void Shake(float amount)
        {
            if (On) ShakeAmount = Mathf.Max(ShakeAmount, amount);
        }
    }
}
