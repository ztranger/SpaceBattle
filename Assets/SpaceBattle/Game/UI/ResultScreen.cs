using UnityEngine;
using UnityEngine.Events;
using SpaceBattle.Core.Match;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Round/match debrief: outcome, post-battle strength, rewards, next step.</summary>
    internal static class ResultScreen
    {
        public static void Build(RectTransform host, ScreenLayout layout, GameContent content, MatchSession session, Arena arena, PlayerProfile profile, UnityAction next)
        {
            // Portrait: the text is under the battlefield. Landscape: to the right of it.
            bool wide = layout == ScreenLayout.Landscape;
            float x = wide ? 1212 : 48, w = wide ? 660 : 984; // the text column
            float top = wide ? 236 : 1010;
            var m = session.Match;
            bool final = m.Phase == MatchPhase.Finished;
            int shown = final ? m.Outcome : m.LastRoundWinner;

            UiFactory.Label(host, 44, 44, 992, 36, Loc.Tr(final ? "result.match_over" : "result.round_over"), 28, Theme.Mint, true);

            string title = shown > 0 ? Loc.Tr("result.win") : shown < 0 ? Loc.Tr("result.lose") : Loc.Tr("result.draw");
            UiFactory.Label(host, 44, 96, 992, 120, title, 90, shown < 0 ? Theme.Sand : Theme.Mint, true);

            var field = wide ? new Rect(36, 236, 1128, 796) : new Rect(36, 236, 1008, 740);
            UiFactory.Panel(host, field.x, field.y, field.width, field.height, Theme.Panel);
            UiFactory.Sky(host, field.x, field.y, field.width, field.height, arena);
            UiFactory.Graphic<BattleView>("Battle", host, field.x, field.y, field.width, field.height).Show(m.Battle, content.Looks, wide);

            UiFactory.Label(host, x, top, w, 110, Loc.Tr("result.strength", m.Battle.Health(true), m.Battle.Health(false)), 34, Theme.Muted, false, TextAnchor.UpperLeft);

            string note = final
                ? Loc.Tr("result.final_note", m.PlayerLives, m.RivalLives, profile.credits, profile.trophies)
                : m.LastRoundWinner == 0 ? Loc.Tr("result.draw_note")
                : m.LastRoundWinner > 0 ? Loc.Tr("result.rival_comeback")
                : Loc.Tr("result.player_comeback");
            UiFactory.Label(host, x, top + 150, w, 110, note, 30, Color.white, true, TextAnchor.UpperLeft);

            if (final)
                UiFactory.Label(host, x, top + 280, w, 60, Loc.Tr("result.reward", session.CreditReward, session.TrophyReward), 30, Theme.Mint, true, TextAnchor.UpperLeft);

            UiFactory.TextButton(host, x, wide ? 908 : 1736, w, 124, Theme.Mint, Loc.Tr(final ? "common.to_hangar" : "result.next_round"), 46, Theme.Ink, next);
        }
    }
}
