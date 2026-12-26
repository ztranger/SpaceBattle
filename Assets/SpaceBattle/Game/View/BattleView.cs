using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using SpaceBattle.Core.Combat;
using SpaceBattle.Core.Numerics;
using SpaceBattle.Data;

namespace SpaceBattle.Game.View
{
    /// <summary>
    /// Draws a battle: ships moving smoothly between ticks, health bars, tracers,
    /// muzzle and hit flashes, and explosions. Purely visual: it reads the simulation
    /// and its events, and keeps everything needed only for drawing to itself.
    /// </summary>
    public sealed class BattleView : MaskableGraphic
    {
        const float BoomLife = 0.45f;
        const int FlashTicks = 3;

        static readonly Color32 EnemyTint = new Color32(255, 110, 110, 255);

        struct Track { public Vector2 From, To; public int Flash; } // positions at the last two ticks
        struct Boom { public Vector2 Pos; public float Age; public Color32 Color; }

        BattleSimulator battle;
        IReadOnlyList<ShipLook> looks;
        Track[] tracks;
        readonly List<BattleEvent> shots = new List<BattleEvent>();
        readonly List<Boom> booms = new List<Boom>();
        float alpha = 1f;

        public BattleSimulator Battle => battle;

        public void Show(BattleSimulator shownBattle, IReadOnlyList<ShipLook> looksById)
        {
            battle = shownBattle;
            looks = looksById;
            tracks = new Track[battle.Ships.Count];
            for (int i = 0; i < tracks.Length; i++) tracks[i].From = tracks[i].To = FieldPosition(battle.Ships[i]);
            shots.Clear();
            booms.Clear();
            SetVerticesDirty();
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
                    booms.Add(new Boom { Pos = tracks[e.Ship].To, Color = Tint(battle.Ships[e.Ship]) });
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
            SetVerticesDirty();
        }

        static Vector2 FieldPosition(ShipInstance s) => new Vector2(Fixed.ToFloat(s.X), Fixed.ToFloat(s.Y));

        Color32 Tint(ShipInstance s) => s.Ally ? looks[s.ArchetypeId].color : EnemyTint;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (battle == null) return;

            var paint = new MeshPainter(vh);
            var area = rectTransform.rect;
            // The 100x100 battlefield with a small margin on every side.
            Vector2 OnScreen(Vector2 field) => new Vector2(
                area.xMin + (0.05f + field.x * 0.009f) * area.width,
                area.yMin + (0.06f + field.y * 0.0088f) * area.height);
            Vector2 ShipAt(int i) => OnScreen(Vector2.Lerp(tracks[i].From, tracks[i].To, alpha));

            foreach (var shot in shots)
            {
                var shooter = battle.Ships[shot.Ship];
                if (!shooter.Alive) continue;
                var from = ShipAt(shot.Ship);
                var c = Tint(shooter);
                paint.Line(from, ShipAt(shot.Target), 3.4f, new Color32(c.r, c.g, c.b, 235));
                paint.Disc(from, 4.4f, new Color32(255, 245, 220, 230)); // muzzle flash
            }

            for (int i = 0; i < tracks.Length; i++)
            {
                var s = battle.Ships[i];
                if (!s.Alive) continue;
                var p = ShipAt(i);
                var tint = Tint(s);
                float flash = (float)tracks[i].Flash / FlashTicks * 0.85f;
                ShipPainter.Draw(paint, p, 15f, looks[s.ArchetypeId], tint, s.Ally ? 0f : Mathf.PI, flash);
                float hp = (float)s.Health / s.MaxHealth;
                paint.Line(p + new Vector2(-14f, 22f), p + new Vector2(-14f + 28f * hp, 22f), 3.5f, tint);
            }

            foreach (var b in booms)
            {
                var pos = OnScreen(b.Pos);
                float k = b.Age / BoomLife;
                paint.Ring(pos, Mathf.Lerp(3f, 30f, k), 2.6f, new Color32(b.Color.r, b.Color.g, b.Color.b, (byte)(255 * (1f - k))));
                if (k < 0.45f)
                    paint.Disc(pos, Mathf.Lerp(2f, 11f, k / 0.45f), new Color32(255, 240, 210, (byte)(230 * (1f - k / 0.45f))));
            }
        }
    }
}
