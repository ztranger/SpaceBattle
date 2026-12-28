using System.Collections.Generic;
using UnityEngine;
using SpaceBattle.Data;

namespace SpaceBattle.Game.View
{
    /// <summary>Shared materials of ships, one per paint, so that ships of one paint are drawn together.</summary>
    internal static class ShipMaterials
    {
        static readonly int PaintId = Shader.PropertyToID("_Paint"), IconId = Shader.PropertyToID("_Icon");
        static readonly Dictionary<(string paint, bool icon), Material> materials = new Dictionary<(string, bool), Material>();
        static Material glow;

        /// <summary>Additive light of engines and shots.</summary>
        public static Material Glow => glow != null ? glow : (glow = new Material(Resources.Load<Shader>("BattleGlow")));

        /// <summary>For ships in battle: the graphic's color carries effects, see ShipSprite.shader.</summary>
        public static Material Battle(Cosmetic paint) => Get(paint, false);

        /// <summary>For ships in menus: the graphic's color is a plain tint. Null, the default UI material, for the stock look.</summary>
        public static Material Icon(Cosmetic paint) => paint == null ? null : Get(paint, true);

        static Material Get(Cosmetic paint, bool icon)
        {
            var key = (paint != null ? paint.key : "", icon);
            if (materials.TryGetValue(key, out var material) && material != null) return material;

            material = new Material(Resources.Load<Shader>("ShipSprite"));
            material.SetFloat(IconId, icon ? 1f : 0f);
            if (paint != null)
            {
                Color c = paint.color;
                material.SetVector(PaintId, new Vector4(c.r, c.g, c.b, 1f)); // a vector, so that it stays in sRGB
            }
            materials[key] = material;
            return material;
        }
    }
}
