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
        FleetArrival arrival;
        BattleView view;
        FleetLives lives;
        Text timer;
        Action onDone;

        /// <param name="arrival">The last drafted ships may still be on their way: the battle waits for them.</param>
        public static void Build(RectTransform host, ScreenLayout layout, MatchSession session, BattleRunner runner, GameContent content, FleetArrival arrival, Arena arena, string arenaName, UnityAction openSettings, UnityAction surrender, Action onDone)
        {
            var (view, lives) = Battlefield.Build(host, layout, Loc.Tr("battle.tag", session.Match.Round), session, content, arrival, arena, arenaName, openSettings);

            bool wide = layout == ScreenLayout.Landscape;
            var field = Battlefield.Area(host, layout);
            float right = wide ? 1872 : 1020, bottom = field.yMax - 44;
            UiFactory.Label(host, wide ? right - 520 : 56, field.y + 16, 500, 36, Loc.Tr("battle.enemy"), 26, Theme.Sand, true, wide ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
            UiFactory.Label(host, 56, wide ? field.y + 16 : bottom, 500, 36, Loc.Tr("hangar.your_fleet"), 26, Theme.Mint, true);
            var timer = UiFactory.Label(host, wide ? 720 : right - 480, bottom, 480, 40, Loc.Tr("battle.autobattle"), 30, Color.white, true, wide ? TextAnchor.MiddleCenter : TextAnchor.MiddleRight);

            // In the corner that the texts leave free, away from the gear.
            const float ButtonW = 230, ButtonH = 76;
            UiFactory.TextButton(host, field.xMax - ButtonW - 16, wide ? field.yMax - ButtonH - 16 : field.y + 16, ButtonW, ButtonH,
                MenuSprite.Panel, Loc.Tr("battle.surrender"), 26, Theme.Muted, surrender);

            // The lost heart grows out of the header over the battlefield.
            lives.transform.SetAsLastSibling();
            var screen = view.gameObject.AddComponent<BattleScreen>();
            screen.session = session;
            screen.runner = runner;
            screen.arrival = arrival;
            screen.view = view;
            screen.lives = lives;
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
            if (!arrival.Done)
            {
                arrival.Advance(Time.deltaTime);
                view.Advance(Time.deltaTime, 1f);
                return;
            }
            if (runner.Paused) return;

            var step = runner.Advance(Time.deltaTime);
            view.Advance(Time.deltaTime, runner.Alpha);
            timer.text = Loc.Tr("battle.timer", runner.SecondsLeft);

            if (step == BattleStep.Ended || step == BattleStep.Settling)
            {
                lives.ShowLoss(runner.SettleProgress);
                if (step == BattleStep.Ended && session.Finished) PlayMatchEnd(session.Match.Outcome);
            }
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
