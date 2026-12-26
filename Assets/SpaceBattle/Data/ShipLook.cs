using System;
using UnityEngine;

namespace SpaceBattle.Data
{
    /// <summary>
    /// How a ship is drawn by the procedural renderer: hull color and silhouette, in
    /// units of the ship's half-size.
    /// </summary>
    [Serializable]
    public struct ShipLook
    {
        public Color32 color;
        [Tooltip("Half of the wing span.")] public float wing;
        [Tooltip("How far the nose reaches forward.")] public float nose;
        [Tooltip("Wing tip position; more negative = swept further back.")] public float sweep;

        public ShipLook(Color32 color, float wing, float nose, float sweep)
        {
            this.color = color;
            this.wing = wing;
            this.nose = nose;
            this.sweep = sweep;
        }
    }
}
