using UnityEngine;
using UnityEngine.UI;
using SpaceBattle.Data;

namespace SpaceBattle.Game.View
{
    /// <summary>A ship flying in place, drawn as in battle but at any size: shows its paint and engine trail.</summary>
    internal sealed class ShipPreview : MonoBehaviour
    {
        const float Speed = 1.1f; // in ship sizes per second
        const float WarmUp = 0.8f, Step = 0.033f; // the trail is already there on the first frame

        EngineTrail engine;
        MeshLayer exhaust;
        float battleSize;

        /// <param name="size">Side of the ship's square, in the units of the parent.</param>
        public static ShipPreview Create(RectTransform parent, Vector2 center, float size, int shipId, in ShipLook look, ShipSkin skin)
        {
            var node = Child("Preview", parent, Vector2.zero);
            node.anchorMin = node.anchorMax = new Vector2(0f, 1f);
            node.anchoredPosition = new Vector2(center.x, -center.y);
            node.localScale = Vector3.one * (size / look.battleSize);

            var preview = node.gameObject.AddComponent<ShipPreview>();
            preview.battleSize = look.battleSize;
            preview.engine = new EngineTrail(shipId, true, look.battleSize, 0, skin.Trail?.color);
            preview.exhaust = Child("Exhaust", node, Vector2.zero).gameObject.AddComponent<MeshLayer>();
            preview.exhaust.raycastTarget = false;
            preview.exhaust.material = ShipMaterials.Glow;
            preview.exhaust.Paint = preview.engine.Paint;

            var ship = Child("Ship", node, Vector2.one * look.battleSize).gameObject.AddComponent<Image>();
            ship.raycastTarget = false;
            ship.sprite = look.sprite;
            ship.preserveAspect = true;
            ship.material = ShipMaterials.Icon(skin.Paint);

            for (float t = 0f; t < WarmUp; t += Step) preview.Fly(Step);
            return preview;
        }

        static RectTransform Child(string name, Transform parent, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            return rect;
        }

        void Update() => Fly(Time.deltaTime);

        void Fly(float dt)
        {
            if (dt <= 0f) return;
            engine.Drift(Vector2.down * (battleSize * Speed * dt));
            engine.Advance(dt, Vector2.zero, Vector2.down, 1f);
            exhaust.SetVerticesDirty();
        }
    }
}
