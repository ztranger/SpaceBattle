using System;
using UnityEngine;
using UnityEngine.Events;
using SpaceBattle.Data;
using SpaceBattle.Core.Ships;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    internal static class HangarScreen
    {
        public static void Build(RectTransform host, ScreenLayout layout, GameContent content, ProfileService profiles,
            UnityAction startDuel, Action<int> openShip, UnityAction openCommanderPath, UnityAction openDaily, UnityAction openAchievements,
            UnityAction openSeason, UnityAction openSettings, UnityAction openRename, int focus, Action<int> select)
        {
            bool wide = layout == ScreenLayout.Landscape;
            float w = wide ? 852 : 984;
            var p = profiles.Profile;
            var style = p.shipArtStyle;
            bool bridge = style == ShipArtStyle.Realistic, toy = style == ShipArtStyle.Cartoon;
            float height = host.rect.height;
            float fleetOffset = wide ? layout.ExtraHeight(host) / 2 : 0;
            HangarBackdrop.Build(host, wide, style, fleetOffset);
            // Give the collection a quiet background even over the bright floor of the spaceport.
            var shade = new Color(0.01f, 0.035f, 0.09f, style == ShipArtStyle.Classic ? 0.94f : 0.68f);
            if (wide) UiFactory.Panel(host, 924, 0, 996, height, shade);
            else UiFactory.Panel(host, 0, 1110, 1080, height - 1110, shade);

            float header = wide ? 114 : 152;
            if (bridge) UiFactory.Panel(host, 0, 0, w + 96, header + 105, new Color(0.03f, 0.06f, 0.09f, 0.89f));
            UiFactory.Art(host, 48, 4, w - 524, header, MenuSprite.Wordmark);
            float balanceY = header / 2 - 32;
            Balance(host, w - 464, balanceY, MenuSprite.Trophy, p.trophies);
            Balance(host, w - 326, balanceY, MenuSprite.Credits, p.credits);
            Balance(host, w - 188, balanceY, MenuSprite.Cores, p.cores);
            UiFactory.SettingsButton(host, w - 50, balanceY, 98, 70, openSettings);

            float nameW = w - 500, textX = toy ? 112 : 48;
            UiFactory.Button(host, 48, header, nameW, 100, MenuSprite.Panel, openRename, out var self);
            Color accent = bridge ? (Color)new Color32(255, 142, 25, 255) : Theme.Sand;
            for (int i = 0; i < (toy ? 3 : 1); i++)
                UiFactory.Panel(self, (toy ? 46 : 22) + 19 * i, toy ? 33 : 18, 12, toy ? 34 : 64, accent)
                    .transform.localRotation = Quaternion.Euler(0, 0, -18);
            var title = UiFactory.Label(self, textX, 6, nameW - textX - 44, 50, Loc.Tr("hangar.title"), 44, Color.white, true);
            if (bridge) title.fontStyle = FontStyle.Italic;
            UiFactory.FitText(title, 32);
            UiFactory.FitText(UiFactory.Label(self, textX, 54, nameW - textX - 44, 38, p.name, 28, Theme.Mint, true), 12);
            UiFactory.Label(self, nameW - 42, 0, 24, 98, "›", 40, Theme.Mint, true, TextAnchor.MiddleCenter);
            Season(host, w - 424, header, 472, profiles, openSeason);

            var fleet = UiFactory.Node("Fleet", host, 0, fleetOffset, w + 96, layout.DesignSize().y);
            if (bridge) Bridge(fleet, wide, w, content, profiles, focus, select, openShip);
            else Formation(fleet, wide, w, content, profiles, toy, openShip);

            var daily = profiles.Daily;
            var achievements = profiles.Achievements;
            float tileW = (w - 24) / 3;
            float launchY = height - (wide ? 202 : 208);
            float nav = wide ? launchY - 192 : 1010;
            Tile(host, 48, nav, tileW, MenuSprite.Panel, MenuSprite.Commander, Loc.Tr("hangar.commander"),
                Loc.Tr("hangar.commander_note", profiles.CommanderLevel, profiles.CommanderBonusPercent), Theme.Mint, openCommanderPath);
            Tile(host, 60 + tileW, nav, tileW, daily.GiftReady ? MenuSprite.Active : MenuSprite.Panel, MenuSprite.Trophy, Loc.Tr("hangar.daily"),
                daily.GiftReady ? Loc.Tr("hangar.daily_gift") : Loc.Tr("hangar.daily_quests", daily.QuestsDone, daily.State.quests.Length), Theme.Sand, openDaily);
            Tile(host, 72 + 2 * tileW, nav, tileW, MenuSprite.Panel, MenuSprite.Achievements, Loc.Tr("hangar.achievements"),
                Loc.Tr("daily.progress", achievements.TiersPaid, achievements.TiersTotal), Theme.Mint, openAchievements);

            Collection(host, wide, wide ? height - 48 : launchY - 37, content, profiles, openShip);
            UiFactory.Button(host, 48, launchY, w, 162, MenuSprite.Launch, startDuel, out var launch);
            var label = UiFactory.Label(launch, bridge ? 0 : 110, -4, bridge ? w : w - 110, 162, Loc.Tr("hangar.start_duel"), 60, Theme.Ink, true, TextAnchor.MiddleCenter);
            if (bridge) UiFactory.Label(launch, w - 106, -8, 92, 162, "›", 98, Theme.Ink, true, TextAnchor.MiddleCenter);
            else UiFactory.Art(launch, (w - label.preferredWidth) / 2 - 64, 30, 96, 96, MenuSprite.Duel);
        }

        static void Formation(Transform host, bool wide, float w, GameContent content, ProfileService profiles, bool toy, Action<int> open)
        {
            var deck = profiles.Profile.deck;
            float row = wide ? 226 : 296;
            if (!toy)
            {
                UiFactory.Label(host, 48, row, w, 44, Loc.Tr("hangar.your_fleet"), 32, Theme.Mint, true, TextAnchor.MiddleCenter);
                float rule = (w - 264) / 2;
                UiFactory.Panel(host, 48, row + 22, rule, 2, Theme.Mint);
                UiFactory.Panel(host, 48 + w - rule, row + 22, rule, 2, Theme.Mint);
            }
            float slot = w / deck.Length;
            for (int i = 0; i < deck.Length; i++)
            {
                int id = deck[i];
                var def = content.Db.GetById(id);
                bool outer = i == 0 || i == deck.Length - 1;
                float cx = 48 + slot * (i + 0.5f);
                float baseline = toy ? (wide ? 534 : 822) : (wide ? 492 : 648);
                if (outer) baseline += toy ? (wide ? 36 : 52) : (wide ? 58 : 100);
                float size = slot - 6;
                var tint = toy ? Color.cyan : id % 2 == 0 ? Theme.Mint : new Color(0.29f, 0.68f, 1);
                MenuSkin.Glow(host, cx, baseline - 70, slot, 260, new Color(tint.r, tint.g, tint.b, 0.55f));
                if (toy)
                {
                    MenuSkin.Glow(host, cx, baseline + 12, slot, 78, Color.white, true);
                    MenuSkin.Glow(host, cx, baseline, 118, 166, Color.cyan);
                }
                else
                {
                    MenuSkin.Glow(host, cx, baseline - 8, 62, 166, tint);
                    MenuSkin.Glow(host, cx, baseline - 8, 26, 124, Color.white);
                }
                var ship = UiFactory.ShipIcon(host, cx - size / 2, baseline - size, size, size,
                    content.Looks[id], profiles.Mastery.Equipped(id, CosmeticSlot.Paint));
                UiFactory.MakeButton(ship, () => open(id));
                float plateW = slot - 14;
                var plate = UiFactory.Art(ship.transform, (size - plateW) / 2, size + 38, plateW, 58, MenuSprite.Panel);
                plate.raycastTarget = true;
                UiFactory.FitText(UiFactory.Label(plate.transform, 8, 0, plateW - 16, 56,
                    $"{ShipText.ShipName(def)} ×{def.SquadSize}", 30, Color.white, true, TextAnchor.MiddleCenter), 18);
            }
        }

        static void Bridge(Transform host, bool wide, float w, GameContent content, ProfileService profiles,
            int focus, Action<int> select, Action<int> open)
        {
            var p = profiles.Profile;
            int id = Array.IndexOf(p.deck, focus) >= 0 ? focus : p.deck[0];
            var def = content.Db.GetById(id);
            var stats = ShipStats.FromArchetype(def, p.levels[id], 0, content.Balance.perLevelPercent, 0);
            float y = wide ? 226 : 276, size = wide ? 262 : 470;
            float cy = y + size / 2;
            var ship = UiFactory.ShipIcon(host, 48 + (w - size) / 2, y, size, size, content.Looks[id], profiles.Mastery.Equipped(id, CosmeticSlot.Paint));
            UiFactory.MakeButton(ship, () => open(id));
            UiFactory.Panel(host, 48, cy - 64, 8, 128, new Color32(255, 137, 17, 255));
            UiFactory.FitText(UiFactory.Label(host, 76, cy - 68, 232, 76, ShipText.ShipName(def).ToUpperInvariant(), 54, Color.white, true), 24);
            UiFactory.FitText(UiFactory.Label(host, 76, cy + 10, 232, 46, ShipText.RoleName(def.Role), 28, Theme.Muted, true), 17);
            void Stat(float top, string key, int value)
            {
                float x = w - 186;
                UiFactory.Panel(host, x, top + 67, 234, 2, new Color(1, 1, 1, 0.36f));
                UiFactory.FitText(UiFactory.Label(host, x, top, 132, 66, Loc.Tr(key), 25, Theme.Muted, true), 18);
                UiFactory.Label(host, x + 134, top, 100, 66, value.ToString(), 38, Color.white, true, TextAnchor.MiddleRight);
            }
            Stat(cy - 112, "detail.hull", stats.Health);
            Stat(cy - 38, "detail.damage", stats.Damage);
            Stat(cy + 36, "detail.range", Mathf.RoundToInt(def.Range));

            float slot = (w + 12) / p.deck.Length, height = wide ? 168 : 218;
            for (int i = 0; i < p.deck.Length; i++)
            {
                int other = p.deck[i];
                var item = content.Db.GetById(other);
                bool selected = other == id;
                UiFactory.Button(host, 48 + slot * i, wide ? 494 : 766, slot - 12, height, selected ? MenuSprite.Active : MenuSprite.Panel,
                    () => { if (selected) open(other); else select(other); }, out var card);
                UiFactory.ShipIcon(card, 6, 8, slot - 24, height - 60, content.Looks[other], profiles.Mastery.Equipped(other, CosmeticSlot.Paint));
                UiFactory.FitText(UiFactory.Label(card, 8, height - 50, slot - 28, 42,
                    $"{ShipText.ShipName(item)} ×{item.SquadSize}", 28, selected ? Theme.Sand : Color.white, true, TextAnchor.MiddleCenter), 18);
            }
        }

        /// <summary>The league and the season it belongs to; during the weekend event, the event.</summary>
        static void Season(Transform host, float x, float y, float w, ProfileService profiles, UnityAction open)
        {
            var season = profiles.Season;
            bool on = profiles.Weekend.Active;
            UiFactory.Button(host, x, y, w, 100, on ? MenuSprite.Active : MenuSprite.Panel, open, out var chip);
            UiFactory.FitText(UiFactory.Label(chip, 20, 8, w - 40, 44, Loc.Tr("hangar.league", profiles.LeagueName), 32, Theme.Sand, true, TextAnchor.MiddleCenter), 18);
            string note = on ? Loc.Tr("hangar.weekend", WeekendText.Name(profiles.Weekend.Rule)) : Loc.Tr("hangar.season", season.State.number, season.Level);
            UiFactory.FitText(UiFactory.Label(chip, 20, 50, w - 40, 38, note, 26, Theme.Mint, true, TextAnchor.MiddleCenter), 16);
        }

        static void Tile(Transform host, float x, float y, float w, MenuSprite skin, MenuSprite icon, string title, string note, Color noteColor, UnityAction open)
        {
            UiFactory.Button(host, x, y, w, 156, skin, open, out var tile);
            UiFactory.Art(tile, (w - 74) / 2, 4, 74, 74, icon);
            UiFactory.FitText(UiFactory.Label(tile, 12, 72, w - 24, 42, title, 30, Color.white, true, TextAnchor.MiddleCenter), 18);
            UiFactory.FitText(UiFactory.Label(tile, 12, 112, w - 24, 32, note, 24, noteColor, true, TextAnchor.MiddleCenter), 16);
        }

        static void Balance(Transform host, float x, float y, MenuSprite icon, int value)
        {
            var chip = UiFactory.Art(host, x, y, 130, 70, MenuSprite.Panel).transform;
            UiFactory.Art(chip, 4, 8, 54, 54, icon);
            var amount = UiFactory.Label(chip, 58, 0, 64, 70, value.ToString(), 30, Theme.Sand, true, TextAnchor.MiddleCenter);
            amount.resizeTextForBestFit = true;
            amount.resizeTextMinSize = 14;
            amount.resizeTextMaxSize = 30;
        }

        static void Collection(Transform host, bool wide, float bottom, GameContent content, ProfileService profiles, Action<int> openShip)
        {
            float x = wide ? 948 : 48, y = wide ? 40 : 1190, w = wide ? 924 : 984;
            int unlockedCount = 0;
            foreach (var def in content.Db.Ships)
                if (profiles.IsUnlocked(def.Id)) unlockedCount++;

            UiFactory.Label(host, x, y, 560, 60, Loc.Tr("hangar.collection"), 50, Color.white, true);
            UiFactory.Label(host, x + w - 344, y + 6, 344, 54, Loc.Tr("hangar.unlocked", unlockedCount, content.Db.Count), 28, Theme.Mint, true, TextAnchor.MiddleRight);
            UiFactory.Label(host, x, y + 66, w, 36, Loc.Tr("hangar.collection_hint"), 26, Theme.Muted);

            int columns = wide ? 3 : 4;
            const float Gap = 14f;
            float cardW = (w - (columns - 1) * Gap) / columns, cardH = wide ? 207 : 238;
            int rows = (content.Db.Count + columns - 1) / columns;
            float viewport = bottom - (y + 120);
            // Fit the last row when the cards can still show a full icon and both captions.
            float fit = (viewport + Gap) / Mathf.Max(1, rows) - Gap;
            if (fit >= 200) cardH = Mathf.Min(fit, cardW + 24);
            var list = UiFactory.ScrollView("Collection", host, x, y + 120, w, viewport, rows * (cardH + Gap) - Gap);
            int n = 0;
            var p = profiles.Profile;
            foreach (var def in content.Db.Ships)
            {
                int id = def.Id;
                bool unlocked = profiles.IsUnlocked(id);
                bool inDeck = Array.IndexOf(p.deck, id) >= 0;
                var skin = inDeck ? MenuSprite.Active : MenuSprite.Panel;
                UiFactory.Button(list, n % columns * (cardW + Gap), n / columns * (cardH + Gap), cardW, cardH, skin, () => openShip(id), out var card);
                n++;

                float size = cardH - 88;
                var icon = UiFactory.ShipIcon(card, (cardW - size) / 2, 8, size, size, content.Looks[id], profiles.Mastery.Equipped(id, CosmeticSlot.Paint));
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

                UiFactory.FitText(UiFactory.Label(card, 8, cardH - 81, cardW - 16, 40, ShipText.ShipName(def), 30, unlocked ? Color.white : Theme.Muted, true, TextAnchor.MiddleCenter), 18);
                string status = unlocked
                    ? Loc.Tr(inDeck ? "ship.in_deck" : "ship.reserve", p.levels[id])
                    : Loc.Tr("ship.locked", def.UnlockTrophies);
                UiFactory.FitText(UiFactory.Label(card, 8, cardH - 42, cardW - 16, 30, status, 22, inDeck ? Theme.Mint : unlocked ? Theme.Sand : Theme.Muted, false, TextAnchor.MiddleCenter), 15);
            }
        }
    }
}
