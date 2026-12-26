using System;
using UnityEngine;
using UnityEngine.Events;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Pick which of the 4 deck slots the selected ship replaces.</summary>
    internal static class ReplaceSlotScreen
    {
        public static void Build(RectTransform host, PlayerProfile p, int shipId, UnityAction back, Action<int> chooseSlot)
        {
            UiFactory.Button(host, 40, 40, 230, 82, Theme.Raised, back, out var backBtn);
            UiFactory.Label(backBtn, 0, 0, 230, 82, Loc.Tr("common.back"), 30, Color.white, true, TextAnchor.MiddleCenter);

            UiFactory.Label(host, 48, 160, 992, 84, Loc.Tr("replace.title"), 64, Color.white, true);
            UiFactory.Label(host, 48, 252, 992, 44, Loc.Tr("replace.subtitle", ShipText.ShipName(shipId)), 32, Theme.Mint);

            for (int i = 0; i < p.deck.Length; i++)
            {
                int slot = i;
                int curId = p.deck[i];

                UiFactory.Button(host, 48, 360 + i * 150, 984, 128, Theme.Panel, () => chooseSlot(slot), out var card);

                var icon = UiFactory.Graphic<BattleView>("Icon", card, 18, 18, 92, 92);
                icon.IconShipId = curId;

                UiFactory.Label(card, 128, 20, 820, 46, ShipText.ShipName(curId), 38, Color.white, true);
                UiFactory.Label(card, 130, 74, 820, 40, Loc.Tr("replace.slot", slot + 1, p.levels[curId]), 28, Theme.Muted);
            }
        }
    }
}
