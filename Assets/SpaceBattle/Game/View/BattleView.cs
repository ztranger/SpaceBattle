using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using SpaceBattle.Core.Combat;
using SpaceBattle.Core.Numerics;
using SpaceBattle.Data;
using SpaceBattle.Game.UI;

namespace SpaceBattle.Game.View
{
    /// <summary>
    /// Draws a battle: ships moving smoothly between ticks, health bars, tracers,
    /// muzzle and hit flashes, and explosions. Purely visual: it reads the simulation
    /// and its events, and keeps everything needed only for drawing to itself.
    /// Layers from the bottom: shots (this graphic), ship sprites, bars and explosions.
    /// </summary>
    public sealed class BattleView : MaskableGraphic
    {
        const float BoomLife = 0.45f;
        const int FlashTicks = 3;
        const float FlashStrength = 0.55f;
        const float FullLength = 1480f, FullBreadth = 1008f; // the field on the portrait battle screen
        const float MinShipScale = 0.7f; // ships shrink less than the field in a smaller view

        struct Track { public Vector2 From, To; public int Flash; } // positions at the last two ticks
        struct Boom { public Vector2 Pos; public float Age, Size; public Color32 Color; }

        static Material shipMaterial;

        BattleSimulator battle;
        IReadOnlyList<ShipLook> looks;
        Track[] tracks;
        Image[] sprites;
        MeshLayer overlay;
        readonly List<BattleEvent> shots = new List<BattleEvent>();
        readonly List<Boom> booms = new List<Boom>();
        float alpha = 1f;
        bool sideways;

        public BattleSimulator Battle => battle;

        /// <summary>
        /// Shows a battle in its current state. Call once per view. The player's fleet is at
        /// the bottom, or on the left if <paramref name="drawSideways"/>; the battle itself is the same.
        /// </summary>
        public void Show(BattleSimulator shownBattle, IReadOnlyList<ShipLook> looksById, bool drawSideways)
        {
            sideways = drawSideways;
            battle = shownBattle;
            looks = looksById;
            tracks = new Track[battle.Ships.Count];
            sprites = new Image[tracks.Length];
            for (int i = 0; i < tracks.Length; i++)
            {
                var ship = battle.Ships[i];
                tracks[i].From = tracks[i].To = FieldPosition(ship);
                sprites[i] = CreateSprite(ship);
            }
            overlay = Layer<MeshLayer>("Overlay");
            overlay.rectTransform.anchorMin = Vector2.zero;
            overlay.rectTransform.anchorMax = Vector2.one;
            overlay.rectTransform.sizeDelta = Vector2.zero;
            overlay.rectTransform.pivot = rectTransform.pivot; // same local coordinates as this view
            overlay.rectTransform.anchoredPosition = Vector2.zero;
            overlay.Paint = PaintOverlay;
            Refresh();
        }

        /// <summary>Takes in one simulation tick. Call after every tick.</summary>
        public void OnTick()
        {
            for (int i = 0; i < tracks.Length; i++)
            {
                tracks[i].From = tracks[i].To;
                tracks[i].To = FieldPosition(battle.Ships[i]);
                if (tracks[i].Flash > 0) tracks[i].Flash--;
            }

            shots.Clear();
            foreach (var e in battle.Events)
            {
                if (e.Kind == BattleEventKind.Shot)
                {
                    shots.Add(e);
                    tracks[e.Target].Flash = FlashTicks;
                }
                else
                {
                    var ship = battle.Ships[e.Ship];
                    booms.Add(new Boom { Pos = tracks[e.Ship].To, Size = ShipSize(ship), Color = Tint(ship) });
                }
            }
        }

        /// <summary>Advances the visuals by one frame; <paramref name="tickAlpha"/> is the position between two ticks, 0..1.</summary>
        public void Advance(float dt, float tickAlpha)
        {
            alpha = tickAlpha;
            for (int i = booms.Count - 1; i >= 0; i--)
            {
                var b = booms[i];
                b.Age += dt;
                if (b.Age >= BoomLife) booms.RemoveAt(i);
                else booms[i] = b;
            }
            Refresh();
        }

        void Refresh()
        {
            for (int i = 0; i < sprites.Length; i++)
            {
                var ship = battle.Ships[i];
                sprites[i].enabled = ship.Alive;
                if (!ship.Alive) continue;
                sprites[i].rectTransform.localPosition = ShipAt(i);
                // Effect channels, not a tint: see ShipSprite.shader.
                sprites[i].color = new Color(ship.Ally ? 0f : 1f, (float)tracks[i].Flash / FlashTicks * FlashStrength, 0f, 1f);
            }
            SetVerticesDirty();
            overlay.SetVerticesDirty();
        }

        Image CreateSprite(ShipInstance ship)
        {
            if (shipMaterial == null) shipMaterial = new Material(Resources.Load<Shader>("ShipSprite"));
            var image = Layer<Image>("Ship");
            image.sprite = looks[ship.ArchetypeId].sprite;
            image.preserveAspect = true;
            image.material = shipMaterial;
            image.rectTransform.sizeDelta = Vector2.one * ShipSize(ship);
            image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (ship.Ally ? 0f : 180f) - (sideways ? 90f : 0f));
            return image;
        }

        T Layer<T>(string layerName) where T : MaskableGraphic
        {
            var go = new GameObject(layerName, typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(transform, false);
            var graphic = go.AddComponent<T>();
            graphic.raycastTarget = false;
            return graphic;
        }

        static Vector2 FieldPosition(ShipInstance s) => new Vector2(Fixed.ToFloat(s.X), Fixed.ToFloat(s.Y));

        // The 100x100 battlefield with a small margin on every side.
        Vector2 OnScreen(Vector2 field)
        {
            var area = rectTransform.rect;
            float across = 0.05f + field.x * 0.009f, along = 0.06f + field.y * 0.0088f;
            return sideways // the same field turned clockwise by 90 degrees
                ? new Vector2(area.xMin + along * area.width, area.yMax - across * area.height)
                : new Vector2(area.xMin + across * area.width, area.yMin + along * area.height);
        }

        Vector2 ShipAt(int i) => OnScreen(Vector2.Lerp(tracks[i].From, tracks[i].To, alpha));

        float ShipSize(ShipInstance s)
        {
            var area = rectTransform.rect;
            float length = sideways ? area.width : area.height, breadth = sideways ? area.height : area.width;
            return looks[s.ArchetypeId].battleSize * Mathf.Clamp(Mathf.Min(length / FullLength, breadth / FullBreadth), MinShipScale, 1f);
        }

        Color32 Tint(ShipInstance s) => s.Ally ? looks[s.ArchetypeId].color : (Color32)Theme.Enemy;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (battle == null) return;

            var paint = new MeshPainter(vh);
            var forward = sideways ? Vector2.right : Vector2.up; // where the player's fleet points
            foreach (var shot in shots)
            {
                var shooter = battle.Ships[shot.Ship];
                if (!shooter.Alive) continue;
                var nose = ShipAt(shot.Ship) + forward * (ShipSize(shooter) * (shooter.Ally ? 0.42f : -0.42f));
                var c = Tint(shooter);
                paint.Line(nose, ShipAt(shot.Target), 3.4f, new Color32(c.r, c.g, c.b, 235));
                paint.Disc(nose, 6f, new Color32(255, 245, 220, 230)); // muzzle flash
            }
        }

        void PaintOverlay(MeshPainter paint)
        {
            for (int i = 0; i < tracks.Length; i++)
            {
                var s = battle.Ships[i];
                if (!s.Alive) continue;
                float size = ShipSize(s), half = size * 0.3f;
                var left = ShipAt(i) + new Vector2(-half, size * 0.5f + 5f);
                paint.Line(left, left + new Vector2(2f * half, 0f), 5f, new Color32(8, 14, 26, 200));
                paint.Line(left, left + new Vector2(2f * half * s.Health / s.MaxHealth, 0f), 5f, s.Ally ? Theme.Mint : Theme.Enemy);
            }

            foreach (var b in booms)
            {
                var pos = OnScreen(b.Pos);
                float k = b.Age / BoomLife;
                paint.Ring(pos, Mathf.Lerp(0.1f, 0.7f, k) * b.Size, 3.5f, new Color32(b.Color.r, b.Color.g, b.Color.b, (byte)(255 * (1f - k))));
                if (k < 0.45f)
                    paint.Disc(pos, Mathf.Lerp(0.08f, 0.32f, k / 0.45f) * b.Size, new Color32(255, 240, 210, (byte)(230 * (1f - k / 0.45f))));
            }
        }
    }
}
