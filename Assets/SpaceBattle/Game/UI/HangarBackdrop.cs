using UnityEngine;
using UnityEngine.UI;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Frame the artwork behind the fleet in design space, fading into the canvas at its edges.</summary>
    internal sealed class HangarBackdrop : MaskableGraphic
    {
        Sprite scene;
        float start, end;

        public override Texture mainTexture => scene != null ? scene.texture : base.mainTexture;

        public static void Build(Transform host, bool wide, ShipArtStyle style, float offset)
        {
            bool bridge = style == ShipArtStyle.Realistic;
            var art = bridge ? MenuSprite.Bridge : style == ShipArtStyle.Cartoon ? MenuSprite.Spaceport : MenuSprite.Horizon;
            float w = wide ? 944 : 1080;
            float h = wide ? 810 : 1250;
            var bg = UiFactory.Graphic<HangarBackdrop>(art.ToString(), host, 0, offset, w, h);
            bg.scene = UiFactory.SpriteFor(art);
            // The horizon and the floor sit just below the fleet in either layout.
            bg.start = wide ? (bridge ? 0.02f : 0.14f) : 0;
            bg.end = bg.start + h / w * bg.scene.rect.width / bg.scene.rect.height;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            float fade = 32 / rect.width;
            for (int row = 0; row < 4; row++)
            for (int col = 0; col < 4; col++)
            {
                float u = col == 0 ? 0 : col == 1 ? fade : col == 2 ? 1 - fade : 1;
                float v = row == 0 ? 0 : row == 1 ? 0.09f : row == 2 ? 0.76f : 1;
                Color tint = Color.white;
                tint.a = row == 0 || row == 3 || col == 0 || col == 3 ? 0 : 1;
                mesh.AddVert(new Vector3(rect.xMin + rect.width * u, rect.yMax - rect.height * v), tint,
                    new Vector2(u, 1 - Mathf.Lerp(start, end, v)));
                if (row == 0 || col == 0) continue;
                int i = row * 4 + col;
                mesh.AddTriangle(i - 5, i - 4, i);
                mesh.AddTriangle(i, i - 1, i - 5);
            }
        }
    }
}
