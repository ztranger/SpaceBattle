using System;
using UnityEngine;
using UnityEngine.Events;
using SpaceBattle.Core.Ships;
using SpaceBattle.Data;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Show the incoming ship and let the player send one deck member back to reserve.</summary>
    internal static class ReplaceSlotScreen
    {
        const TextAnchor Center = TextAnchor.MiddleCenter;
        const float Gap = 20f;
        const float CardHeight = 362f;

        public static void Build(RectTransform host, ScreenLayout layout, GameContent content, ProfileService profiles,
            int shipId, UnityAction back, Action<int> chooseSlot)
        {
            bool wide = layout == ScreenLayout.Landscape;
            float extra = layout.ExtraHeight(host);
            var p = profiles.Profile;
            var def = content.Db.GetById(shipId);
            int level = p.levels[shipId];
            float room = 34 + (wide ? 0 : Mathf.Min(160, extra * .36f));
            var summary = ShipSummary.Build(host, layout, content, profiles, shipId, back, Loc.Tr("replace.incoming"),
                extraRoom: room, subtitle: Loc.Tr("replace.summary", ShipText.RoleName(def.Role), level, def.SquadSize));
            Attributes(summary, def, level, content.Balance);

            float w = wide ? 912 : 984;
            float top = (wide ? 46 : 994) + extra * (wide ? .5f : .72f);
            var deck = UiFactory.Node("Deck", host, wide ? 960 : 48, top, w, 884);
            UiFactory.Label(deck, 0, 0, w, 70, Loc.Tr("replace.title"), 52, Color.white, true, Center);
            UiFactory.Label(deck, 0, 72, w, 48, Loc.Tr("replace.reserve"), 32, Theme.Muted, false, Center);

            int rows = (p.deck.Length + 1) / 2;
            float step = CardHeight + Gap;
            float cardW = (w - Gap) / 2;
            var slots = rows > 2 ? UiFactory.ScrollView("Slots", deck, 0, 140, w, 2 * step - Gap, rows * step - Gap)
                : UiFactory.Node("Slots", deck, 0, 140, w, 2 * step - Gap);
            for (int i = 0; i < p.deck.Length; i++)
            {
                int slot = i;
                int id = p.deck[i];
                float x = i % 2 * (cardW + Gap);
                UiFactory.Button(slots, x, i / 2 * step, cardW, CardHeight, MenuSprite.Panel, () => chooseSlot(slot), out var card);
                Member(card, content, profiles, id, slot);
            }
        }

        static void Attributes(RectTransform hero, ShipDefinition def, int level, BalanceConfig balance)
        {
            var stats = ShipStats.FromArchetype(def, level, 0, balance.perLevelPercent, 0);
            var panel = UiFactory.Art(hero, 30, hero.rect.height + 30, 900, 154, MenuSprite.Panel).rectTransform;
            Stat(0, MenuSprite.Hull, "detail.hull", stats.Health);
            Stat(1, MenuSprite.Damage, "detail.damage", stats.Damage);
            Stat(2, MenuSprite.Range, "detail.range", Mathf.RoundToInt(def.Range));

            void Stat(int index, MenuSprite icon, string key, int value)
            {
                float x = index * 300;
                if (index > 0) UiFactory.Panel(panel, x - 1, 28, 2, 98, Theme.Raised);
                UiFactory.Art(panel, x + 20, 29, 96, 96, icon);
                UiFactory.FitText(UiFactory.Label(panel, x + 122, 20, 154, 48, Loc.Tr(key), 30, Theme.Muted), 24);
                UiFactory.FitText(UiFactory.Label(panel, x + 122, 66, 154, 66, AchievementText.Number(value),
                    48, Color.white, true), 28);
            }
        }

        static void Member(RectTransform card, GameContent content, ProfileService profiles, int id, int slot)
        {
            float w = card.rect.width;
            var def = content.Db.GetById(id);
            var paint = profiles.Mastery.Equipped(id, CosmeticSlot.Paint);
            Color tint = paint != null ? (Color)paint.color : Theme.Ice;
            MenuSkin.Glow(card, w / 2, 122, w, 244, new Color(tint.r, tint.g, tint.b, .35f));
            UiFactory.ShipIcon(card, w / 2 - 112, 10, 224, 224, content.Looks[id], paint);
            UiFactory.Label(card, 24, 14, 86, 50, (slot + 1).ToString("00"), 32, Theme.Muted, true);
            UiFactory.Label(card, w - 134, 14, 110, 50, Loc.Tr("cmd.tile_level", profiles.Profile.levels[id]),
                32, Theme.Sand, true, TextAnchor.MiddleRight);
            UiFactory.FitText(UiFactory.Label(card, 16, 230, w - 32, 60, ShipText.ShipName(def), 48, Color.white, true, Center), 32);
            UiFactory.FitText(UiFactory.Label(card, 16, 290, w - 32, 48, $"{ShipText.RoleName(def.Role)} ×{def.SquadSize}",
                32, Theme.Ice, false, Center), 24);
        }
    }
}
