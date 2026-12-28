using System;
using UnityEngine;
using UnityEngine.Events;
using SpaceBattle.Data;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    internal static class HangarScreen
    {
        public static void Build(RectTransform host, ScreenLayout layout, GameContent content, ProfileService profiles,
            UnityAction startDuel, Action<int> openShip, UnityAction openCommanderPath, UnityAction openDaily, UnityAction openAchievements,
            UnityAction openSeason, UnityAction openSettings)
        {
            bool wide = layout == ScreenLayout.Landscape;
            float w = wide ? 852 : 984;
            var p = profiles.Profile;

            UiFactory.Art(host, 48, 14, w - 450, 144, MenuSprite.Wordmark);
            Balance(host, w - 384, MenuSprite.Trophy, p.trophies);
            Balance(host, w - 218, MenuSprite.Credits, p.credits);
            UiFactory.SettingsButton(host, w - 50, 54, 98, 70, openSettings);

            UiFactory.Label(host, 48, 150, 440, 88, Loc.Tr("hangar.title"), 70, Color.white, true);
            Season(host, w - 384, 432, profiles, openSeason);

            var daily = profiles.Daily;
            var achievements = profiles.Achievements;
            float tileW = (w - 24) / 3;
            Tile(host, 48, tileW, MenuSprite.Panel, MenuSprite.Commander, Loc.Tr("hangar.commander"),
                Loc.Tr("hangar.commander_note", profiles.CommanderLevel, profiles.CommanderBonusPercent), Theme.Mint, openCommanderPath);
            Tile(host, 60 + tileW, tileW, daily.GiftReady ? MenuSprite.Active : MenuSprite.Panel, MenuSprite.Trophy, Loc.Tr("hangar.daily"),
                daily.GiftReady ? Loc.Tr("hangar.daily_gift") : Loc.Tr("hangar.daily_quests", daily.QuestsDone, daily.State.quests.Length), Theme.Sand, openDaily);
            Tile(host, 72 + 2 * tileW, tileW, MenuSprite.Panel, MenuSprite.Duel, Loc.Tr("hangar.achievements"),
                Loc.Tr("daily.progress", achievements.TiersPaid, achievements.TiersTotal), Theme.Mint, openAchievements);

            UiFactory.Label(host, 48, 414, w, 46, Loc.Tr("hangar.your_fleet"), 30, Theme.Mint, true, TextAnchor.MiddleCenter);
            float slotW = w / p.deck.Length;
            for (int i = 0; i < p.deck.Length; i++)
            {
                int id = p.deck[i];
                var def = content.Db.GetById(id);
                float x = 48 + slotW * i;
                float y = (wide ? 494 : 460) + (i == 0 || i == p.deck.Length - 1 ? 84 : 0);
                float size = slotW - 8;
                var ship = UiFactory.ShipIcon(host, x + 4, y, size, size, def.Look, profiles.Mastery.Equipped(id, CosmeticSlot.Paint));
                UiFactory.MakeButton(ship, () => openShip(id));
                var plate = UiFactory.Art(ship.transform, 2, size + 8, slotW - 12, 56, MenuSprite.Panel);
                plate.raycastTarget = true;
                UiFactory.Label(plate.transform, 0, 0, slotW - 12, 56, $"{ShipText.ShipName(def)} ×{def.SquadSize}", 24, Color.white, true, TextAnchor.MiddleCenter);
            }

            Collection(host, wide, content, profiles, openShip);

            UiFactory.Button(host, 48, wide ? 880 : 1720, w, 154, MenuSprite.Launch, startDuel, out var launch);
            UiFactory.Art(launch, w / 2 - 246, 30, 88, 88, MenuSprite.Duel);
            UiFactory.Label(launch, 100, -4, w - 100, 154, Loc.Tr("hangar.start_duel"), 52, Theme.Ink, true, TextAnchor.MiddleCenter);
        }

        /// <summary>The league and the season it belongs to; during the weekend event, the event.</summary>
        static void Season(Transform host, float x, float w, ProfileService profiles, UnityAction open)
        {
            var season = profiles.Season;
            bool on = profiles.Weekend.Active;
            UiFactory.Button(host, x, 146, w, 100, on ? MenuSprite.Active : MenuSprite.Panel, open, out var chip);
            UiFactory.FitText(UiFactory.Label(chip, 20, 8, w - 40, 44, Loc.Tr("hangar.league", profiles.LeagueName), 32, Theme.Sand, true, TextAnchor.MiddleCenter), 18);
            string note = on ? Loc.Tr("hangar.weekend", WeekendText.Name(profiles.Weekend.Rule)) : Loc.Tr("hangar.season", season.State.number, season.Level);
            UiFactory.FitText(UiFactory.Label(chip, 20, 50, w - 40, 38, note, 26, Theme.Mint, true, TextAnchor.MiddleCenter), 16);
        }

        static void Tile(Transform host, float x, float w, MenuSprite skin, MenuSprite icon, string title, string note, Color noteColor, UnityAction open)
        {
            UiFactory.Button(host, x, 262, w, 114, skin, open, out var tile);
            float size = Mathf.Min(80, w * 0.24f), x0 = size + 16;
            UiFactory.Art(tile, 10, (114 - size) / 2, size, size, icon);
            UiFactory.FitText(UiFactory.Label(tile, x0, 14, w - x0 - 12, 46, title, 30, Color.white, true), 16);
            UiFactory.FitText(UiFactory.Label(tile, x0, 58, w - x0 - 12, 40, note, 26, noteColor, true), 14);
        }

        static void Balance(Transform host, float x, MenuSprite icon, int value)
        {
            var chip = UiFactory.Art(host, x, 54, 154, 70, MenuSprite.Panel).transform;
            UiFactory.Art(chip, 2, 4, 62, 62, icon);
            var amount = UiFactory.Label(chip, 64, 0, 78, 70, value.ToString(), 30, Theme.Sand, true, TextAnchor.MiddleCenter);
            amount.resizeTextForBestFit = true;
            amount.resizeTextMinSize = 14;
            amount.resizeTextMaxSize = 30;
        }

        static void Collection(Transform host, bool wide, GameContent content, ProfileService profiles, Action<int> openShip)
        {
            float x = wide ? 948 : 48, y = wide ? 40 : 884, w = wide ? 924 : 984;
            int unlockedCount = 0;
            foreach (var def in content.Db.Ships)
                if (profiles.IsUnlocked(def.Id)) unlockedCount++;

            UiFactory.Label(host, x, y, 560, 60, Loc.Tr("hangar.collection"), 50, Color.white, true);
            UiFactory.Label(host, x + w - 344, y + 6, 344, 54, Loc.Tr("hangar.unlocked", unlockedCount, content.Db.Count), 28, Theme.Mint, true, TextAnchor.MiddleRight);
            UiFactory.Label(host, x, y + 66, w, 36, Loc.Tr("hangar.collection_hint"), 26, Theme.Muted);

            const int Columns = 3;
            const float Gap = 14f;
            float cardW = (w - 2 * Gap) / Columns, cardH = wide ? 207 : 270;
            int rows = (content.Db.Count + Columns - 1) / Columns;
            var list = UiFactory.ScrollView("Collection", host, x, y + 120, w, wide ? 872 : 690, rows * (cardH + Gap) - Gap);
            int n = 0;
            var p = profiles.Profile;
            foreach (var def in content.Db.Ships)
            {
                int id = def.Id;
                bool unlocked = profiles.IsUnlocked(id);
                bool inDeck = Array.IndexOf(p.deck, id) >= 0;
                var skin = inDeck ? MenuSprite.Active : MenuSprite.Panel;
                UiFactory.Button(list, n % Columns * (cardW + Gap), n / Columns * (cardH + Gap), cardW, cardH, skin, () => openShip(id), out var card);
                n++;

                float size = cardH - 88;
                var icon = UiFactory.ShipIcon(card, (cardW - size) / 2, 8, size, size, def.Look, profiles.Mastery.Equipped(id, CosmeticSlot.Paint));
                if (!unlocked)
                {
                    icon.color = new Color(0.60f, 0.67f, 0.84f);
                    UiFactory.Art(card, cardW - 62, 16, 44, 44, MenuSprite.Lock);
                }
                else if (p.levels[id] < content.Balance.maxShipLevel && p.credits >= profiles.UpgradeCost(id))
                    UiFactory.Art(card, cardW - 62, 16, 44, 44, MenuSprite.Upgrade);

                int mastery = profiles.Mastery.Level(id);
                if (mastery > 1)
                {
                    UiFactory.Art(card, 14, 12, 52, 52, MenuSprite.Commander);
                    UiFactory.Label(card, 14, 62, 52, 30, mastery.ToString(), 24, Theme.Sand, true, TextAnchor.MiddleCenter);
                }

                UiFactory.Label(card, 8, cardH - 81, cardW - 16, 40, ShipText.ShipName(def), wide ? 30 : 34, unlocked ? Color.white : Theme.Muted, true, TextAnchor.MiddleCenter);
                string status = unlocked
                    ? Loc.Tr(inDeck ? "ship.in_deck" : "ship.reserve", p.levels[id])
                    : Loc.Tr("ship.locked", def.UnlockTrophies);
                UiFactory.Label(card, 8, cardH - 42, cardW - 16, 30, status, wide ? 22 : 24, inDeck ? Theme.Mint : unlocked ? Theme.Sand : Theme.Muted, false, TextAnchor.MiddleCenter);
            }
        }
    }
}
