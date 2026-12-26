using System;
using UnityEngine;
using UnityEngine.UI;
using SpaceBattle.Core.Combat;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Battle phase: advances the BattleRunner every frame and shows it live.</summary>
    internal sealed class BattleScreen : MonoBehaviour
    {
        MatchSession session;
        BattleRunner runner;
        BattleView view;
        Text timer;
        Action onDone;

        public static void Build(RectTransform host, MatchSession session, BattleRunner runner, GameContent content, Arena arena, string arenaName, Action onDone)
        {
            var m = session.Match;
            int lives = session.Config.StartingLives;

            UiFactory.Label(host, 44, 36, 620, 34, Loc.Tr("battle.tag", m.Round), 28, Theme.Mint, true);
            UiFactory.Label(host, 560, 36, 460, 34, Loc.Tr("battle.arena", arenaName), 24, Theme.Muted, true, TextAnchor.MiddleRight);
            UiFactory.Label(host, 48, 78, 992, 40, Loc.Tr("lives", m.PlayerLives, lives, m.RivalLives, lives), 30, Theme.Muted);

            UiFactory.Panel(host, 36, 150, 1008, 1480, Theme.Ink);
            UiFactory.Sky(host, 36, 150, 1008, 1480, arena);
            var view = UiFactory.Graphic<BattleView>("Battle", host, 36, 150, 1008, 1480);
            view.Show(m.Battle, content.Looks);

            UiFactory.Label(host, 56, 166, 500, 36, Loc.Tr("battle.enemy"), 26, Theme.Sand, true);
            UiFactory.Label(host, 56, 1586, 500, 36, Loc.Tr("hangar.your_fleet"), 26, Theme.Mint, true);
            var timer = UiFactory.Label(host, 540, 1586, 480, 40, Loc.Tr("battle.autobattle"), 30, Color.white, true, TextAnchor.MiddleRight);

            var screen = view.gameObject.AddComponent<BattleScreen>();
            screen.session = session;
            screen.runner = runner;
            screen.view = view;
            screen.timer = timer;
            screen.onDone = onDone;
            runner.Ticked += screen.OnTick;
        }

        void OnDestroy()
        {
            if (runner != null) runner.Ticked -= OnTick;
        }

        void OnTick()
        {
            view.OnTick();
            foreach (var e in session.Match.Battle.Events)
            {
                if (e.Kind != BattleEventKind.Destroyed) continue;
                Sfx.Explosion();
                Juice.Shake(7f);
            }
        }

        void Update()
        {
            if (runner.Paused) return;

            var step = runner.Advance(Time.deltaTime);
            view.Advance(Time.deltaTime, runner.Alpha);
            timer.text = Loc.Tr("battle.timer", runner.SecondsLeft);

            if (step == BattleStep.Ended && session.Finished) PlayMatchEnd(session.Match.Outcome);
            else if (step == BattleStep.Done)
            {
                enabled = false;
                onDone();
            }
        }

        static void PlayMatchEnd(int outcome)
        {
            if (outcome > 0) Sfx.Win();
            else if (outcome < 0) Sfx.Lose();
            Juice.Shake(28f);
        }
    }
}
