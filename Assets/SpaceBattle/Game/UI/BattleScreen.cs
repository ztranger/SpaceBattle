using System;
using UnityEngine;
using UnityEngine.Events;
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

        public static void Build(RectTransform host, ScreenLayout layout, MatchSession session, BattleRunner runner, GameContent content, Arena arena, string arenaName, UnityAction openSettings, Action onDone)
        {
            var m = session.Match;
            int lives = session.Config.StartingLives;

            // Portrait: the enemy is at the top. Landscape: on the right.
            bool wide = layout == ScreenLayout.Landscape;
            float right = wide ? 1872 : 1020; // right edge of the right-aligned texts
            float fieldTop = wide ? 84 : 150;
            var field = new Rect(36, fieldTop, host.rect.width - 72, host.rect.height - fieldTop - 36);

            UiFactory.Label(host, 44, 36, 620, 34, Loc.Tr("battle.tag", m.Round), 28, Theme.Mint, true);
            UiFactory.SettingsButton(host, right - (wide ? 84 : 92), wide ? 4 : 36, wide ? 84 : 92, wide ? 64 : 76, openSettings);
            UiFactory.Label(host, right - 570, 36, 460, 34, Loc.Tr("battle.arena", arenaName), 24, Theme.Muted, true, TextAnchor.MiddleRight);
            string livesText = Loc.Tr("lives", m.PlayerLives, lives, m.RivalLives, lives);
            if (wide) UiFactory.Label(host, 560, 32, 800, 40, livesText, 30, Theme.Muted, false, TextAnchor.MiddleCenter);
            else UiFactory.Label(host, 48, 78, 992, 40, livesText, 30, Theme.Muted);

            UiFactory.Art(host, field.x - 12, field.y - 12, field.width + 24, field.height + 24, MenuSprite.Panel);
            UiFactory.Sky(host, field.x, field.y, field.width, field.height, arena);
            var view = UiFactory.Graphic<BattleView>("Battle", host, field.x, field.y, field.width, field.height);
            view.Show(m.Battle, content.Looks, wide, session.Skins);

            float bottom = field.yMax - 44;
            UiFactory.Label(host, wide ? right - 520 : 56, field.y + 16, 500, 36, Loc.Tr("battle.enemy"), 26, Theme.Sand, true, wide ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
            UiFactory.Label(host, 56, wide ? field.y + 16 : bottom, 500, 36, Loc.Tr("hangar.your_fleet"), 26, Theme.Mint, true);
            var timer = UiFactory.Label(host, wide ? 720 : right - 480, bottom, 480, 40, Loc.Tr("battle.autobattle"), 30, Color.white, true, wide ? TextAnchor.MiddleCenter : TextAnchor.MiddleRight);

            var screen = view.gameObject.AddComponent<BattleScreen>();
            screen.session = session;
            screen.runner = runner;
            screen.view = view;
            screen.timer = timer;
            screen.onDone = onDone;
            runner.Ticked += screen.OnTick;
        }

        // Not OnDestroy: a redrawn screen must stop listening before the new one starts.
        void OnDisable()
        {
            if (runner != null) runner.Ticked -= OnTick;
        }

        void OnTick()
        {
            view.OnTick();
            foreach (var e in session.Match.Battle.Events)
            {
                if (e.Kind == BattleEventKind.Shot) Sfx.Shot();
                else if (e.Kind == BattleEventKind.Destroyed)
                {
                    Sfx.Explosion();
                    Juice.Shake(7f);
                    Haptics.Light();
                }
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
            Haptics.Heavy();
        }
    }
}
