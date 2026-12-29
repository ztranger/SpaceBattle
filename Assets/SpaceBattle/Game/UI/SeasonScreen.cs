using UnityEngine;
using UnityEngine.Events;
using SpaceBattle.Data;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>The season: its reward track, the weekend event and what happens to the league at the end.</summary>
    internal static class SeasonScreen
    {
        const float Pad = 32f;

        public static void Build(RectTransform host, ScreenLayout layout, GameContent content, ProfileService profiles, UnityAction startEvent, UnityAction back)
        {
            // Portrait: one column. Landscape: the track on the left, the event and the league on the right.
            bool wide = layout == ScreenLayout.Landscape;
            var season = profiles.Season;
            float w = wide ? 900 : 984, x = wide ? 972 : 48; // x of the second half
            float top = wide ? 150 : 250;

            UiFactory.TextButton(host, 40, 40, 230, 82, MenuSprite.Panel, Loc.Tr("common.back"), 30, Color.white, back);
            UiFactory.Label(host, (wide ? 1872 : 1032) - 400, 40, 400, 82, Loc.Tr("daily.cores", profiles.Profile.cores), 32, Theme.Sand, true, TextAnchor.MiddleRight);
            UiFactory.FitText(UiFactory.Label(host, wide ? 310 : 48, wide ? 36 : 140, wide ? 1060 : 830, 90, Title(season), wide ? 60 : 64, Color.white, true), 36);

            if (season.Look != null)
            {
                int ship = profiles.Profile.deck[0];
                UiFactory.ShipIcon(host, wide ? 1390 : 896, wide ? 14 : 112, 130, 130, content.Looks[ship], season.Look);
            }

            Progress(Panel(host, 48, top, w, 206), w, season, content.Balance);
            float extra = layout.ExtraHeight(host);
            float trackHeight = 640 + (wide ? extra : extra * 0.7f);
            Track(Panel(host, 48, top + 220, w, trackHeight), w, content, profiles);
            float y = wide ? top : top + 234 + trackHeight;
            float leagueY = host.rect.height - (wide ? 460 : 326);
            Event(Panel(host, x, y, w, leagueY - y - 14), w, profiles.Weekend, startEvent);
            League(Panel(host, x, leagueY, w, wide ? 390 : 260), w, content.Balance, profiles);
        }

        static string Title(SeasonService season) => season.Look != null
            ? Loc.Tr("season.title", season.State.number, CosmeticText.Name(season.Look))
            : Loc.Tr("season.number", season.State.number);

        static RectTransform Panel(Transform host, float x, float y, float w, float h) => UiFactory.Art(host, x, y, w, h, MenuSprite.Panel).rectTransform;

        static void Progress(Transform panel, float w, SeasonService season, BalanceConfig b)
        {
            float inner = w - 2 * Pad;
            bool done = season.Level >= season.MaxLevel;
            string level = done ? Loc.Tr("season.track_done", b.seasonExtraCredits) : Loc.Tr("cmd.level", season.Level, season.MaxLevel);
            UiFactory.FitText(UiFactory.Label(panel, Pad, 16, inner - 280, 50, level, 38, Color.white, true), 22);
            UiFactory.Label(panel, w - Pad - 270, 16, 270, 50, Loc.Tr("season.days_left", season.DaysLeft), 28, Theme.Mint, true, TextAnchor.MiddleRight);
            UiFactory.Bar(panel, Pad, 78, inner, 32, (float)season.PointsIntoLevel / season.PointsPerLevel);
            UiFactory.Label(panel, Pad, 118, inner, 36, Loc.Tr("season.points", season.PointsIntoLevel, season.PointsPerLevel), 26, Color.white);
            UiFactory.FitText(UiFactory.Label(panel, Pad, 154, inner, 36, Loc.Tr("season.earn", b.seasonPointsPerMatch, b.seasonPointsPerMatch + b.seasonPointsWinBonus, b.seasonPointsPerQuest), 26, Theme.Muted), 18);
        }

        static void Track(RectTransform panel, float w, GameContent content, ProfileService profiles)
        {
            const float Side = 18f, Gap = 8f, Top = 66f;
            const int Columns = 5;
            var season = profiles.Season;
            UiFactory.Label(panel, Side + 6, 10, w - 60, 50, Loc.Tr("season.rewards"), 32, Theme.Mint, true);
            int count = season.MaxLevel, rows = (count + Columns - 1) / Columns;
            if (count == 0) return;
            float tileW = (w - 2 * Side - Gap * (Columns - 1)) / Columns, tileH = (panel.rect.height - Top - Side - Gap * (rows - 1)) / rows;
            for (int i = 0; i < count; i++)
            {
                int level = i + 1;
                RewardTile.Create(panel, Side + i % Columns * (tileW + Gap), Top + i / Columns * (tileH + Gap), tileW, tileH,
                    Loc.Tr("cmd.tile_level", level), season.RewardAt(level), season.LookAt(level),
                    level <= season.State.paid, level == season.State.paid + 1, content, profiles.Profile.deck[0]);
            }
        }

        static void Event(RectTransform panel, float w, WeekendService weekend, UnityAction start)
        {
            var rule = weekend.Rule;
            if (rule == null) return;
            float inner = w - 2 * Pad;
            bool on = weekend.Active;
            UiFactory.Label(panel, Pad, 16, inner, 46, Loc.Tr("weekend.title"), 32, Theme.Mint, true);
            UiFactory.Label(panel, w - Pad - 420, 16, 420, 46, on ? Loc.Tr("weekend.wins", weekend.Wins) : Loc.Tr("weekend.soon"), 28, on ? Color.white : Theme.Muted, true, TextAnchor.MiddleRight);
            UiFactory.Label(panel, Pad, 64, inner, 54, WeekendText.Name(rule), 42, Color.white, true);
            UiFactory.Label(panel, Pad, 122, inner, 72, WeekendText.Rules(rule), 26, Theme.Muted, false, TextAnchor.UpperLeft);

            const float Gap = 12f;
            int count = weekend.Goals.Count;
            float cell = (inner - Gap * (count - 1)) / Mathf.Max(1, count);
            float actionY = panel.rect.height - 134;
            float goalsY = (202 + actionY - 120) / 2;
            for (int i = 0; i < count; i++)
            {
                int wins = weekend.Goals[i];
                bool paid = weekend.Wins >= wins;
                var card = UiFactory.Art(panel, Pad + i * (cell + Gap), goalsY, cell, 104, on && wins == weekend.NextGoal ? MenuSprite.Active : MenuSprite.Panel).transform;
                UiFactory.FitText(UiFactory.Label(card, 8, 12, cell - 16, 36, Loc.Tr("weekend.goal", wins), 26, Color.white, true, TextAnchor.MiddleCenter), 16);
                string reward = paid ? Loc.Tr("daily.claimed") : DailyText.Reward(weekend.RewardAt(i));
                UiFactory.FitText(UiFactory.Label(card, 8, 52, cell - 16, 36, reward, 26, paid ? Theme.Muted : Theme.Sand, true, TextAnchor.MiddleCenter), 16);
            }

            if (on) UiFactory.TextButton(panel, Pad, actionY, inner, 112, MenuSprite.Launch, Loc.Tr("weekend.start"), 40, Theme.Ink, start);
            else UiFactory.Label(panel, Pad, actionY, inner, 112, Loc.Tr("weekend.closed"), 28, Theme.Sand, false, TextAnchor.MiddleCenter);
        }

        static void League(Transform panel, float w, BalanceConfig b, ProfileService profiles)
        {
            float inner = w - 2 * Pad;
            int peak = profiles.Season.State.peak;
            UiFactory.Label(panel, Pad, 16, inner, 46, Loc.Tr("season.end"), 32, Theme.Mint, true);
            string best = Loc.Tr("season.best_league", Meta.League.Name(peak, b), DailyText.Reward(profiles.Season.LeagueReward(peak)));
            UiFactory.FitText(UiFactory.Label(panel, Pad, 66, inner, 46, best, 30, Theme.Sand, true), 20);
            UiFactory.Label(panel, Pad, 118, inner, 120, Loc.Tr("season.reset", b.seasonTrophyFloor, b.seasonTrophyKeepPercent), 26, Theme.Muted, false, TextAnchor.UpperLeft);
        }
    }
}
