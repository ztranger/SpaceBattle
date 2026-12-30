using UnityEngine;
using UnityEngine.UI;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>One heart per starting life. Losses leave hollow slots towards the centre.</summary>
    internal sealed class FleetLives : MaskableGraphic
    {
        const float Gap = 40f;
        const float Height = 48f;
        static readonly Color Red = new Color32(255, 43, 69, 255);
        static readonly Color Highlight = new Color32(255, 160, 164, 255);
        static readonly Color Shadow = new Color32(156, 12, 49, 255);
        static readonly Color Empty = new Color32(96, 114, 139, 255);
        MatchSession session;
        float loss = 1f;
        float pulse;

        public static FleetLives Build(RectTransform host, bool wide, MatchSession session)
        {
            float row = Mathf.Min(244f, session.Config.StartingLives * Height);
            float width = row * 2 + Gap;
            float x = (host.rect.width - width) / 2;
            float y = wide ? 14 : 78;
            UiFactory.Panel(host, host.rect.width / 2 - 1, y + 9, 2, Height - 18, Empty);
            var hearts = UiFactory.Graphic<FleetLives>("Lives", host, x, y, width, Height);
            hearts.session = session;
            float ownW = Mathf.Min(240, x - 56);
            UiFactory.FitText(UiFactory.Label(host, x - 12 - ownW, y, ownW, Height, session.PlayerName, 28, Theme.Mint, true, TextAnchor.MiddleRight), 16);
            // In portrait the rival's name ends before the gear, in landscape before the arena's name.
            float nameX = x + width + 12, nameW = Mathf.Min(240, host.rect.width - 164 - nameX);
            UiFactory.FitText(UiFactory.Label(host, nameX, y, nameW, Height, session.RivalName, 28, Theme.Sand, true), 16);
            return hearts;
        }

        void Update()
        {
            if (session == null) return;
            var match = session.Match;
            if (match.PlayerLives != 1 && match.RivalLives != 1) return;

            // A shared clock keeps the beat steady through picks, rotation and the start of battle.
            float next = Heartbeat(Time.time);
            if (next == pulse) return;
            pulse = next;
            SetVerticesDirty();
        }

        static float Heartbeat(float time)
        {
            // Two beats, the second softer, followed by a short rest.
            float phase = time % 0.96f;
            if (phase >= 0.48f) return 0f;
            float wave = Mathf.Sin(phase * Mathf.PI / 0.24f);
            return wave * wave * (phase < 0.24f ? 1f : 0.55f);
        }

        public void ShowLoss(float settleProgress)
        {
            // Leave a beat with the empty slot visible before switching screens.
            loss = Mathf.Clamp01(settleProgress / 0.92f);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (session == null) return;
            int total = session.Config.StartingLives;
            if (total <= 0) return;
            var rect = rectTransform.rect;
            float step = (rect.width - Gap) / (2 * total);
            var painter = new MeshPainter(mesh);
            var match = session.Match;
            for (int i = 0; i < total; i++)
            {
                float offset = (i + 0.5f) * step;
                Heart(painter, new Vector2(rect.xMin + offset, rect.center.y), step / Height, i < match.PlayerLives,
                    pulse: i == 0 && match.PlayerLives == 1 ? pulse : 0f);
                Heart(painter, new Vector2(rect.xMax - offset, rect.center.y), step / Height, i < match.RivalLives,
                    pulse: i == 0 && match.RivalLives == 1 ? pulse : 0f);
            }
            if (loss >= 1f) return;
            // Separate focal points keep both losses readable on a draw.
            if (match.LastRoundWinner <= 0)
                DrawLoss(painter, new Vector2(rect.xMin + (match.PlayerLives + 0.5f) * step, rect.center.y),
                    rect.center + new Vector2(-160, -240), step / Height, loss);
            if (match.LastRoundWinner >= 0)
                DrawLoss(painter, new Vector2(rect.xMax - (match.RivalLives + 0.5f) * step, rect.center.y),
                    rect.center + new Vector2(160, -240), step / Height, loss);
        }

        // Clockwise from the notch. The cut corners match the bevels on the fleet panels.
        static readonly Vector2[] Outline =
        {
            new Vector2(0, 10), new Vector2(7, 17), new Vector2(13, 17), new Vector2(20, 10),
            new Vector2(20, 2), new Vector2(0, -18), new Vector2(-20, 2), new Vector2(-20, 10),
            new Vector2(-13, 17), new Vector2(-7, 17)
        };

        internal static void Heart(MeshPainter painter, Vector2 centre, float scale, bool full, float flash = 0f, float pulse = 0f)
        {
            scale *= 1f + 0.21f * pulse;
            Color fill = Color.Lerp(Red, Color.white, flash + 0.16f * pulse);
            Color glow = new Color(1f, 0.08f, 0.18f, 0.32f + flash * 0.5f + pulse * 0.4f);
            float inset = full ? 0.85f : 0.76f;
            for (int i = 0; i < Outline.Length; i++)
            {
                Vector2 a = Outline[i] * scale, b = Outline[(i + 1) % Outline.Length] * scale;
                Vector2 innerA = centre + a * inset, innerB = centre + b * inset;
                Color rim = full ? Color.Lerp(b.x > a.x ? Highlight : Shadow, Color.white, flash) : Color.Lerp(Empty, Red, flash);
                painter.Quad(centre + a, centre + b, innerB, innerA, rim, rim, rim, rim);
                if (!full) continue;
                painter.Tri(centre, innerA, innerB, fill);
                painter.Quad(centre + a, centre + b, centre + b * 1.42f, centre + a * 1.42f,
                    glow, glow, Color.clear, Color.clear);
            }
            if (full) painter.Line(centre + new Vector2(-14, 6) * scale, centre + new Vector2(-9, 11) * scale, 3 * scale, Color.white);
        }

        static void DrawLoss(MeshPainter painter, Vector2 slot, Vector2 focus, float slotScale, float progress)
        {
            const float Peak = 4.2f, Break = 0.46f;
            float zoom = Mathf.SmoothStep(0f, 1f, progress / 0.26f)
                       - Mathf.SmoothStep(0f, 1f, (progress - 0.69f) / 0.31f);
            Vector2 centre = Vector2.Lerp(slot, focus, zoom);
            float scale = Mathf.Lerp(slotScale, Peak, zoom);

            // Local shade separates the enlarged heart from ships and bright arena artwork.
            Color shade = Theme.Ink;
            shade.a = 0.88f * zoom;
            for (int i = 0; i < 24; i++)
            {
                Vector2 a = MeshPainter.OnCircle(i, 24) * scale, b = MeshPainter.OnCircle(i + 1, 24) * scale;
                painter.Tri(centre, centre + a * 21, centre + b * 21, shade);
                painter.Quad(centre + a * 21, centre + b * 21, centre + b * 42, centre + a * 42,
                    shade, shade, Color.clear, Color.clear);
            }

            if (progress < Break)
            {
                float flash = Mathf.SmoothStep(0f, 1f, (progress - 0.36f) / (Break - 0.36f));
                Heart(painter, centre, scale, true, flash);
                return;
            }

            // The hollow outline returns to its slot while the shards stay at the impact point.
            Heart(painter, centre, scale, false, zoom);
            float t = (progress - Break) / 0.44f;
            if (t < 1f) Burst(painter, focus, Peak, t);
        }

        static void Burst(MeshPainter painter, Vector2 centre, float scale, float t)
        {
            float fade = 1f - t;
            for (int i = 0; i < Outline.Length; i++)
            {
                Vector2 a = Outline[i], b = Outline[(i + 1) % Outline.Length];
                Vector2 dir = (a + b).normalized;
                float speed = 30f + (i * 7 % 5) * 4f;
                Vector2 drift = dir * (speed * t) + Vector2.down * (25f * t * t);
                Vector2 origin = centre + drift * scale;
                Color shard = Color.Lerp(Color.white, i % 2 == 0 ? Red : Highlight, t * 4f);
                shard.a = 1f - t * t;
                float size = scale * fade;
                painter.Tri(origin, origin + a * size, origin + b * size, shard);
                Vector2 spark = origin + dir * (23f * scale);
                painter.Line(spark, spark + dir * (8f * size), 1.5f * size, shard);
            }
        }
    }
}
