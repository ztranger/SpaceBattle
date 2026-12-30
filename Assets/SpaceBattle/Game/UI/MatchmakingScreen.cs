using System;
using UnityEngine;
using UnityEngine.UI;
using SpaceBattle.Data;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Between the menu and the duel: the search for a rival, then who it is.</summary>
    internal sealed class MatchmakingScreen : MonoBehaviour
    {
        Matchmaking search;
        Text title, clock, rival;
        GameObject cancelButton;
        bool found;
        Action done;

        /// <param name="where">The league or the event the duel belongs to.</param>
        /// <param name="done">Called once the search is over; it may have ended without a rival.</param>
        public static void Build(RectTransform host, ScreenLayout layout, GameContent content, ProfileService profiles,
            Matchmaking search, string where, Action cancel, Action done)
        {
            // Portrait: one column. Landscape: the radar on the left, the rest on the right.
            bool wide = layout == ScreenLayout.Landscape;
            float extra = layout.ExtraHeight(host) / 2;
            float w = wide ? 852 : 984, x = wide ? 1020 : 48;
            float size = wide ? 800 : 780;
            float radarX = wide ? 110 : 150, radarY = extra + (wide ? 140 : 430);
            float titleY = extra + (wide ? 210 : 150), versusY = extra + (wide ? 500 : 1310);

            var radar = Radar.Build(host, radarX, radarY, size, search);
            int ship = profiles.Profile.deck[0];
            const float Icon = 190;
            UiFactory.ShipIcon(host, radarX + (size - Icon) / 2, radarY + (size - Icon) / 2, Icon, Icon,
                content.Looks[ship], profiles.Mastery.Equipped(ship, CosmeticSlot.Paint));

            var screen = radar.gameObject.AddComponent<MatchmakingScreen>();
            screen.title = UiFactory.Label(host, x, titleY, w, 90, "", 64, Color.white, true, TextAnchor.MiddleCenter);
            UiFactory.FitText(UiFactory.Label(host, x, titleY + 94, w, 50, where, 34, Theme.Muted, true, TextAnchor.MiddleCenter), 22);
            screen.clock = UiFactory.Label(host, x, titleY + 150, w, 60, "", 44, Theme.Mint, true, TextAnchor.MiddleCenter);

            const float Middle = 150, Height = 150;
            float side = (w - Middle) / 2;
            var own = Name(host, x, versusY, side, Height, MenuSprite.Active, Theme.Mint);
            own.text = profiles.Profile.name;
            UiFactory.FitText(own, 24);
            UiFactory.Art(host, x + side + 20, versusY + 20, Middle - 40, Height - 40, MenuSprite.Duel);
            screen.rival = Name(host, x + side + Middle, versusY, side, Height, MenuSprite.Panel, Theme.Sand);

            float cancelW = 480;
            var button = UiFactory.TextButton(host, x + (w - cancelW) / 2, host.rect.height - (wide ? 230 : 200) - (wide ? extra : 0), cancelW, 112,
                MenuSprite.Panel, Loc.Tr("search.cancel"), 38, Color.white, () => cancel());

            screen.cancelButton = button.gameObject;
            screen.search = search;
            screen.done = done;
            screen.found = search.Session != null;
            screen.Refresh();
        }

        static Text Name(Transform host, float x, float y, float w, float h, MenuSprite art, Color color)
            => UiFactory.Label(UiFactory.Art(host, x, y, w, h, art).transform, 20, 0, w - 40, h, "", 46, color, true, TextAnchor.MiddleCenter);

        void Update()
        {
            search.Advance(Time.deltaTime);
            if (search.Done)
            {
                done();
                return;
            }
            if (!found && search.Session != null)
            {
                found = true;
                Sfx.Found();
                Haptics.Light();
            }
            Refresh();
        }

        void Refresh()
        {
            title.text = Loc.Tr(found ? "search.found" : "search.title");
            title.color = found ? Theme.Mint : Color.white;
            int seconds = (int)search.Elapsed;
            clock.text = found ? "" : $"{seconds / 60}:{seconds % 60:00}";
            string name = found ? search.Session.RivalName : "?";
            if (rival.text != name)
            {
                rival.text = name;
                UiFactory.FitText(rival, 24);
            }
            cancelButton.SetActive(!found); // the duel is on
        }
    }
}
