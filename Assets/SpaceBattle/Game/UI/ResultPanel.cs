using UnityEngine;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    internal static class ResultPanel
    {
        const TextAnchor Center = TextAnchor.MiddleCenter;

        // The score and the action buttons stay visible even when the list of unlocks scrolls.
        public static float Build(RectTransform host, bool wide, float x, float w, GameContent content,
            MatchSession session, ProfileService profiles)
        {
            // A tied round may cost only one side its last life.
            int outcome = session.Finished ? session.Match.Outcome : session.Match.LastRoundWinner;
            var news = session.Finished ? ResultScreen.News(content, session.Rewards, profiles) : null;
            int rows = news?.Count ?? 0;
            float newsHeight = Mathf.Min(rows, 3) * 80;
            bool goal = session.Finished && (session.Mode != MatchMode.Ranked || profiles.NextGoal() != null);
            float statsHeight = session.Finished ? 410 : 448;
            float height = statsHeight + newsHeight + (goal ? 170 : 0);
            float block = height + 178; // gap and buttons
            float top = wide ? (host.rect.height - block) / 2 : (host.rect.height - block + 820) / 2;
            float cx = wide ? x / 2 : host.rect.width / 2;
            float cy = (wide ? host.rect.height : top) / 2;
            UiFactory.FullScreen("Shade", host, new Color(0.01f, 0.02f, 0.07f, 0.4f));
            Header(host, cx, cy - 410, session, outcome);

            var panel = UiFactory.Art(host, x, top, w, height, MenuSprite.Panel).rectTransform;
            if (session.Finished)
            {
                Balance(panel, w, session, profiles);
                if (newsHeight > 0)
                {
                    float newsTop = statsHeight - 12;
                    var list = UiFactory.ScrollView("News", panel, 32, newsTop, w - 64, newsHeight, rows * 80);
                    if (rows > 3)
                    {
                        float thumb = newsHeight * 3 / rows;
                        var track = UiFactory.Panel(panel, w - 26, newsTop, 6, newsHeight, Theme.Raised);
                        var marker = UiFactory.Panel(track.transform, 0, 0, 6, thumb, Theme.Mint).rectTransform;
                        list.GetComponentInParent<UnityEngine.UI.ScrollRect>().onValueChanged.AddListener(position =>
                            marker.anchoredPosition = Vector2.down * ((1 - position.y) * (newsHeight - thumb)));
                    }
                    float y = 0;
                    foreach (var item in news)
                    {
                        item.icon(list, 0, y + 8, 64);
                        var line = UiFactory.Label(list, 80, y, w - 144, 80, item.text, 31, item.color, true);
                        UiFactory.FitText(line, 27);
                        while (line.fontSize > 20 && line.preferredHeight > 80) line.fontSize--;
                        y += 80;
                    }
                }
                if (goal)
                {
                    UiFactory.Panel(panel, 32, height - 166, w - 64, 2, Theme.Raised);
                    ResultScreen.Goal(panel, height - 136, w - 64, content, session, profiles);
                }
            }
            else NextDraft(panel, w, session, outcome);
            return top + height + 40;
        }

        static void Header(RectTransform host, float cx, float y, MatchSession session, int outcome)
        {
            var m = session.Match;
            var (emblem, accent, glow, titleKey) = outcome switch
            {
                1 => (MenuSprite.Victory, Theme.Sand, new Color(1f, 0.56f, 0.06f, 0.55f), session.Finished ? "result.win" : "result.round_won"),
                -1 => (MenuSprite.Defeat, Theme.Enemy, new Color(0.82f, 0.08f, 0.21f, 0.52f), session.Finished ? "result.lose" : "result.round_lost"),
                _ => (MenuSprite.Draw, Theme.Ice, new Color(0.05f, 0.53f, 1f, 0.65f), session.Finished ? "result.draw" : "result.round_draw")
            };
            var header = UiFactory.Node(emblem.ToString(), host, cx - 480, y, 960, 820);
            MenuSkin.Glow(header, 480, 268, 940, 536, glow);
            var lights = UiFactory.Graphic<ResultLights>("Sparks", header, 0, 52, 960, 350);
            lights.material = ShipMaterials.Glow;
            lights.color = accent;
            var tag = Loc.Tr(session.Finished ? "result.match_over" : "result.round_over");
            UiFactory.Label(header, 230, 0, 500, 48, tag, 34, Theme.Muted, true, Center);
            UiFactory.Panel(header, 78, 23, 164, 3, accent);
            UiFactory.Panel(header, 718, 23, 164, 3, accent);
            UiFactory.Art(header, 160, 76, 640, 320, emblem);
            UiFactory.FitText(UiFactory.Label(header, 24, 397, 912, 136, Loc.Tr(titleKey), 112, accent, true, Center), 74);
            UiFactory.FitText(UiFactory.Label(header, 10, 545, 940, 56, Reason(session, outcome), 40, Color.white, false, Center), 30);

            if (session.Finished)
            {
                string note = m.Surrendered ? Loc.Tr("result.surrender_rewards")
                    : Loc.Tr("result.hull_score", m.Battle.Health(true), m.Battle.Health(false), session.RivalName);
                UiFactory.FitText(UiFactory.Label(header, 20, 600, 920, 46, note, 34, Theme.Muted, false, Center), 26);
            }
            UiFactory.Label(header, 0, 684, 960, 42, Loc.Tr("result.lives"), 28, Theme.Muted, true, Center);
            UiFactory.Label(header, 380, 718, 200, 100, $"{m.PlayerLives} : {m.RivalLives}", 68, Color.white, true, Center);
            float step = Mathf.Min(54, 260f / session.Config.StartingLives);
            float width = step * session.Config.StartingLives;
            Side(380 - width, m.PlayerLives, true);
            Side(580, m.RivalLives, false);

            void Side(float start, int lives, bool player)
            {
                // The name goes under its hearts and stops short of the middle.
                float centre = start + width / 2, nameW = 2 * (Mathf.Abs(480 - centre) - 16);
                UiFactory.FitText(UiFactory.Label(header, centre - nameW / 2, 792, nameW, 40,
                    player ? session.PlayerName : session.RivalName, 34, player ? Theme.Mint : Theme.Sand, true, Center), 16);
                var row = UiFactory.Graphic<MeshLayer>("Hearts", header, start, 736, width, 64);
                row.Paint = painter =>
                {
                    for (int i = 0; i < session.Config.StartingLives; i++)
                    {
                        float offset = (i + 0.5f) * step;
                        FleetLives.Heart(painter, new Vector2(player ? offset : width - offset, -32), step / 48, i < lives);
                    }
                };
            }
        }

        static string Reason(MatchSession session, int outcome)
        {
            int round = session.Match.Round;
            if (outcome == 0) return Loc.Tr(session.Finished ? "result.draw_final" : "result.draw_note");
            bool won = outcome > 0;
            if (session.Match.Surrendered) return Loc.Tr("result.surrendered", round);
            if (!session.Finished) return Loc.Tr(won ? "result.rival_life_lost" : "result.life_lost", round, session.RivalName);
            if (won && session.Mode == MatchMode.DailyDuel)
                return Loc.Tr("result.daily_kept", session.LivesKept, session.Config.StartingLives);
            return Loc.Tr(won ? "result.rival_out_of_lives" : "result.out_of_lives", round, session.RivalName);
        }

        static void Balance(Transform panel, float w, MatchSession session, ProfileService profiles)
        {
            var p = profiles.Profile;
            var rewards = session.Rewards;
            float delta = w - 434, total = w - 232;
            UiFactory.Label(panel, delta, 26, 192, 44, Loc.Tr("result.change"), 27, Theme.Muted, true, Center);
            UiFactory.Label(panel, total, 26, 200, 44, Loc.Tr("result.balance"), 27, Theme.Muted, true, Center);
            UiFactory.Panel(panel, 32, 82, w - 64, 2, Theme.Raised);
            Row(94, MenuSprite.Credits, "result.credits", rewards.Credits, p.credits);
            if (session.Mode == MatchMode.Weekend && session.Match.Outcome > 0)
                Row(194, MenuSprite.Trophy, "result.event_wins", 1, profiles.Weekend.Wins);
            else Row(194, MenuSprite.Trophy, "result.trophies", rewards.Trophies, p.trophies);
            Row(294, MenuSprite.Commander, "result.points", rewards.SeasonPoints, profiles.Season.State.points);

            void Row(float y, MenuSprite art, string key, int change, int balance)
            {
                UiFactory.Art(panel, 36, y + 8, 80, 80, art);
                UiFactory.FitText(UiFactory.Label(panel, 136, y, delta - 136, 96, Loc.Tr(key), 38, Color.white, true), 28);
                var color = change < 0 ? Theme.Enemy : change > 0 ? Theme.Mint : Theme.Muted;
                UiFactory.FitText(UiFactory.Label(panel, delta, y, 192, 96, change.ToString("+0;-0;0"), 50, color, true, Center), 26);
                UiFactory.FitText(UiFactory.Label(panel, total, y, 200, 96, balance.ToString(), 44, Color.white, true, Center), 26);
            }
        }

        static void NextDraft(Transform panel, float w, MatchSession session, int outcome)
        {
            var m = session.Match;
            UiFactory.Label(panel, 24, 28, w - 48, 58, Loc.Tr("result.hull"), 36, Theme.Muted, true, Center);
            UiFactory.FitText(UiFactory.Label(panel, 24, 92, w / 2 - 24, 82, $"{session.PlayerName}  {m.Battle.Health(true)}", 48, Theme.Mint, true, Center), 26);
            UiFactory.FitText(UiFactory.Label(panel, w / 2, 92, w / 2 - 24, 82, $"{session.RivalName}  {m.Battle.Health(false)}", 48, Theme.Sand, true, Center), 26);
            UiFactory.Panel(panel, 40, 204, w - 80, 2, Theme.Raised);
            var (icon, tint, note) = outcome switch
            {
                1 => (MenuSprite.Upgrade, Theme.Sand, "result.rival_comeback"),
                -1 => (MenuSprite.Upgrade, Theme.Mint, "result.player_comeback"),
                _ => (MenuSprite.Duel, Theme.Ice, "result.draw_draft")
            };
            UiFactory.Art(panel, 36, 252, 132, 132, icon);
            UiFactory.Label(panel, 196, 232, w - 226, 60, Loc.Tr("result.next_draft", m.Round + 1), 42, tint, true);
            UiFactory.Label(panel, 196, 296, w - 226, 106, Loc.Tr(note, session.RivalName), 36, Color.white);
        }
    }
}
