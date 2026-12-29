using System;
using UnityEngine;
using UnityEngine.Events;
using SpaceBattle.Data;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Pick which of the 4 deck slots the selected ship replaces.</summary>
    internal static class ReplaceSlotScreen
    {
        public static void Build(RectTransform host, ScreenLayout layout, GameContent content, ProfileService profiles, int shipId, UnityAction back, Action<int> chooseSlot)
        {
            var p = profiles.Profile;
            bool wide = layout == ScreenLayout.Landscape;
            float w = wide ? 1824 : 984;
            UiFactory.TextButton(host, 40, 40, 230, 82, MenuSprite.Panel, Loc.Tr("common.back"), 30, Color.white, back);

            UiFactory.Label(host, 48, 160, w, 84, Loc.Tr("replace.title"), 64, Color.white, true);
            UiFactory.Label(host, 48, 252, w, 44, Loc.Tr("replace.subtitle", ShipText.ShipName(content.Db.GetById(shipId))), 32, Theme.Mint);

            const float Gap = 24f;
            int columns = wide ? 2 : 1;
            int rows = (p.deck.Length + columns - 1) / columns;
            float cardW = (w - Gap * (columns - 1)) / columns;
            float cardH = (wide ? 310 : 330) + layout.ExtraHeight(host) / Mathf.Max(1, rows);
            for (int i = 0; i < p.deck.Length; i++)
            {
                int slot = i;
                int curId = p.deck[i];

                UiFactory.Button(host, 48 + i % columns * (cardW + Gap), 360 + i / columns * (cardH + Gap), cardW, cardH, MenuSprite.Active, () => chooseSlot(slot), out var card);

                float icon = Mathf.Min(cardH - 36, cardW * 0.44f), text = icon + 36, middle = cardH / 2;
                UiFactory.ShipIcon(card, 18, middle - icon / 2, icon, icon, content.Looks[curId], profiles.Mastery.Equipped(curId, CosmeticSlot.Paint));

                UiFactory.Label(card, text, middle - 44, cardW - text - 20, 46, ShipText.ShipName(content.Db.GetById(curId)), 38, Color.white, true);
                UiFactory.Label(card, text + 2, middle + 10, cardW - text - 22, 40, Loc.Tr("replace.slot", slot + 1, p.levels[curId]), 28, Theme.Muted);
            }
        }
    }
}
