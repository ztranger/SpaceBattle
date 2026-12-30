using UnityEngine;
using UnityEngine.Events;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>What the draft and the battle share, so that one turns into the other without a seam: the header and the field.</summary>
    internal static class Battlefield
    {
        /// <summary>All the height under the header, whatever the shape of the screen.</summary>
        public static Rect Area(RectTransform host, ScreenLayout layout)
        {
            float top = layout == ScreenLayout.Landscape ? 84 : 150;
            return new Rect(36, top, host.rect.width - 72, host.rect.height - top - 36);
        }

        /// <summary>How much of the field's bottom the fleets leave to the offer cards. In landscape only the last row could get under them.</summary>
        public static float HandRoom(bool wide) => wide ? 96f : 278f;

        /// <param name="arrival">The fleets to show and their way to the field.</param>
        public static BattleView Build(RectTransform host, ScreenLayout layout, string tag, MatchSession session, GameContent content,
            FleetArrival arrival, Arena arena, string arenaName, UnityAction openSettings)
        {
            // Portrait: the enemy is at the top. Landscape: on the right.
            bool wide = layout == ScreenLayout.Landscape;
            float right = wide ? 1872 : 1020; // right edge of the right-aligned texts
            var m = session.Match;
            int lives = session.Config.StartingLives;

            UiFactory.Label(host, 44, 36, 620, 34, tag, 28, Theme.Mint, true);
            UiFactory.SettingsButton(host, right - (wide ? 84 : 92), wide ? 4 : 36, wide ? 84 : 92, wide ? 64 : 76, openSettings);
            UiFactory.Label(host, right - 570, 36, 460, 34, Loc.Tr("battle.arena", arenaName), 24, Theme.Muted, true, TextAnchor.MiddleRight);
            string livesText = Loc.Tr("lives", m.PlayerLives, lives, m.RivalLives, lives);
            if (wide) UiFactory.Label(host, 560, 32, 800, 40, livesText, 30, Theme.Muted, false, TextAnchor.MiddleCenter);
            else UiFactory.Label(host, 48, 78, 992, 40, livesText, 30, Theme.Muted);

            var field = Area(host, layout);
            UiFactory.Art(host, field.x - 12, field.y - 12, field.width + 24, field.height + 24, MenuSprite.Panel);
            UiFactory.Sky(host, field.x, field.y, field.width, field.height, arena);
            var view = UiFactory.Graphic<BattleView>("Battle", host, field.x, field.y, field.width, field.height);
            view.Show(arrival.Battle, content.Looks, wide, session.Skins, arrival);
            return view;
        }
    }
}
