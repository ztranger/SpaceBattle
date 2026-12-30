using System;
using UnityEngine;
using UnityEngine.Events;
using SpaceBattle.Data;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>A new name for the player: the first ones are free, the rest cost cores.</summary>
    internal static class RenameScreen
    {
        /// <param name="typed">What is in the field now: it has to outlive a turn of the screen.</param>
        public static void Build(RectTransform host, BalanceConfig balance, ProfileService profiles,
            string typed, Action<string> type, UnityAction rename, UnityAction back)
        {
            // Everything stays in the upper half: the phone's keyboard covers the lower one.
            const float W = 984;
            float x = (host.rect.width - W) / 2;
            int cost = profiles.RenameCost, cores = profiles.Profile.cores;

            UiFactory.TextButton(host, 40, 40, 230, 82, MenuSprite.Panel, Loc.Tr("common.back"), 30, Color.white, back);
            UiFactory.Label(host, x, 140, W, 90, Loc.Tr("rename.title"), 68, Color.white, true);

            var field = UiFactory.TextField(host, x, 260, W, 140, typed, 56, PlayerName.MaxLength, PlayerName.Allows);
            UiFactory.FitText(UiFactory.Label(host, x + 4, 412, W - 8, 44, Loc.Tr("rename.rules", PlayerName.MinLength, PlayerName.MaxLength), 28, Theme.Muted), 20);
            string price = cost == 0 ? Loc.Tr("rename.free", profiles.FreeRenamesLeft, balance.renameCores) : Loc.Tr("rename.paid");
            UiFactory.FitText(UiFactory.Label(host, x + 4, 476, W - 8, 50, price, 32, Theme.Sand, true), 22);

            string text = cost == 0 ? Loc.Tr("rename.save") : Loc.Tr("rename.buy", cost, cores);
            var ready = UiFactory.TextButton(host, x, 550, W, 122, MenuSprite.Confirm, text, 36, Theme.Ink, rename);
            var blocked = UiFactory.TextButton(host, x, 550, W, 122, MenuSprite.Panel, text, 36, Theme.Muted, null);
            blocked.interactable = false;
            if (cores < cost) UiFactory.Label(host, x + 4, 690, W - 8, 90, Loc.Tr("style.earn"), 28, Theme.Muted, false, TextAnchor.UpperLeft);

            void Refresh(string name)
            {
                bool can = profiles.CanRename(name);
                ready.gameObject.SetActive(can);
                blocked.gameObject.SetActive(!can);
            }

            field.onValueChanged.AddListener(name =>
            {
                type(name);
                Refresh(name);
            });
            Refresh(typed);
        }
    }
}
