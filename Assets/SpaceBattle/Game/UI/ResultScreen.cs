using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Round debrief, or the match summary: rewards, what is new, the next goal and another duel.</summary>
    internal static class ResultScreen
    {
        /// <param name="again">Starts another duel of the same kind; null if there is none to start.</param>
        public static void Build(RectTransform host, ScreenLayout layout, GameContent content, MatchSession session, ProfileService profiles,
            UnityAction nextRound, UnityAction toHangar, UnityAction again)
        {
            bool wide = layout == ScreenLayout.Landscape;
            float w = wide ? 852 : 984;
            float x = host.rect.width - 48 - w;
            float buttons = ResultPanel.Build(host, wide, x, w, content, session, profiles);
            Actions(host, x, buttons, w, session, nextRound, toHangar, again);
        }

        static void Actions(Transform host, float x, float buttons, float w, MatchSession session,
            UnityAction nextRound, UnityAction toHangar, UnityAction again)
        {
            if (!session.Finished)
            {
                UiFactory.TextButton(host, x, buttons, w, 138, MenuSprite.Launch, Loc.Tr("result.next_round"), 46, Theme.Ink, nextRound);
                return;
            }
            if (again == null)
            {
                UiFactory.TextButton(host, x, buttons, w, 138, MenuSprite.Launch, Loc.Tr("common.to_hangar"), 46, Theme.Ink, toHangar);
                return;
            }
            const float Gap = 16f;
            float side = Mathf.Round(w * 0.36f);
            UiFactory.TextButton(host, x, buttons, side, 138, MenuSprite.Panel, Loc.Tr("common.to_hangar"), 34, Color.white, toHangar);
            UiFactory.TextButton(host, x + side + Gap, buttons, w - side - Gap, 138, MenuSprite.Launch, Loc.Tr(session.Mode == MatchMode.DailyDuel ? "result.try_again" : "result.again"), 40, Theme.Ink, again);
        }

        internal delegate void Icon(Transform parent, float x, float y, float size);

        internal static List<(string text, Color color, Icon icon)> News(GameContent content, MatchRewards rewards, ProfileService profiles)
        {
            Icon Sprite(MenuSprite art) => (parent, x, y, size) => UiFactory.Art(parent, x, y, size, size, art);

            var news = new List<(string, Color, Icon)>();
            foreach (int id in rewards.NewShips)
            {
                var ship = content.Db.GetById(id);
                news.Add((Loc.Tr("result.new_ship", ShipText.ShipName(ship)), Theme.Mint, (parent, x, y, size) => UiFactory.ShipIcon(parent, x, y, size, size, content.Looks[ship.Id])));
            }
            if (rewards.NewLeague) news.Add((Loc.Tr("result.new_league", profiles.LeagueName), Theme.Mint, Sprite(MenuSprite.Trophy)));
            if (rewards.NewCommanderLevel > 0)
                news.Add((Loc.Tr("result.new_level", rewards.NewCommanderLevel, profiles.CommanderBonusPercent), Theme.Mint, Sprite(MenuSprite.Commander)));
            if (rewards.WeekendGoal > 0)
                news.Add((Loc.Tr("result.weekend_goal", rewards.WeekendGoal, DailyText.Reward(rewards.WeekendReward)), Theme.Sand, Sprite(MenuSprite.Duel)));
            if (rewards.SeasonLevel > 0)
            {
                // The last level of the track may give nothing but the look.
                var season = rewards.SeasonReward;
                string text = season.Credits > 0 || season.Cores > 0
                    ? Loc.Tr("result.season_reward", rewards.SeasonLevel, DailyText.Reward(season))
                    : Loc.Tr("result.season_level", rewards.SeasonLevel);
                news.Add((text, Theme.Mint, Sprite(MenuSprite.Trophy)));
            }
            if (rewards.SeasonLook != null) news.Add((Loc.Tr("result.commander_look", CosmeticText.Full(rewards.SeasonLook)), Theme.Sand, Sprite(MenuSprite.Trophy)));
            var path = rewards.CommanderReward;
            if (path.Credits > 0 || path.Cores > 0) news.Add((Loc.Tr("result.commander_reward", DailyText.Reward(path)), Theme.Sand, Sprite(path.Credits > 0 ? MenuSprite.Credits : MenuSprite.Cores)));
            foreach (var look in rewards.CommanderCosmetics)
                news.Add((Loc.Tr("result.commander_look", CosmeticText.Full(look)), Theme.Sand, Sprite(MenuSprite.Commander)));
            if (rewards.MasteredShips.Count > 0)
            {
                var ships = new List<string>();
                foreach (int id in rewards.MasteredShips)
                    ships.Add(Loc.Tr("result.mastery_ship", ShipText.ShipName(content.Db.GetById(id)), profiles.Mastery.Level(id)));
                news.Add((Loc.Tr("result.mastery", string.Join(", ", ships)), Theme.Mint, Sprite(MenuSprite.Commander)));
            }
            if (rewards.MasteryCores > 0) news.Add((Loc.Tr("result.mastery_cores", rewards.MasteryCores), Theme.Sand, Sprite(MenuSprite.Cores)));
            if (rewards.Achievements.Count == 1)
                news.Add((Loc.Tr("result.achievement", AchievementText.Full(rewards.Achievements[0], content), rewards.AchievementCores), Theme.Mint, Sprite(MenuSprite.Duel)));
            else if (rewards.Achievements.Count > 1)
                news.Add((Loc.Tr("result.achievements", rewards.Achievements.Count, rewards.AchievementCores), Theme.Mint, Sprite(MenuSprite.Duel)));
            foreach (var quest in rewards.CompletedQuests)
                news.Add((Loc.Tr("result.quest", DailyText.Quest(quest), content.Balance.questCredits), Color.white, Sprite(MenuSprite.Credits)));
            if (rewards.ChestOpened) news.Add((Loc.Tr("result.chest", DailyText.Reward(profiles.Daily.Chest)), Theme.Sand, Sprite(MenuSprite.Credits)));
            return news;
        }

        /// <summary>What to play on for: the next unlock or, in the Duel of the Day, a better result.</summary>
        internal static void Goal(Transform panel, float y, float w, GameContent content, MatchSession session, ProfileService profiles)
        {
            string text;
            float ratio;
            if (session.Mode == MatchMode.DailyDuel)
            {
                text = Loc.Tr("result.daily_goal", profiles.Daily.State.duelBest, session.Config.StartingLives, profiles.Daily.DuelAttemptsLeft);
                ratio = (float)profiles.Daily.State.duelBest / session.Config.StartingLives;
            }
            else if (session.Mode == MatchMode.Weekend)
            {
                int next = profiles.Weekend.NextGoal;
                text = next > 0 ? Loc.Tr("result.weekend_next", profiles.Weekend.Wins, next) : Loc.Tr("result.weekend_done");
                ratio = next > 0 ? (float)profiles.Weekend.Wins / next : 1f;
            }
            else
            {
                var goal = profiles.NextGoal();
                if (goal == null) return;
                text = goal.Ship != null
                    ? Loc.Tr("result.goal_ship", ShipText.ShipName(goal.Ship), goal.Left)
                    : Loc.Tr("result.goal_league", League.Name(goal.Target, content.Balance), goal.Left);
                ratio = goal.Ratio;
            }
            UiFactory.FitText(UiFactory.Label(panel, 32, y, w, 50, text, 30, Color.white, true, TextAnchor.MiddleCenter), 18);
            UiFactory.Bar(panel, 32, y + 60, w, 36, ratio);
        }
    }
}
