using System;
using UnityEngine;
using UnityEngine.Events;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Language, sound and everything else the player can switch off.</summary>
    internal static class SettingsScreen
    {
        static readonly (string code, string name)[] Languages = { ("ru", "Русский"), ("en", "English") };
        static readonly (ShipArtStyle style, string key)[] Styles =
        {
            (ShipArtStyle.Classic, "settings.classic"),
            (ShipArtStyle.Cartoon, "settings.cartoon"),
            (ShipArtStyle.Realistic, "settings.realistic")
        };

        /// <param name="toggleReminders">Null where the device cannot remind.</param>
        /// <param name="replayTips">Null in a match: the tips start from the hangar.</param>
        public static void Build(RectTransform host, ScreenLayout layout, GameContent content, ProfileService profiles,
            Action<string> setLanguage, Action<ShipArtStyle> setStyle, Action<GameOption> toggle,
            UnityAction toggleReminders, UnityAction replayTips, UnityAction back)
        {
            // Portrait: one column. Landscape: two.
            bool wide = layout == ScreenLayout.Landscape;
            float w = wide ? 900 : 984, top = wide ? 170 : 270, gap = 20;
            int columns = wide ? 2 : 1, count = 0;
            bool vibration = Haptics.Supported, frameRate = Options.FrameRateSupported;
            int options = 5 + (vibration ? 1 : 0) + (frameRate ? 1 : 0) + (toggleReminders != null ? 1 : 0);
            int rows = (options + columns - 1) / columns;
            float h = (wide ? 140 : 136) + layout.ExtraHeight(host) / rows;

            UiFactory.TextButton(host, 40, 40, 230, 82, MenuSprite.Panel, Loc.Tr("common.back"), 30, Color.white, back);
            UiFactory.Label(host, wide ? 310 : 48, wide ? 36 : 140, 800, 90, Loc.Tr("settings.title"), wide ? 60 : 68, Color.white, true);

            Vector2 Next()
            {
                var place = new Vector2(48 + count % columns * (w + 24), top + count / columns * (h + gap));
                count++;
                return place;
            }

            void Switch(string key, bool on, UnityAction change)
            {
                var at = Next();
                UiFactory.Button(host, at.x, at.y, w, h, MenuSprite.Panel, change, out var row);
                Texts(row, w - 260, h, Loc.Tr(key), Loc.Tr(key + ".note"));
                var state = UiFactory.Art(row, w - 208, (h - 76) / 2, 180, 76, on ? MenuSprite.Active : MenuSprite.Panel).transform;
                UiFactory.Label(state, 0, 0, 180, 76, Loc.Tr(on ? "settings.on" : "settings.off"), 30, on ? Theme.Mint : Theme.Muted, true, TextAnchor.MiddleCenter);
            }

            void Option(string key, GameOption option) => Switch(key, profiles.IsOn(option), () => toggle(option));

            var first = Next();
            var language = UiFactory.Art(host, first.x, first.y, w, h, MenuSprite.Panel).transform;
            Texts(language, w - 500, h, Loc.Tr("settings.language"), null);
            for (int i = 0; i < Languages.Length; i++)
            {
                string code = Languages[i].code;
                bool on = profiles.Language == code;
                UiFactory.TextButton(language, w - 28 - (Languages.Length - i) * 220 + 12, (h - 84) / 2, 208, 84, on ? MenuSprite.Active : MenuSprite.Panel,
                    Languages[i].name, 30, on ? Theme.Mint : Theme.Muted, () => setLanguage(code));
            }

            var art = Next();
            var styles = UiFactory.Art(host, art.x, art.y, w, h, MenuSprite.Panel).transform;
            Texts(styles, w - 650, h, Loc.Tr("settings.ship_art"), Loc.Tr("settings.theme"));
            var sample = content.Db.GetById(3) ?? content.Db.Ships[0]; // Lance, shown in all three styles
            for (int i = 0; i < Styles.Length; i++)
            {
                var (style, key) = Styles[i];
                bool selected = profiles.Profile.shipArtStyle == style;
                UiFactory.Button(styles, w - 28 - (Styles.Length - i) * 196 + 10, (h - 112) / 2, 186, 112,
                    selected ? MenuSprite.Active : MenuSprite.Panel, () => setStyle(style), out var tile);
                UiFactory.ShipIcon(tile, 67, 6, 52, 52, GameContent.LookFor(sample, style));
                UiFactory.FitText(UiFactory.Label(tile, 12, 56, 162, 26, Loc.Tr(key + ".theme"), 24,
                    selected ? Theme.Mint : Color.white, true, TextAnchor.MiddleCenter), 19);
                UiFactory.FitText(UiFactory.Label(tile, 12, 81, 162, 22, Loc.Tr(key), 19,
                    Theme.Muted, false, TextAnchor.MiddleCenter), 16);
            }

            Option("settings.sound", GameOption.Sound);
            Option("settings.music", GameOption.Music);
            if (vibration) Option("settings.vibration", GameOption.Vibration);
            Option("settings.shake", GameOption.Shake);
            if (frameRate) Switch("settings.saver", !profiles.IsOn(GameOption.Smooth), () => toggle(GameOption.Smooth));
            if (toggleReminders != null) Switch("settings.reminders", profiles.Reminders.On, toggleReminders);

            float full = columns * (w + 24) - 24, bottom = top + rows * (h + gap) + 20;
            if (replayTips != null)
                UiFactory.TextButton(host, 48 + (full - 640) / 2, bottom, 640, 100, MenuSprite.Panel, Loc.Tr("settings.tips"), 32, Color.white, replayTips);
            UiFactory.Label(host, 48, host.rect.height - 90, full, 40, Loc.Tr("settings.version", Application.version), 24, Theme.Muted, false, TextAnchor.MiddleCenter);
        }

        static void Texts(Transform row, float w, float h, string title, string note)
        {
            float y = note == null ? (h - 50) / 2 : h / 2 - 48;
            UiFactory.FitText(UiFactory.Label(row, 32, y, w, 50, title, 36, Color.white, true), 24);
            if (note != null) UiFactory.FitText(UiFactory.Label(row, 32, y + 52, w, 40, note, 26, Theme.Muted), 18);
        }
    }
}
