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

        /// <param name="toggleReminders">Null where the device cannot remind.</param>
        /// <param name="replayTips">Null in a match: the tips start from the hangar.</param>
        public static void Build(RectTransform host, ScreenLayout layout, ProfileService profiles,
            Action<string> setLanguage, Action<GameOption> toggle, UnityAction toggleReminders, UnityAction replayTips, UnityAction back)
        {
            // Portrait: one column. Landscape: two.
            bool wide = layout == ScreenLayout.Landscape;
            float w = wide ? 900 : 984, h = wide ? 140 : 136, top = wide ? 170 : 270, gap = 20;
            int columns = wide ? 2 : 1, count = 0;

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

            Option("settings.sound", GameOption.Sound);
            Option("settings.music", GameOption.Music);
            if (Haptics.Supported) Option("settings.vibration", GameOption.Vibration);
            Option("settings.shake", GameOption.Shake);
            if (Options.FrameRateSupported) Switch("settings.saver", !profiles.IsOn(GameOption.Smooth), () => toggle(GameOption.Smooth));
            if (toggleReminders != null) Switch("settings.reminders", profiles.Reminders.On, toggleReminders);

            float full = columns * (w + 24) - 24, bottom = top + (count + columns - 1) / columns * (h + gap) + 20;
            if (replayTips != null)
                UiFactory.TextButton(host, 48 + (full - 640) / 2, bottom, 640, 100, MenuSprite.Panel, Loc.Tr("settings.tips"), 32, Color.white, replayTips);
            UiFactory.Label(host, 48, layout.DesignSize().y - 90, full, 40, Loc.Tr("settings.version", Application.version), 24, Theme.Muted, false, TextAnchor.MiddleCenter);
        }

        static void Texts(Transform row, float w, float h, string title, string note)
        {
            float y = note == null ? (h - 50) / 2 : h / 2 - 48;
            UiFactory.FitText(UiFactory.Label(row, 32, y, w, 50, title, 36, Color.white, true), 24);
            if (note != null) UiFactory.FitText(UiFactory.Label(row, 32, y + 52, w, 40, note, 26, Theme.Muted), 18);
        }
    }
}
