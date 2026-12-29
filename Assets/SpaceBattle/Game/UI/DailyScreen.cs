using UnityEngine;
using UnityEngine.Events;
using SpaceBattle.Core.Model;
using SpaceBattle.Data;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>What is on today: the login gift, three quests and the Duel of the Day.</summary>
    internal static class DailyScreen
    {
        const float Pad = 32f;

        public static void Build(RectTransform host, ScreenLayout layout, GameContent content, ProfileService profiles,
            UnityAction claimGift, UnityAction startDuel, UnityAction back)
        {
            // Portrait: one column. Landscape: gift and quests on the left, the duel on the right.
            bool wide = layout == ScreenLayout.Landscape;
            var daily = profiles.Daily;
            float w = wide ? 900 : 984;

            UiFactory.TextButton(host, 40, 40, 230, 82, MenuSprite.Panel, Loc.Tr("common.back"), 30, Color.white, back);
            UiFactory.Label(host, (wide ? 1872 : 1032) - 400, 40, 400, 82, Loc.Tr("daily.cores", profiles.Profile.cores), 32, Theme.Sand, true, TextAnchor.MiddleRight);
            UiFactory.Label(host, wide ? 310 : 48, wide ? 36 : 140, 800, 90, Loc.Tr("daily.title"), wide ? 60 : 68, Color.white, true);

            float top = wide ? 150 : 260;
            float extra = layout.ExtraHeight(host);
            float questExtra = wide ? extra : extra / 2;
            Gift(Panel(host, 48, top, w, 330, Loc.Tr("daily.gift")), w, daily, claimGift);
            Quests(Panel(host, 48, top + 350, w, 550 + questExtra, Loc.Tr("daily.quests")), w, content, daily);
            float duelTop = wide ? top : top + 920 + questExtra;
            float duelHeight = host.rect.height - duelTop - (wide ? 30 : 60);
            Duel(Panel(host, wide ? 972 : 48, duelTop, w, duelHeight, Loc.Tr("daily.duel")), w, content, profiles, startDuel);
        }

        static RectTransform Panel(Transform host, float x, float y, float w, float h, string title)
        {
            var panel = UiFactory.Art(host, x, y, w, h, MenuSprite.Panel).rectTransform;
            UiFactory.Label(panel, Pad, 20, w - 2 * Pad, 52, title, 38, Color.white, true);
            return panel;
        }

        static void Gift(Transform panel, float w, DailyService daily, UnityAction claim)
        {
            const float Gap = 8f;
            int days = daily.GiftDays;
            float cell = (w - 2 * Pad + Gap) / Mathf.Max(1, days) - Gap;
            for (int day = 0; day < days; day++)
            {
                bool today = day == daily.GiftDay;
                bool claimed = day < daily.GiftDay || today && !daily.GiftReady;
                var card = UiFactory.Art(panel, Pad + day * (cell + Gap), 84, cell, 120, today ? MenuSprite.Active : MenuSprite.Panel).transform;
                var gift = daily.Gift(day);
                UiFactory.Label(card, 4, 10, cell - 8, 34, Loc.Tr("daily.day", day + 1), 22, Theme.Muted, false, TextAnchor.MiddleCenter);
                string text = claimed ? Loc.Tr("daily.claimed") : gift.Cores > 0 ? Loc.Tr("daily.gift_cores", gift.Credits, gift.Cores) : Loc.Tr("reward.credits", gift.Credits);
                UiFactory.Label(card, 4, 44, cell - 8, 66, text, claimed || gift.Cores > 0 ? 20 : 26, claimed ? Theme.Muted : Theme.Sand, true, TextAnchor.MiddleCenter);
            }

            if (daily.GiftReady)
                UiFactory.TextButton(panel, Pad, 216, w - 2 * Pad, 90, MenuSprite.Confirm, Loc.Tr("daily.claim", DailyText.Reward(daily.Gift(daily.GiftDay))), 34, Theme.Ink, claim);
            else
                UiFactory.Label(panel, Pad, 216, w - 2 * Pad, 90, Loc.Tr("daily.gift_tomorrow"), 28, Theme.Muted, false, TextAnchor.MiddleCenter);
        }

        static void Quests(RectTransform panel, float w, GameContent content, DailyService daily)
        {
            float inner = w - 2 * Pad;
            UiFactory.Label(panel, w - Pad - 420, 20, 420, 52, Loc.Tr("daily.refresh"), 24, Theme.Muted, false, TextAnchor.MiddleRight);
            var quests = daily.State.quests;
            float spacing = (panel.rect.height - 550) / Mathf.Max(1, quests.Length);
            for (int i = 0; i < quests.Length; i++)
            {
                var quest = quests[i];
                float y = 92 + spacing / 2 + i * (122 + spacing);
                var color = quest.Done ? Theme.Mint : Color.white;
                var text = UiFactory.Label(panel, Pad, y, inner - 180, 56, DailyText.Quest(quest), 30, color, true);
                UiFactory.FitText(text, 20);
                UiFactory.Label(panel, w - Pad - 170, y, 170, 56, Loc.Tr("reward.credits", content.Balance.questCredits), 30, Theme.Sand, true, TextAnchor.MiddleRight);
                UiFactory.Bar(panel, Pad, y + 62, inner - 180, 24, (float)quest.progress / quest.target);
                UiFactory.Label(panel, w - Pad - 170, y + 54, 170, 40, Loc.Tr(quest.Done ? "daily.done" : "daily.progress", quest.progress, quest.target), 26, color, false, TextAnchor.MiddleRight);
            }

            bool all = daily.QuestsDone == quests.Length;
            UiFactory.Label(panel, Pad, panel.rect.height - 86, inner, 56, Loc.Tr(all ? "daily.chest_open" : "daily.chest", DailyText.Reward(daily.Chest)), 28, all ? Theme.Mint : Theme.Sand, true, TextAnchor.MiddleCenter);
        }

        static void Duel(RectTransform panel, float w, GameContent content, ProfileService profiles, UnityAction start)
        {
            var daily = profiles.Daily;
            float inner = w - 2 * Pad;
            var b = content.Balance;
            UiFactory.Label(panel, Pad, 76, inner, 100, Loc.Tr("daily.duel_desc", b.dailyDuelLifeCredits), 26, Theme.Muted, false, TextAnchor.UpperLeft);

            var duel = daily.Duel;
            // Stack the fleets when both rows fit between the description and the action.
            bool stacked = panel.rect.height >= 900;
            float status = panel.rect.height - (stacked ? 236 : 260);
            float y = 184;
            if (stacked)
            {
                float spacing = (status - y - 480) / 2;
                y += spacing / 2;
                Fleet(panel, Pad, y, inner, 150, "hangar.your_fleet", Theme.Mint, duel.Player, content, profiles);
                Fleet(panel, Pad, y + 240 + spacing, inner, 150, "battle.enemy", Theme.Enemy, duel.Rival, content);
            }
            else
            {
                float half = (inner - 40) / 2;
                y += (status - y - 236) / 2;
                Fleet(panel, Pad, y, half, half / 4, "hangar.your_fleet", Theme.Mint, duel.Player, content, profiles);
                Fleet(panel, Pad + half + 40, y, half, half / 4, "battle.enemy", Theme.Enemy, duel.Rival, content);
            }

            int best = daily.State.duelBest;
            string result = best > 0 ? Loc.Tr("daily.duel_best", best, b.startingLives) : Loc.Tr("daily.duel_not_won");
            UiFactory.Label(panel, Pad, status, inner, 44, result, 30, best > 0 ? Theme.Mint : Color.white, true, TextAnchor.MiddleCenter);
            UiFactory.Label(panel, Pad, status + 46, inner, 40, Loc.Tr("daily.duel_attempts", daily.DuelAttemptsLeft, b.dailyDuelAttempts), 26, Theme.Muted, false, TextAnchor.MiddleCenter);

            if (daily.DuelAttemptsLeft > 0)
                UiFactory.TextButton(panel, Pad, status + 100, inner, 120, MenuSprite.Launch, Loc.Tr("daily.duel_start"), 42, Theme.Ink, start);
            else
                UiFactory.Label(panel, Pad, status + 100, inner, 120, Loc.Tr("daily.duel_over"), 30, Theme.Sand, true, TextAnchor.MiddleCenter);
        }

        static void Fleet(Transform panel, float x, float y, float w, float size, string titleKey, Color color, Loadout fleet, GameContent content, ProfileService owner = null)
        {
            UiFactory.Label(panel, x, y, w, 36, Loc.Tr(titleKey), 26, color, true, TextAnchor.MiddleCenter);
            float step = w / fleet.ShipIds.Length;
            for (int i = 0; i < fleet.ShipIds.Length; i++)
            {
                var def = content.Db.GetById(fleet.ShipIds[i]);
                UiFactory.ShipIcon(panel, x + step * i + (step - size) / 2, y + 42, size, size, content.Looks[def.Id], owner?.Mastery.Equipped(def.Id, CosmeticSlot.Paint));
                var name = UiFactory.Label(panel, x + step * i + 2, y + 44 + size, step - 4, 30, ShipText.ShipName(def), 22, Theme.Muted, false, TextAnchor.MiddleCenter);
                UiFactory.FitText(name, 14);
            }
        }
    }
}
