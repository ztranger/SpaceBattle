using System;
using UnityEngine;

namespace SpaceBattle.Data
{
    /// <summary>How a ship is drawn. The sprite is a top-down view with the nose pointing up.</summary>
    [Serializable]
    public struct ShipLook
    {
        public Sprite sprite;
        [Tooltip("Side of the sprite's square in battle, in units of the 1080x1920 design.")] public float battleSize;
        [Min(1f), Tooltip("How fast the ship turns in battle, degrees per second. Only for show: it does not delay shots.")] public float turnSpeed;
        [Tooltip("Color of the ship's shots and of its explosion.")] public Color32 color;

        public ShipLook(Sprite sprite, float battleSize, float turnSpeed, Color32 color)
        {
            this.sprite = sprite;
            this.battleSize = battleSize;
            this.turnSpeed = turnSpeed;
            this.color = color;
        }
    }
}
