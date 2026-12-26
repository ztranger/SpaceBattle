using UnityEngine;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Battle phase: the live auto-battle fills the screen; AppRoot ticks it.</summary>
    internal static class BattleScreen
    {
        public static void Build(AppRoot app, RectTransform host)
        {
            var m = app.Match;
            int lives = app.Cfg.StartingLives;

            UiFactory.Label(host, 44, 36, 620, 34, Loc.Tr("battle.tag", m.Round), 28, Theme.Mint, true);
            UiFactory.Label(host, 560, 36, 460, 34, Loc.Tr("battle.arena", League.Name(app.Profiles.Profile.trophies)), 24, Theme.Muted, true, TextAnchor.MiddleRight);
            UiFactory.Label(host, 48, 78, 992, 40, Loc.Tr("lives", m.PlayerLives, lives, m.RivalLives, lives), 30, Theme.Muted);

            UiFactory.Panel(host, 36, 150, 1008, 1480, Theme.Ink);
            var view = UiFactory.Graphic<BattleView>("Battle", host, 36, 150, 1008, 1480);
            view.Battle = m.Battle;
            app.ActiveBattle = view;

            UiFactory.Label(host, 56, 166, 500, 36, Loc.Tr("battle.enemy"), 26, Theme.Sand, true);
            UiFactory.Label(host, 56, 1586, 500, 36, Loc.Tr("hangar.your_fleet"), 26, Theme.Mint, true);
            app.BattleTimer = UiFactory.Label(host, 540, 1586, 480, 40, Loc.Tr("battle.autobattle"), 30, Color.white, true, TextAnchor.MiddleRight);
        }
    }
}
