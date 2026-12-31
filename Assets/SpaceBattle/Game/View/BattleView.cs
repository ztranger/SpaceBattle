using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using SpaceBattle.Core.Combat;
using SpaceBattle.Core.Numerics;
using SpaceBattle.Data;
using SpaceBattle.Game.UI;
using static SpaceBattle.Game.View.BattleEffects;

namespace SpaceBattle.Game.View
{
    /// <summary>
    /// Draws a battle: ships moving smoothly between ticks, health bars, tracers,
    /// muzzle and hit flashes, and explosions. Purely visual: it reads the simulation
    /// and its events, and keeps everything needed only for drawing to itself.
    /// Layers from the bottom: shots, exhaust, smoke, ships, lights, shields, bursts and health bars.
    /// </summary>
    public sealed class BattleView : MaskableGraphic
    {
        const int FlashTicks = 3;
        const float FlashStrength = 0.55f;
        const float FullBankTurn = 480f; // degrees per second; slower turns bank less
        const float FullLength = 1480f, FullBreadth = 1008f; // the field on the portrait battle screen
        const float MinShipScale = 0.7f; // ships shrink less than the field in a smaller view

        struct Track
        {
            public Vector2 From, To;
            public float Heading, Bank, NextLeak, UpgradeGlow;
            public int Flash;
            public bool ShieldUp;
            public ShieldEffects Shield;
        }
        static Material smokeMaterial, shieldMaterial;

        BattleSimulator battle;
        IReadOnlyList<ShipLook> looks;
        IReadOnlyList<ShipSkin> skins;
        Track[] tracks;
        Image[] sprites;
        EngineTrail[] engines;
        MeshLayer exhaust, smoke, lights, shields, bursts, bars;
        readonly Queue<HullEffects.Leak> leaks = new Queue<HullEffects.Leak>();
        float clock;
        readonly List<Shot> shots = new List<Shot>();
        readonly List<Blast> blasts = new List<Blast>();
        float alpha = 1f;
        bool sideways;
        FleetArrival arrival;

        public BattleSimulator Battle => battle;

        /// <summary>
        /// Shows a battle in its current state. Call once per view. The player's fleet is at
        /// the bottom, or on the left if <paramref name="drawSideways"/>; the battle itself is the same.
        /// </summary>
        /// <param name="playerSkins">The player's looks by ship id; stock ones if omitted.</param>
        /// <param name="fleetArrival">The way of these fleets to the field; without it they are in place.</param>
        public void Show(BattleSimulator shownBattle, IReadOnlyList<ShipLook> looksById, bool drawSideways, IReadOnlyList<ShipSkin> playerSkins = null, FleetArrival fleetArrival = null)
        {
            arrival = fleetArrival;
            sideways = drawSideways;
            battle = shownBattle;
            looks = looksById;
            skins = playerSkins;
            tracks = new Track[battle.Ships.Count];
            sprites = new Image[tracks.Length];
            engines = new EngineTrail[tracks.Length];
            var glowMaterial = ShipMaterials.Glow;
            material = glowMaterial;
            exhaust = Overlay("Exhaust");
            exhaust.material = glowMaterial;
            exhaust.Paint = PaintExhaust;
            smoke = Overlay("Smoke");
            if (smokeMaterial == null)
            {
                smokeMaterial = new Material(glowMaterial);
                smokeMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            }
            smoke.material = smokeMaterial;
            smoke.Paint = PaintSmoke;
            for (int i = 0; i < tracks.Length; i++)
            {
                var ship = battle.Ships[i];
                tracks[i].ShieldUp = ShieldEffects.Intact(ship);
                tracks[i].From = tracks[i].To = FieldPosition(ship);
                tracks[i].Heading = (ship.Ally ? 0f : 180f) - (sideways ? 90f : 0f);
                sprites[i] = CreateSprite(ship);
                engines[i] = new EngineTrail(ship.ArchetypeId, ship.Ally, ShipSize(ship), i, Skin(ship).Trail?.color);
            }
            lights = Overlay("HullLights");
            lights.material = glowMaterial;
            lights.Paint = PaintLights;
            shields = Overlay("Shields");
            if (shieldMaterial == null) shieldMaterial = new Material(Resources.Load<Shader>("ShieldField"));
            shields.material = shieldMaterial;
            shields.Paint = PaintShields;
            bursts = Overlay("Bursts");
            bursts.material = glowMaterial;
            bursts.Paint = PaintBursts;
            bars = Overlay("Health");
            bars.Paint = PaintHealth;
            Refresh(0f, true); // Reopening a battle or showing results: face the current target immediately.
        }

        MeshLayer Overlay(string layerName)
        {
            var overlay = Layer<MeshLayer>(layerName);
            overlay.rectTransform.anchorMin = Vector2.zero;
            overlay.rectTransform.anchorMax = Vector2.one;
            overlay.rectTransform.sizeDelta = Vector2.zero;
            overlay.rectTransform.pivot = rectTransform.pivot; // same local coordinates as this view
            overlay.rectTransform.anchoredPosition = Vector2.zero;
            return overlay;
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

            foreach (var e in battle.Events)
            {
                var ship = battle.Ships[e.Ship];
                float size = ShipSize(ship);
                if (e.Kind == BattleEventKind.Shot)
                {
                    // Freeze each shot where it was fired, even if its owner dies
                    // or changes target before the next rendered frame.
                    Vector2 forward = sprites[e.Ship].rectTransform.localRotation * Vector3.up;
                    Vector2 nose = OnScreen(tracks[e.Ship].To) + forward * (size * 0.42f);
                    Vector2 target = OnScreen(tracks[e.Target].To);
                    var victim = battle.Ships[e.Target];
                    ref var struck = ref tracks[e.Target];
                    var shot = new Shot
                    {
                        Nose = nose,
                        Target = e.Target, Shielded = struck.ShieldUp,
                        Hit = Vector2.MoveTowards(target, nose, ShipSize(victim) * .30f),
                        Color = ship.Ally ? Color.Lerp(Tint(ship), Color.cyan, 0.32f) : new Color32(255, 53, 32, 255),
                        Armor = Tint(victim),
                        Phase = battle.Ticks * .78f + e.Ship * 2.4f,
                        Power = Mathf.Clamp(size / 66f, 0.75f, 1.65f),
                        Role = ship.Role,
                        Age = -1f
                    };
                    if (shot.Shielded)
                    {
                        Vector2 normal = (nose - target).normalized;
                        if (normal == Vector2.zero) normal = -forward;
                        shot.ContactOffset = normal * (ShipSize(victim) * ShieldEffects.Radius);
                        shot.Hit = target + shot.ContactOffset;
                        struck.Shield.Strike(normal, victim.Alive ? shot.Flight : 0f, !ShieldEffects.Intact(victim));
                    }
                    else struck.Flash = FlashTicks;
                    shots.Add(shot);
                }
                else
                {
                    blasts.Add(new Blast
                    {
                        Center = OnScreen(tracks[e.Ship].To), Size = size, Hull = Tint(ship),
                        Phase = e.Ship * 2.4f, Age = -1f
                    });
                }
            }
            // Damage is simultaneous. Every shot in this tick sees the same field.
            for (int i = 0; i < tracks.Length; i++)
                tracks[i].ShieldUp = ShieldEffects.Intact(battle.Ships[i]);
        }

        /// <summary>Advances the visuals by one frame; <paramref name="tickAlpha"/> is the position between two ticks, 0..1.</summary>
        public void Advance(float dt, float tickAlpha)
        {
            alpha = tickAlpha;
            clock += dt;
            while (leaks.Count > 0 && clock - leaks.Peek().Born >= HullEffects.LeakLife)
                leaks.Dequeue();
            // A new event always gets its first frame, even when several ticks
            // were processed together. Age continues through the post-battle pause.
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var shot = shots[i];
                if (shot.Shielded)
                    shot.Hit = ShipAt(shot.Target) + shot.ContactOffset;
                shot.Age = shot.Age < 0f ? 0f : shot.Age + dt;
                if (shot.Age >= ShotLife) shots.RemoveAt(i);
                else shots[i] = shot;
            }
            for (int i = blasts.Count - 1; i >= 0; i--)
            {
                var blast = blasts[i];
                blast.Age = blast.Age < 0f ? 0f : blast.Age + dt;
                if (blast.Age >= BlastLife) blasts.RemoveAt(i);
                else blasts[i] = blast;
            }
            Refresh(dt);
        }

        void Refresh(float dt, bool faceAtOnce = false)
        {
            for (int i = 0; i < sprites.Length; i++)
            {
                var ship = battle.Ships[i];
                tracks[i].Shield.Advance(dt);
                sprites[i].enabled = ship.Alive;
                if (!ship.Alive)
                {
                    engines[i].Coast(dt);
                    continue;
                }
                var position = ShipAt(i);
                var sprite = sprites[i].rectTransform;
                sprite.localPosition = position;
                ref var track = ref tracks[i];
                float previous = track.Heading;
                // Project first: the two axes have different scales, and landscape swaps them.
                Vector2 direction = OnScreen(track.To) - OnScreen(track.From);
                // In firing range, strafe to make room without turning the guns away.
                if (ship.TargetIndex >= 0 && (ship.InRange || direction.sqrMagnitude < 0.0001f))
                    direction = ShipAt(ship.TargetIndex) - position;
                if (direction.sqrMagnitude >= 0.0001f)
                {
                    // The artwork points along local +Y.
                    float desired = Mathf.Atan2(-direction.x, direction.y) * Mathf.Rad2Deg;
                    float left = Mathf.Abs(Mathf.DeltaAngle(track.Heading, desired));
                    float turn = faceAtOnce ? left : Mathf.Max(looks[ship.ArchetypeId].turnSpeed * dt, left * TurnShare(ship, dt));
                    track.Heading = Mathf.MoveTowardsAngle(track.Heading, desired, turn);
                }
                // Roll about the ship's own longitudinal axis. Its aim stays fixed.
                if (dt > 0f)
                {
                    float rate = Mathf.DeltaAngle(previous, track.Heading) / dt;
                    float bank = Mathf.Clamp(rate / FullBankTurn, -1f, 1f);
                    track.Bank = Mathf.Lerp(track.Bank, bank, 1f - Mathf.Exp(-12f * dt));
                }
                float roll = track.Bank * 33f;
                sprite.localRotation = Quaternion.AngleAxis(track.Heading, Vector3.forward)
                                     * Quaternion.AngleAxis(roll, Vector3.up);
                engines[i].Advance(dt, position, sprite.localRotation * Vector3.down, Mathf.Cos(roll * Mathf.Deg2Rad));
                if (dt > 0f && clock >= track.NextLeak && HullEffects.Critical(ship))
                {
                    leaks.Enqueue(HullEffects.Emit(ship, sprite, i, clock));
                    track.NextLeak = clock + .065f + .06f * ship.Health / ship.MaxHealth;
                }
                // Effect channels, not a tint: see ShipSprite.shader.
                track.UpgradeGlow = arrival?.Glow(i) ?? 0f;
                float flash = Mathf.Max((float)track.Flash / FlashTicks, track.UpgradeGlow * track.UpgradeGlow);
                sprites[i].color = new Color(ship.Ally ? 0f : 1f, flash * FlashStrength, 0f, 1f);
            }
            SetVerticesDirty();
            exhaust.SetVerticesDirty();
            smoke.SetVerticesDirty();
            lights.SetVerticesDirty();
            shields.SetVerticesDirty();
            bursts.SetVerticesDirty();
            bars.SetVerticesDirty();
        }

        // The simulation does not wait for the nose to come round. A slow ship hurries just
        // enough to face its target by the next shot: this is the share of the turn left
        // that it has to make in this frame.
        float TurnShare(ShipInstance ship, float dt)
        {
            if (dt <= 0f || ship.TargetIndex < 0) return 0f;
            var target = battle.Ships[ship.TargetIndex];
            if (!target.Alive) return 0f;
            float gap = Vector2.Distance(FieldPosition(ship), FieldPosition(target)) - Fixed.ToFloat(ship.Range);
            float approach = Mathf.Max(0f, gap) / Fixed.ToFloat(ship.Speed + target.Speed) * battle.TicksPerSecond;
            float ticks = Mathf.Max(ship.Cooldown, 1f + approach) - alpha;
            return dt / Mathf.Max(dt, ticks / battle.TicksPerSecond);
        }

        Image CreateSprite(ShipInstance ship)
        {
            var image = Layer<Image>("Ship");
            image.sprite = looks[ship.ArchetypeId].sprite;
            image.preserveAspect = true;
            image.material = ShipMaterials.Battle(Skin(ship).Paint);
            image.rectTransform.sizeDelta = Vector2.one * ShipSize(ship);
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

        internal static Vector2 FieldPosition(ShipInstance s) => new Vector2(Fixed.ToFloat(s.X), Fixed.ToFloat(s.Y));

        // The 100x100 battlefield with a small margin on every side.
        Vector2 OnScreen(Vector2 field)
        {
            var area = rectTransform.rect;
            if (arrival != null) area.yMin += arrival.HandRoom * Battlefield.HandRoom(sideways);
            float across = 0.05f + field.x * 0.009f, along = 0.06f + field.y * 0.0088f;
            return sideways // the same field turned clockwise by 90 degrees
                ? new Vector2(area.xMin + along * area.width, area.yMax - across * area.height)
                : new Vector2(area.xMin + across * area.width, area.yMin + along * area.height);
        }

        Vector2 ShipAt(int i)
        {
            var place = Vector2.Lerp(tracks[i].From, tracks[i].To, alpha);
            if (arrival == null || arrival.Done) return OnScreen(place);
            var spot = OnScreen(place + arrival.Shift(i));
            return Vector2.Lerp(spot, BeyondTheEdge(spot, battle.Ships[i]), arrival.Distance(i));
        }

        // Straight behind the ship's place, out of the whole screen and not just of the field.
        Vector2 BeyondTheEdge(Vector2 spot, ShipInstance ship)
        {
            var screen = (RectTransform)canvas.rootCanvas.transform;
            var corner = ship.Ally ? screen.rect.min : screen.rect.max;
            Vector2 edge = rectTransform.InverseTransformPoint(screen.TransformPoint(corner));
            float margin = ShipSize(ship) * (ship.Ally ? -1f : 1f);
            return sideways ? new Vector2(edge.x + margin, spot.y) : new Vector2(spot.x, edge.y + margin);
        }

        float ShipSize(ShipInstance s)
        {
            var area = rectTransform.rect;
            float length = sideways ? area.width : area.height, breadth = sideways ? area.height : area.width;
            return looks[s.ArchetypeId].battleSize * Mathf.Clamp(Mathf.Min(length / FullLength, breadth / FullBreadth), MinShipScale, 1f);
        }

        ShipSkin Skin(ShipInstance s) => s.Ally && skins != null && s.ArchetypeId < skins.Count ? skins[s.ArchetypeId] : default;

        Color32 Tint(ShipInstance s) => s.Ally ? Skin(s).Paint?.color ?? looks[s.ArchetypeId].color : (Color32)Theme.Enemy;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (battle == null) return;

            var paint = new MeshPainter(vh);
            foreach (var shot in shots) Tracer(paint, shot);
        }

        void PaintExhaust(MeshPainter paint)
        {
            foreach (var engine in engines) engine.Paint(paint);
        }

        void PaintSmoke(MeshPainter paint)
        {
            foreach (var leak in leaks) HullEffects.Smoke(paint, leak, clock);
        }

        void PaintLights(MeshPainter paint)
        {
            for (int i = 0; i < sprites.Length; i++)
            {
                var ship = battle.Ships[i];
                if (ship.Alive)
                    HullEffects.Lights(paint, ship, sprites[i].rectTransform, Tint(ship), i, tracks[i].Bank, clock);
            }
            foreach (var leak in leaks) HullEffects.Sparks(paint, leak, clock);
        }

        void PaintShields(MeshPainter paint)
        {
            for (int i = 0; i < tracks.Length; i++)
            {
                var ship = battle.Ships[i];
                tracks[i].Shield.Field(paint, ShipAt(i), ShipSize(ship) * ShieldEffects.Radius, ship.Ally);
            }
        }

        void PaintBursts(MeshPainter paint)
        {
            for (int i = 0; i < tracks.Length; i++)
            {
                var ship = battle.Ships[i];
                var center = ShipAt(i);
                float size = ShipSize(ship);
                tracks[i].Shield.Shatter(paint, center, size * ShieldEffects.Radius, ship.Ally, i);
                float glow = tracks[i].UpgradeGlow;
                if (glow > 0f) UpgradePulse(paint, center, size, ship.Ally ? Theme.Mint : Theme.Enemy, glow);
            }
            foreach (var shot in shots) Flashes(paint, shot);
            foreach (var blast in blasts) Explosion(paint, blast);
        }

        void PaintHealth(MeshPainter paint)
        {
            foreach (var shot in shots)
                if (!shot.Shielded) ArmorChips(paint, shot);
            foreach (var blast in blasts) Fragments(paint, blast);
            for (int i = 0; i < tracks.Length; i++)
            {
                var s = battle.Ships[i];
                if (!s.Alive) continue;
                float size = ShipSize(s), half = size * 0.3f;
                var center = ShipAt(i);
                var tint = s.Ally ? Theme.Mint : Theme.Enemy;
                if (s.Health < s.MaxHealth) // untouched ships need no bar
                {
                    var left = center + new Vector2(-half, size * ShieldEffects.Radius + 6f);
                    paint.Line(left, left + new Vector2(2f * half, 0f), 5f, new Color32(8, 14, 26, 200));
                    paint.Line(left, left + new Vector2(2f * half * s.Health / s.MaxHealth, 0f), 5f, tint);
                }
                float glow = tracks[i].UpgradeGlow;
                if (glow > 0f) UpgradeArrows(paint, center, size, tint, glow);
            }
        }
    }
}
