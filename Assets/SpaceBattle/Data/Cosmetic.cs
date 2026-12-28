using System;
using UnityEngine;

namespace SpaceBattle.Data
{
    public enum CosmeticSlot { Paint, Trail }

    /// <summary>
    /// A look for one ship: it never changes the ship's strength. The player gets it for the
    /// ship's mastery, buys it for cores, or either of the two. The Commander Path gives its
    /// own looks to every ship at once, and so does a season.
    /// </summary>
    [Serializable]
    public sealed class Cosmetic
    {
        [Tooltip("Its name is the string cosmetic.<key>.")] public string key;
        public CosmeticSlot slot;
        [Tooltip("Keep away from red and orange: those are the enemy's.")] public Color32 color;
        [Tooltip("Free from this mastery level, 0 = never.")] public int masteryLevel;
        [Tooltip("Price in cores, 0 = not for sale.")] public int cores;
        [Tooltip("Free for every ship from this level of the Commander Path, 0 = never.")] public int commanderLevel;
        [Tooltip("The seasons that give it, in turn: 1, 2, 3... 0 = none. Free for every ship once won.")] public int season;

        public Cosmetic(string key, CosmeticSlot slot, Color32 color, int masteryLevel, int cores, int commanderLevel = 0, int season = 0)
        {
            this.key = key;
            this.slot = slot;
            this.color = color;
            this.masteryLevel = masteryLevel;
            this.cores = cores;
            this.commanderLevel = commanderLevel;
            this.season = season;
        }
    }
}
