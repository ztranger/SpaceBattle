using System;
using UnityEngine;
using UnityEngine.Events;
using SpaceBattle.Core.Ships;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Ship detail: computed stats, counters, upgrade, and add-to-deck.</summary>
    internal static class ShipDetailScreen
    {
        public static void Build(RectTransform host, GameContent content, ProfileService profiles, int id,
            UnityAction back, UnityAction upgrade, UnityAction addToDeck)
        {
            var def = content.Db.GetById(id);
            var p = profiles.Profile;
            int level = p.levels[id];
            bool unlocked = profiles.IsUnlocked(id);
            var stats = ShipStats.FromArchetype(def, level, content.Balance.perLevelPercent, 0);

            UiFactory.Button(host, 40, 40, 230, 82, Theme.Raised, back, out var backBtn);
            UiFactory.Label(backBtn, 0, 0, 230, 82, Loc.Tr("common.back"), 30, Color.white, true, TextAnchor.MiddleCenter);

            UiFactory.Label(host, 48, 150, 992, 112, ShipText.ShipName(id), 78, Color.white, true);
            UiFactory.Label(host, 52, 262, 992, 44, ShipText.RoleName(def.Role), 34, Theme.Mint);

            UiFactory.Panel(host, 330, 332, 420, 360, Theme.Panel);
            var icon = UiFactory.Graphic<BattleView>("Icon", host, 330, 332, 420, 360);
            icon.IconShipId = id;

            UiFactory.Label(host, 48, 728, 992, 48, Loc.Tr("detail.level_squad", level, content.Balance.maxShipLevel, def.SquadSize), 36, Color.white, true);
            UiFactory.Label(host, 48, 790, 992, 44, Loc.Tr("detail.stats", stats.Health, stats.Damage, Mathf.RoundToInt(def.Range)), 30, Theme.Muted);
            UiFactory.Label(host, 48, 842, 992, 40, Loc.Tr("detail.counters", ShipText.RoleName(RoleCounters.Prey(def.Role)), ShipText.RoleName(RoleCounters.Predator(def.Role))), 26, Theme.Mint);
            if (!string.IsNullOrEmpty(def.Description))
                UiFactory.Label(host, 48, 898, 992, 110, def.Description, 28, Theme.Muted, false, TextAnchor.UpperLeft);

            if (!unlocked)
            {
                UiFactory.Label(host, 48, 1020, 992, 120, Loc.Tr("detail.locked", def.UnlockTrophies, p.peakTrophies), 32, Theme.Sand, true, TextAnchor.UpperLeft);
                return;
            }

            bool maxed = level >= content.Balance.maxShipLevel;
            int cost = profiles.UpgradeCost(id);
            bool canUpgrade = !maxed && p.credits >= cost;
            string upgradeText = maxed ? Loc.Tr("cmd.max") : Loc.Tr("detail.upgrade", cost, p.credits);
            Action(host, 1556, upgradeText, upgrade, canUpgrade);

            bool inDeck = Array.IndexOf(p.deck, id) >= 0;
            Action(host, 1688, Loc.Tr(inDeck ? "detail.in_deck" : "detail.add_to_deck"), addToDeck, !inDeck);
        }

        static void Action(RectTransform host, float y, string text, UnityAction onClick, bool enabled)
        {
            var btn = UiFactory.Button(host, 48, y, 984, 112, enabled ? Theme.Mint : Theme.Panel, enabled ? onClick : null, out var rect);
            btn.interactable = enabled;
            UiFactory.Label(rect, 0, 0, 984, 112, text, 36, enabled ? Theme.Ink : Theme.Muted, true, TextAnchor.MiddleCenter);
        }
    }
}
