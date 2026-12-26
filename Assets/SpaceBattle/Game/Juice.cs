using UnityEngine;

namespace SpaceBattle.Game
{
    /// <summary>Screen-shake accumulator, shared between the battle view and AppRoot.</summary>
    public static class Juice
    {
        public static float ShakeAmount;

        public static void Shake(float amount) => ShakeAmount = Mathf.Max(ShakeAmount, amount);
    }
}
