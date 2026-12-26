using System;
using UnityEngine;
using UnityEngine.Events;
using SpaceBattle.Core.Ships;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Ship detail: computed stats, counters, upgrade, and add-to-deck.</summary>
    internal static class ShipDetailScreen
    {
        public static void Build(RectTransform host, ScreenLayout layout, GameContent content, ProfileService profiles, int id,
            UnityAction back, UnityAction upgrade, UnityAction addToDeck)
        {
            // Portrait: one column. Landscape: the ship on the left, everything about it on the right.
            bool wide = layout == ScreenLayout.Landscape;
            float x = wide ? 888 : 48; // the text column
            float top = wide ? 330 : 728; // where the stats start
            var def = content.Db.GetById(id);
            var p = profiles.Profile;
            int level = p.levels[id];
            bool unlocked = profiles.IsUnlocked(id);
            var stats = ShipStats.FromArchetype(def, level, content.Balance.perLevelPercent, 0);

            UiFactory.TextButton(host, 40, 40, 230, 82, Theme.Raised, Loc.Tr("common.back"), 30, Color.white, back);

            UiFactory.Label(host, x, 150, 992, 112, ShipText.ShipName(def), 78, Color.white, true);
            UiFactory.Label(host, x + 4, 262, 984, 44, ShipText.RoleName(def.Role), 34, Theme.Mint);

            if (wide) UiFactory.ShipIcon(host, 48, 152, 760, 880, def.Look);
            else UiFactory.ShipIcon(host, 330, 322, 420, 390, def.Look);

            UiFactory.Label(host, x, top, 984, 48, Loc.Tr("detail.level_squad", level, content.Balance.maxShipLevel, def.SquadSize), 36, Color.white, true);
            UiFactory.Label(host, x, top + 62, 984, 44, Loc.Tr("detail.stats", stats.Health, stats.Damage, Mathf.RoundToInt(def.Range)), 30, Theme.Muted);
            UiFactory.Label(host, x, top + 114, 984, 40, Loc.Tr("detail.counters", ShipText.RoleName(RoleCounters.Prey(def.Role)), ShipText.RoleName(RoleCounters.Predator(def.Role))), 26, Theme.Mint);
            string description = ShipText.ShipDescription(def);
            if (!string.IsNullOrEmpty(description))
                UiFactory.Label(host, x, top + 170, 984, 110, description, 28, Theme.Muted, false, TextAnchor.UpperLeft);

            if (!unlocked)
            {
                UiFactory.Label(host, x, top + 292, 984, 120, Loc.Tr("detail.locked", def.UnlockTrophies, p.peakTrophies), 32, Theme.Sand, true, TextAnchor.UpperLeft);
                return;
            }

            bool maxed = level >= content.Balance.maxShipLevel;
            int cost = profiles.UpgradeCost(id);
            bool canUpgrade = !maxed && p.credits >= cost;
            string upgradeText = maxed ? Loc.Tr("cmd.max") : Loc.Tr("detail.upgrade", cost, p.credits);
            float buttons = wide ? 788 : 1556;
            Action(host, x, buttons, upgradeText, upgrade, canUpgrade);

            bool inDeck = Array.IndexOf(p.deck, id) >= 0;
            Action(host, x, buttons + 132, Loc.Tr(inDeck ? "detail.in_deck" : "detail.add_to_deck"), addToDeck, !inDeck);
        }

        static void Action(RectTransform host, float x, float y, string text, UnityAction onClick, bool enabled)
        {
            var btn = UiFactory.TextButton(host, x, y, 984, 112, enabled ? Theme.Mint : Theme.Panel, text, 36, enabled ? Theme.Ink : Theme.Muted, enabled ? onClick : null);
            btn.interactable = enabled;
        }
    }
}
