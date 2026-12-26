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
        public static void Build(RectTransform host, GameContent content, MatchSession session, Arena arena, PlayerProfile profile, UnityAction next)
        {
            var m = session.Match;
            bool final = m.Phase == MatchPhase.Finished;
            int shown = final ? m.Outcome : m.LastRoundWinner;

            UiFactory.Label(host, 44, 44, 992, 36, Loc.Tr(final ? "result.match_over" : "result.round_over"), 28, Theme.Mint, true);

            string title = shown > 0 ? Loc.Tr("result.win") : shown < 0 ? Loc.Tr("result.lose") : Loc.Tr("result.draw");
            UiFactory.Label(host, 44, 96, 992, 120, title, 90, shown < 0 ? Theme.Sand : Theme.Mint, true);

            UiFactory.Panel(host, 36, 236, 1008, 740, Theme.Panel);
            UiFactory.Sky(host, 36, 236, 1008, 740, arena);
            UiFactory.Graphic<BattleView>("Battle", host, 36, 236, 1008, 740).Show(m.Battle, content.Looks);

            UiFactory.Label(host, 48, 1010, 992, 110, Loc.Tr("result.strength", m.Battle.Health(true), m.Battle.Health(false)), 34, Theme.Muted, false, TextAnchor.UpperLeft);

            string note = final
                ? Loc.Tr("result.final_note", m.PlayerLives, m.RivalLives, profile.credits, profile.trophies)
                : m.LastRoundWinner == 0 ? Loc.Tr("result.draw_note")
                : m.LastRoundWinner > 0 ? Loc.Tr("result.rival_comeback")
                : Loc.Tr("result.player_comeback");
            UiFactory.Label(host, 48, 1160, 992, 110, note, 30, Color.white, true, TextAnchor.UpperLeft);

            if (final)
                UiFactory.Label(host, 48, 1290, 992, 60, Loc.Tr("result.reward", session.CreditReward, session.TrophyReward), 30, Theme.Mint, true, TextAnchor.UpperLeft);

            UiFactory.Button(host, 48, 1736, 984, 124, Theme.Mint, next, out var btn);
            UiFactory.Label(btn, 0, 0, 984, 124, Loc.Tr(final ? "common.to_hangar" : "result.next_round"), 46, Theme.Ink, true, TextAnchor.MiddleCenter);
        }
    }
}
