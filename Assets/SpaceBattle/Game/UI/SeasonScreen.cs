using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using SpaceBattle.Data;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Current league and shortcuts to the season's three detail views.</summary>
    internal static class SeasonScreen
    {
        const float Pad = 32f;
        const TextAnchor Center = TextAnchor.MiddleCenter;

        public static void Build(RectTransform host, ScreenLayout layout, GameContent content, ProfileService profiles,
            UnityAction leagues, UnityAction rewards, UnityAction weekend, UnityAction startEvent, UnityAction back)
        {
            bool wide = layout == ScreenLayout.Landscape;
            var season = profiles.Season;
            Back(host, back);
            UiFactory.Label(host, host.rect.width - 740, 40, 690, 82,
                Loc.Tr("season.number", season.State.number) + "  ·  " + Loc.Tr("season.days_left", season.DaysLeft),
                34, Theme.Muted, true, TextAnchor.MiddleRight);

            float extra = layout.ExtraHeight(host);
            float top = (wide ? 132 : 186) + extra * (wide ? .5f : .32f);
            var hero = UiFactory.Node("League", host, wide ? 20 : 60, top, 960, 820);
            Rank(hero, profiles, content.Balance, wide);

            var item = profiles.Weekend;
            float w = wide ? 842 : 944;
            float height = item.Rule == null ? 388 : item.Active ? 738 : 592;
            float y = wide ? (host.rect.height + 104 - height) / 2 : (host.rect.height + top + 792 - height) / 2;
            var menu = UiFactory.Node("Sections", host, wide ? 1004 : 68, y, w, height);
            var list = Section(menu, 0, w, "league.all", Loc.Tr("league.prizes"), leagues);
            UiFactory.Art(list, 32, 24, 136, 136, MenuSprite.Trophy);

            string level = season.Level >= season.MaxLevel ? Loc.Tr("season.track_done", content.Balance.seasonExtraCredits)
                : Loc.Tr("cmd.level", season.Level, season.MaxLevel);
            var track = Section(menu, 204, w, "season.rewards", level, rewards);
            if (season.Look != null)
                UiFactory.ShipIcon(track, 32, 24, 136, 136, content.Looks[profiles.Profile.deck[0]], season.Look);
            else UiFactory.Art(track, 32, 24, 136, 136, MenuSprite.Cores);

            if (item.Rule == null) return;
            var duel = Section(menu, 408, w, "weekend.title", item.Active ? WeekendText.Name(item.Rule) : Loc.Tr("weekend.closed"), weekend);
            UiFactory.Art(duel, 32, 24, 136, 136, MenuSprite.Duel);
            if (item.Active)
                UiFactory.TextButton(menu, 0, 618, w, 120, MenuSprite.Launch, Loc.Tr("weekend.start"), 40, Theme.Ink, startEvent);
        }

        static void Back(Transform host, UnityAction back)
            => UiFactory.TextButton(host, 40, 40, 230, 82, MenuSprite.Panel, Loc.Tr("common.back"), 30, Color.white, back);

        static RectTransform Section(Transform menu, float y, float w, string key, string note, UnityAction open)
        {
            UiFactory.Button(menu, 0, y, w, 184, MenuSprite.Panel, open, out var row);
            UiFactory.FitText(UiFactory.Label(row, 198, 29, w - 290, 66, Loc.Tr(key), 44, Color.white, true), 30);
            UiFactory.FitText(UiFactory.Label(row, 198, 98, w - 290, 52, note, 33, Theme.Muted), 22);
            UiFactory.Label(row, w - 96, 0, 80, 174, "›", 74, Theme.Ice, false, Center);
            return row;
        }

        // Two rows of three emblems in League.Tier order, starting at the top left.
        static void Badge(Transform host, float cx, float cy, float size, int tier)
        {
            var badge = UiFactory.Graphic<RawImage>("Badge", host, cx - size / 2, cy - size / 2, size, size);
            badge.texture = Resources.Load<Texture2D>("Menu/LeagueBadges");
            badge.uvRect = new Rect(tier % 3 / 3f, tier < 3 ? .5f : 0f, 1f / 3, .5f);
        }

        static int TierCount(BalanceConfig b) => Mathf.Clamp(b.leagueTrophies?.Length ?? 0, 1, League.Count);

        static void Rank(RectTransform hero, ProfileService profiles, BalanceConfig b, bool wide)
        {
            int tier = profiles.LeagueTier, trophies = profiles.Profile.trophies;
            Color accent = Arenas.ForTier(tier).Light;
            var glow = accent;
            glow.a = .5f;
            MenuSkin.Glow(hero, 480, 286, 960, 610, glow);
            var lights = UiFactory.Graphic<ResultLights>("Sparks", hero, 0, 108, 960, 350);
            lights.material = ShipMaterials.Glow;
            lights.color = accent;
            Badge(hero, 480, 268, wide ? 488 : 556, tier);
            UiFactory.FitText(UiFactory.Label(hero, 0, 488, 960, 126, Loc.Tr("hangar.league", profiles.LeagueName), 88, accent, true, Center), 56);

            bool last = tier + 1 >= TierCount(b);
            int next = last ? 0 : b.leagueTrophies[tier + 1];
            float progress = last ? 1f : Mathf.InverseLerp(b.leagueTrophies[tier], next, trophies);
            UiFactory.Art(hero, 66, 654, 74, 74, MenuSprite.Trophy);
            UiFactory.FitText(UiFactory.Label(hero, 154, 648, last ? 330 : 162, 86, trophies.ToString(), 46, Color.white, true), 28);
            string goal = last ? Loc.Tr("league.highest") : Loc.Tr("league.next", next - trophies, League.Name(next, b));
            UiFactory.FitText(UiFactory.Label(hero, last ? 506 : 326, 648, last ? 386 : 460, 86, goal, 34, Theme.Muted, true, TextAnchor.MiddleRight), 23);
            if (!last) Badge(hero, 852, 692, 108, tier + 1);
            UiFactory.Bar(hero, 68, 752, 824, 20, progress);
        }

        public static void Leagues(RectTransform host, ScreenLayout layout, GameContent content, ProfileService profiles, UnityAction back)
        {
            Back(host, back);
            var b = content.Balance;
            bool wide = layout == ScreenLayout.Landscape;
            float w = host.rect.width - 96;
            UiFactory.Label(host, 280, 36, host.rect.width - 560, 90, Loc.Tr("league.all"), 56, Color.white, true, Center);
            int count = TierCount(b);
            float top = 168 + layout.ExtraHeight(host) / 2;
            float cell = wide ? (w + 16) / count : w;
            for (int i = 0; i < count; i++)
            {
                int min = i == 0 ? 0 : b.leagueTrophies[i];
                float width = wide ? cell - 16 : w;
                var card = UiFactory.Art(host, wide ? 48 + cell * i : 48, wide ? top : top + 228 * i,
                    width, wide ? 516 : 210, i == profiles.LeagueTier ? MenuSprite.Active : MenuSprite.Panel).rectTransform;
                Badge(card, wide ? width / 2 : 128, wide ? 148 : 105, wide ? 264 : 204, i);
                UiFactory.Label(card, wide ? 0 : 266, wide ? 274 : 36, wide ? width : 350, 68,
                    League.Name(min, b), 46, Arenas.ForTier(i).Light, true, wide ? Center : TextAnchor.MiddleLeft);
                UiFactory.Art(card, wide ? width / 2 - 78 : 266, wide ? 356 : 116, 52, 52, MenuSprite.Trophy);
                UiFactory.Label(card, wide ? width / 2 - 16 : 332, wide ? 352 : 112, 142, 60, min.ToString(), 36, Color.white, true);
                LeaguePrize(card, wide, profiles.Season.LeagueReward(min));
            }
            float y = top + (wide ? 548 : count * 228 + 12);
            int peak = profiles.Season.State.peak;
            string best = Loc.Tr("season.best_league", League.Name(peak, b), DailyText.Reward(profiles.Season.LeagueReward(peak)));
            UiFactory.FitText(UiFactory.Label(host, 56, y, w - 16, 68, Loc.Tr("season.end"), 42, Color.white, true, Center), 28);
            UiFactory.FitText(UiFactory.Label(host, 56, y + 80, w - 16, 58, best, 36, Theme.Sand, true, Center), 24);
            UiFactory.Label(host, 80, y + 158, w - 64, 136, Loc.Tr("season.reset", b.seasonTrophyFloor, b.seasonTrophyKeepPercent),
                30, Theme.Muted, false, TextAnchor.UpperCenter);
        }

        static void LeaguePrize(RectTransform card, bool wide, Reward reward)
        {
            float y = wide ? 438 : 76;
            bool both = reward.Credits > 0 && reward.Cores > 0;
            float w = both ? 252 : 124;
            float x = wide ? (card.rect.width - w) / 2 : card.rect.width - 44 - w;
            void Amount(float left, MenuSprite icon, int value)
            {
                UiFactory.Art(card, left, y, 56, 56, icon);
                UiFactory.Label(card, left + 58, y, 70, 56, value.ToString(), 34, Theme.Sand, true);
            }
            if (reward.Credits > 0) Amount(x, MenuSprite.Credits, reward.Credits);
            if (reward.Cores > 0) Amount(both ? x + 140 : x, MenuSprite.Cores, reward.Cores);
        }

        public static void Rewards(RectTransform host, ScreenLayout layout, GameContent content, ProfileService profiles, UnityAction back)
        {
            Back(host, back);
            var season = profiles.Season;
            bool wide = layout == ScreenLayout.Landscape;
            float w = wide ? 828 : 984, top = 150 + layout.ExtraHeight(host) / 2;
            UiFactory.Label(host, host.rect.width - 448, 40, 400, 82, Loc.Tr("daily.cores", profiles.Profile.cores), 32, Theme.Sand, true, TextAnchor.MiddleRight);
            UiFactory.FitText(UiFactory.Label(host, 48, top, w, 90, Title(season), 60, Color.white, true, Center), 36);
            if (season.Look != null)
            {
                float size = wide ? 470 : 340;
                MenuSkin.Glow(host, 48 + w / 2, top + 108 + size / 2, w, size * 1.4f, new Color(.22f, .55f, .95f, .38f));
                UiFactory.ShipIcon(host, 48 + (w - size) / 2, top + 108, size, size, content.Looks[profiles.Profile.deck[0]], season.Look);
            }
            Progress(Panel(host, 48, top + (wide ? 648 : 476), w, 206), w, season, content.Balance);
            var panel = wide ? Panel(host, 902, top, 970, 862) : Panel(host, 48, top + 704, w, 1018);
            Track(panel, panel.rect.width, content, profiles);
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

        public static void Weekend(RectTransform host, ScreenLayout layout, ProfileService profiles, UnityAction start, UnityAction back)
        {
            Back(host, back);
            var weekend = profiles.Weekend;
            var rule = weekend.Rule;
            if (rule == null) return;
            bool wide = layout == ScreenLayout.Landscape;
            bool on = weekend.Active;
            float h = on ? 720 : 592;
            float y = (host.rect.height - h - (wide ? 0 : 472)) / 2;
            float w = wide ? 1080 : 984;
            float cx = wide ? 420 : 540, cy = y + (wide ? h / 2 : 190);
            MenuSkin.Glow(host, cx, cy, 800, 640, new Color(.14f, .56f, 1f, .5f));
            UiFactory.Art(host, cx - 178, cy - 178, 356, 356, MenuSprite.Duel);
            var panel = Panel(host, wide ? 792 : 48, wide ? y : y + 472, w, h);
            float inner = w - 2 * Pad;
            UiFactory.Label(panel, Pad, 34, inner, 54, Loc.Tr("weekend.title"), 36, Theme.Mint, true);
            UiFactory.Label(panel, w - Pad - 420, 34, 420, 54, on ? Loc.Tr("weekend.wins", weekend.Wins) : Loc.Tr("weekend.closed"), 28, on ? Color.white : Theme.Muted, true, TextAnchor.MiddleRight);
            UiFactory.Label(panel, Pad, 112, inner, 84, WeekendText.Name(rule), 60, Color.white, true);
            UiFactory.Label(panel, Pad, 212, inner, 144, WeekendText.Rules(rule), 33, Theme.Muted, false, TextAnchor.UpperLeft);

            const float Gap = 12f;
            int count = weekend.Goals.Count;
            float cell = (inner - Gap * (count - 1)) / Mathf.Max(1, count);
            float actionY = panel.rect.height - 134;
            const float goalsY = 388;
            for (int i = 0; i < count; i++)
            {
                int wins = weekend.Goals[i];
                bool paid = weekend.Wins >= wins;
                var card = UiFactory.Art(panel, Pad + i * (cell + Gap), goalsY, cell, 146, on && wins == weekend.NextGoal ? MenuSprite.Active : MenuSprite.Panel).transform;
                UiFactory.FitText(UiFactory.Label(card, 8, 20, cell - 16, 46, Loc.Tr("weekend.goal", wins), 31, Color.white, true, TextAnchor.MiddleCenter), 16);
                string reward = paid ? Loc.Tr("daily.claimed") : DailyText.Reward(weekend.RewardAt(i));
                UiFactory.FitText(UiFactory.Label(card, 8, 76, cell - 16, 46, reward, 30, paid ? Theme.Muted : Theme.Sand, true, TextAnchor.MiddleCenter), 16);
            }

            if (on) UiFactory.TextButton(panel, Pad, actionY, inner, 112, MenuSprite.Launch, Loc.Tr("weekend.start"), 40, Theme.Ink, start);
        }
    }
}
