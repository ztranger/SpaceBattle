using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using SpaceBattle.Core.Model;
using SpaceBattle.Data;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Today's quests and the chest they unlock, with direct actions for the gift and duel.</summary>
    internal static class DailyScreen
    {
        const TextAnchor Center = TextAnchor.MiddleCenter;

        public static void Build(RectTransform host, ScreenLayout layout, GameContent content, ProfileService profiles,
            UnityAction calendar, UnityAction challenge, UnityAction claimGift, UnityAction startDuel, UnityAction back)
        {
            Header(host, "daily.title", profiles, back);
            var daily = profiles.Daily;
            bool wide = layout == ScreenLayout.Landscape;
            float top = (wide ? 130 : 156) + layout.ExtraHeight(host) * (wide ? .5f : .32f);
            var hero = UiFactory.Node("Daily", host, wide ? 20 : 60, top, 960, 820);
            Chest(hero, daily);

            const float height = 844;
            float w = wide ? 858 : 964;
            float y = (host.rect.height + (wide ? 112 : top + 804) - height) / 2;
            var menu = UiFactory.Node("Today", host, wide ? 994 : 58, y, w, height);
            Quests(menu, content, profiles);

            if (daily.GiftDays > 0)
            {
                var gift = daily.Gift(daily.GiftDay);
                string note = gift.Cores > 0 ? DailyText.Reward(gift) : Loc.Tr("daily.day", daily.GiftDay + 1) + "  ·  " + DailyText.Reward(gift);
                Activity(menu, 482, MenuSprite.Credits, "daily.gift", daily.GiftReady ? note : Loc.Tr("daily.gift_tomorrow"), calendar, daily.GiftReady);
                if (daily.GiftReady)
                    UiFactory.TextButton(menu, w - 340, 515, 314, 106, MenuSprite.Confirm, Loc.Tr("daily.take"), 34, Theme.Ink, claimGift);
            }

            bool canPlay = daily.DuelAttemptsLeft > 0;
            string attempts = canPlay ? Loc.Tr("daily.duel_attempts", daily.DuelAttemptsLeft, content.Balance.dailyDuelAttempts)
                : Loc.Tr("daily.duel_over");
            Activity(menu, 672, MenuSprite.Duel, "daily.duel", attempts, challenge, canPlay);
            if (canPlay)
                UiFactory.TextButton(menu, w - 340, 705, 314, 106, MenuSprite.Launch, Loc.Tr("daily.duel_start"), 34, Theme.Ink, startDuel);
        }

        static void Header(RectTransform host, string key, ProfileService profiles, UnityAction back)
        {
            float w = host.rect.width;
            UiFactory.TextButton(host, 40, 40, 230, 82, MenuSprite.Panel, Loc.Tr("common.back"), 30, Color.white, back);
            UiFactory.FitText(UiFactory.Label(host, 288, 34, w - 576, 94, Loc.Tr(key), 54, Color.white, true, Center), 32);
            UiFactory.Art(host, w - 116, 46, 70, 70, MenuSprite.Cores);
            UiFactory.FitText(UiFactory.Label(host, w - 274, 40, 150, 82, AchievementText.Number(profiles.Profile.cores),
                38, Theme.Sand, true, TextAnchor.MiddleRight), 21);
        }

        static void Chest(RectTransform hero, DailyService daily)
        {
            int done = daily.QuestsDone, count = daily.State.quests.Length;
            bool open = done == count;
            MenuSkin.Glow(hero, 480, 242, 960, 580, open ? new Color(1f, .52f, .04f, .65f) : new Color(.06f, .48f, 1f, .64f));
            var lights = UiFactory.Graphic<ResultLights>("Sparks", hero, 0, 76, 960, 350);
            lights.material = ShipMaterials.Glow;
            lights.color = Theme.Sand;
            var chest = UiFactory.Graphic<RawImage>("Chest", hero, 236, open ? 0 : -40, 488, 488);
            chest.texture = Resources.Load<Texture2D>("Menu/DailyChests");
            chest.uvRect = new Rect(open ? .5f : 0f, 0, .5f, 1);

            UiFactory.Label(hero, 68, 476, 620, 104, Loc.Tr("daily.quests"), 72, Theme.Sand, true);
            UiFactory.Label(hero, 682, 476, 210, 104, Loc.Tr("daily.progress", done, count), 58, Color.white, true, TextAnchor.MiddleRight);
            float segment = 840f / Mathf.Max(count, 1);
            for (int i = 0; i < count; i++)
                UiFactory.Panel(hero, 68 + i * segment, 596, segment - 16, 22, i < done ? Theme.Mint : Theme.Raised);

            UiFactory.FitText(UiFactory.Label(hero, 68, 650, 478, 78, Loc.Tr(open ? "daily.chest_open" : "daily.chest"),
                38, open ? Theme.Mint : Color.white, true), 26);
            Currency(hero, 556, 652, MenuSprite.Credits, daily.Chest.Credits);
            Currency(hero, 756, 652, MenuSprite.Cores, daily.Chest.Cores);
            UiFactory.Label(hero, 68, 750, 824, 54, Loc.Tr("daily.refresh"), 31, Theme.Muted, false, Center);
        }

        static void Currency(Transform host, float x, float y, MenuSprite icon, int amount)
        {
            UiFactory.Art(host, x, y, 72, 72, icon);
            UiFactory.Label(host, x + 76, y, 114, 72, $"+{amount}", 42, Theme.Sand, true);
        }

        static void Quests(RectTransform menu, GameContent content, ProfileService profiles)
        {
            var quests = profiles.Daily.State.quests;
            float w = menu.rect.width;
            var card = UiFactory.Art(menu, 0, 0, w, 458, MenuSprite.Panel).rectTransform;
            float step = 438f / Mathf.Max(1, quests.Length);
            for (int i = 0; i < quests.Length; i++)
            {
                var q = quests[i];
                float y = 10 + (i + .5f) * step;
                if (i > 0) UiFactory.Panel(card, 30, y - step / 2, w - 60, 2, Theme.Raised);
                QuestIcon(card, y, q, content, profiles);
                var color = q.Done ? Theme.Mint : Color.white;
                UiFactory.FitText(UiFactory.Label(card, 146, y - 58, w - 318, 64, DailyText.Quest(q), 34, color, true), 21);
                UiFactory.Bar(card, 146, y + 26, w - 318, 14, (float)q.progress / q.target);
                UiFactory.Label(card, w - 172, y - 58, 84, 64, $"+{content.Balance.questCredits}", 31, Theme.Sand, true, TextAnchor.MiddleRight);
                UiFactory.Art(card, w - 84, y - 56, 58, 58, MenuSprite.Credits);
                string progress = q.Done ? Loc.Tr("daily.done") : Loc.Tr("daily.progress", q.progress, q.target);
                UiFactory.Label(card, w - 174, y + 6, 140, 50, progress, 28, color, true, TextAnchor.MiddleRight);
            }
        }

        static void QuestIcon(RectTransform card, float y, DailyQuest quest, GameContent content, ProfileService profiles)
        {
            if (quest.kind == DailyQuestKind.WinWithRole)
            {
                foreach (var ship in content.Db.Ships)
                {
                    if ((int)ship.Role != quest.role || !profiles.IsUnlocked(ship.Id)) continue;
                    UiFactory.ShipIcon(card, 26, y - 50, 100, 100, content.Looks[ship.Id], profiles.Mastery.Equipped(ship.Id, CosmeticSlot.Paint));
                    return;
                }
            }
            var icon = quest.kind switch
            {
                DailyQuestKind.WinMatches => MenuSprite.Trophy,
                DailyQuestKind.WinRounds => MenuSprite.Range,
                DailyQuestKind.ComebackRounds => MenuSprite.Hull,
                DailyQuestKind.TakeUpgrades => MenuSprite.Upgrade,
                _ => MenuSprite.Duel
            };
            UiFactory.Art(card, 26, y - 50, 100, 100, icon);
        }

        // Details and the quick action are sibling buttons, so inspecting the fleets never spends an attempt.
        static void Activity(RectTransform menu, float y, MenuSprite icon, string key, string note, UnityAction details, bool hasAction)
        {
            float w = menu.rect.width, end = w - (hasAction ? 354 : 18);
            UiFactory.Button(menu, 0, y, w, 172, MenuSprite.Panel, details, out var row);
            UiFactory.Art(row, 26, 32, 108, 108, icon);
            UiFactory.FitText(UiFactory.Label(row, 152, 24, end - 222, 66, Loc.Tr(key), 40, Color.white, true), 28);
            UiFactory.FitText(UiFactory.Label(row, 152, 90, end - 210, 56, note, 31, Theme.Muted), 22);
            UiFactory.Label(row, end - 68, 0, 64, 162, "›", 66, Theme.Ice, false, Center);
        }

        public static void Calendar(RectTransform host, ScreenLayout layout, ProfileService profiles, UnityAction claim, UnityAction back)
        {
            Header(host, "daily.gift", profiles, back);
            var daily = profiles.Daily;
            if (daily.GiftDays == 0) return;
            bool wide = layout == ScreenLayout.Landscape;
            int columns = wide ? daily.GiftDays : 4;
            int rows = (daily.GiftDays + columns - 1) / columns;
            float w = host.rect.width - 96, step = (w + 16) / columns;
            float cardH = wide ? 300 : 320;
            float top = (host.rect.height - (rows * (cardH + 16) + (wide ? 450 : 616))) / 2 + 70;
            UiFactory.Label(host, 48, top, w, 94, Loc.Tr("daily.calendar_day", daily.GiftDay + 1, daily.GiftDays), 66, Theme.Sand, true, Center);
            UiFactory.Label(host, 48, top + 110, w, 62, Loc.Tr("daily.calendar_hint"), 32, Theme.Muted, false, Center);

            float grid = top + (wide ? 214 : 278);
            for (int day = 0; day < daily.GiftDays; day++)
            {
                bool today = day == daily.GiftDay;
                bool paid = day < daily.GiftDay || today && !daily.GiftReady;
                int col = day % columns;
                float width = step * (day == daily.GiftDays - 1 ? columns - col : 1) - 16;
                var card = UiFactory.Art(host, 48 + col * step, grid + day / columns * (cardH + 16), width, cardH,
                    today ? MenuSprite.Active : MenuSprite.Panel).rectTransform;
                var gift = daily.Gift(day);
                UiFactory.Label(card, 4, 20, width - 8, 52, Loc.Tr("daily.day", day + 1), 34, today ? Theme.Mint : Color.white, true, Center);
                if (gift.Cores > 0)
                {
                    Currency(card, width / 2 - 88, 88, MenuSprite.Credits, gift.Credits);
                    Currency(card, width / 2 - 88, 166, MenuSprite.Cores, gift.Cores);
                }
                else
                {
                    UiFactory.Art(card, width / 2 - 60, 74, 120, 120, MenuSprite.Credits);
                    UiFactory.Label(card, 0, 190, width, 54, $"+{gift.Credits}", 40, Theme.Sand, true, Center);
                }
                if (paid || today)
                    UiFactory.Label(card, 4, cardH - 58, width - 8, 50, Loc.Tr(paid ? "daily.claimed" : "daily.title"),
                        28, paid ? Theme.Muted : Theme.Mint, true, Center);
            }
            float action = grid + rows * (cardH + 16) + (wide ? 54 : 86);
            if (daily.GiftReady)
                UiFactory.TextButton(host, host.rect.width / 2 - 400, action, 800, 132, MenuSprite.Confirm,
                    Loc.Tr("daily.claim", DailyText.Reward(daily.Gift(daily.GiftDay))), 40, Theme.Ink, claim);
            else UiFactory.Label(host, 48, action, w, 132, Loc.Tr("daily.gift_tomorrow"), 40, Theme.Mint, true, Center);
        }

        public static void Challenge(RectTransform host, ScreenLayout layout, GameContent content, ProfileService profiles,
            UnityAction start, UnityAction back)
        {
            Header(host, "daily.duel", profiles, back);
            var daily = profiles.Daily;
            var duel = daily.Duel;
            var b = content.Balance;
            bool wide = layout == ScreenLayout.Landscape;
            float w = wide ? 898 : 984;
            float top = (wide ? 154 : 230) + layout.ExtraHeight(host) / 2;
            UiFactory.Label(host, 62, top, host.rect.width - 124, 138, Loc.Tr("daily.duel_desc", b.dailyDuelLifeCredits),
                34, Theme.Muted, false, Center);
            float y = top + (wide ? 168 : 216);
            Fleet(host, 48, y, w, "hangar.your_fleet", Theme.Mint, duel.Player, content, profiles);
            Fleet(host, wide ? 974 : 48, wide ? y : y + 394, w, "battle.enemy", Theme.Enemy, duel.Rival, content);

            float status = y + (wide ? 390 : 822);
            int best = daily.State.duelBest;
            string result = best > 0 ? Loc.Tr("daily.duel_best", best, b.startingLives) : Loc.Tr("daily.duel_not_won");
            float center = host.rect.width / 2;
            UiFactory.Label(host, center - 482, status, 964, 64, result, 38, best > 0 ? Theme.Mint : Color.white, true, Center);
            UiFactory.Label(host, center - 482, status + 68, 964, 54, Loc.Tr("daily.duel_attempts", daily.DuelAttemptsLeft, b.dailyDuelAttempts), 34, Theme.Muted, false, Center);
            if (daily.DuelAttemptsLeft > 0)
                UiFactory.TextButton(host, center - 400, status + 160, 800, 136, MenuSprite.Launch, Loc.Tr("daily.duel_start"), 44, Theme.Ink, start);
            else UiFactory.Label(host, center - 482, status + 160, 964, 136, Loc.Tr("daily.duel_over"), 42, Theme.Sand, true, Center);
        }

        static void Fleet(Transform host, float x, float y, float w, string titleKey, Color color, Loadout fleet, GameContent content, ProfileService owner = null)
        {
            var panel = UiFactory.Art(host, x, y, w, 354, MenuSprite.Panel).rectTransform;
            UiFactory.Label(panel, 0, 24, w, 54, Loc.Tr(titleKey), 36, color, true, Center);
            float step = (w - 40) / fleet.ShipIds.Length;
            const float size = 172;
            for (int i = 0; i < fleet.ShipIds.Length; i++)
            {
                var def = content.Db.GetById(fleet.ShipIds[i]);
                float left = 20 + i * step;
                UiFactory.ShipIcon(panel, left + (step - size) / 2, 88, size, size, content.Looks[def.Id], owner?.Mastery.Equipped(def.Id, CosmeticSlot.Paint));
                UiFactory.FitText(UiFactory.Label(panel, left + 6, 274, step - 12, 48, ShipText.ShipName(def), 30, Color.white, true, Center), 18);
            }
        }
    }
}
