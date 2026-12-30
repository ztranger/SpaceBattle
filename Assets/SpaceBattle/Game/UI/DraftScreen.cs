using System;
using System.Text;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using SpaceBattle.Core.Draft;
using SpaceBattle.Core.Ships;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Draft phase: both fleets on the battlefield and the offer cards under them. The sides pick in turns, and what each has taken flies in at once.</summary>
    internal sealed class DraftScreen : MonoBehaviour
    {
        const float CardFadeSeconds = 0.2f;

        FleetArrival arrival;
        BattleView view;
        CanvasGroup cards;
        Text rivalFleet, ownFleet, title, note;
        string pickTitle, pickNote, rivalName;
        int rivalBonus;
        int shown = -1; // ships counted in the texts
        Action<int> pick;

        public static void Build(RectTransform host, ScreenLayout layout, GameContent content, MatchSession session, FleetArrival arrival,
            Arena arena, string arenaName, UnityAction openSettings, UnityAction surrender, Action<int> pick)
        {
            var m = session.Match;
            var (view, _) = Battlefield.Build(host, layout, Loc.Tr("draft.tag", m.Round), session, content, arrival, arena, arenaName, openSettings, surrender);

            // Next to each fleet, what it is made of. Between them, how many picks are left.
            bool wide = layout == ScreenLayout.Landscape;
            var field = Battlefield.Area(host, layout);
            float bottom = field.yMax;
            float beforeButton = Battlefield.SurrenderArea(field, wide).x - 16;
            field.height -= Battlefield.HandRoom(wide); // the part that is not under the cards
            float textW = wide ? 800 : 968;
            var rivalFleet = UiFactory.Label(host, wide ? field.xMax - 20 - textW : 56, field.y + 14, wide ? textW : beforeButton - 56, 68, "", 26, Theme.Sand, true, wide ? TextAnchor.UpperRight : TextAnchor.UpperLeft);
            var ownFleet = UiFactory.Label(host, 56, wide ? field.y + 14 : field.yMax - 82, textW, 68, "", 26, Theme.Mint, true, wide ? TextAnchor.UpperLeft : TextAnchor.LowerLeft);

            float middleW = wide ? 420 : 900;
            var title = UiFactory.Label(host, field.center.x - middleW / 2, field.center.y - 62, middleW, 60, "", 46, Color.white, true, TextAnchor.MiddleCenter);
            var note = UiFactory.Label(host, field.center.x - middleW / 2, field.center.y + 4, middleW, 68, "", 26, Theme.Muted, false, TextAnchor.UpperCenter);

            var screen = view.gameObject.AddComponent<DraftScreen>();
            var hand = UiFactory.Stretch("Offers", host);
            const float Gap = 16f;
            int count = m.Offers.Length;
            float cardW = Mathf.Min(wide ? 480 : 336, ((wide ? 1848 : 1040) - Gap * (count - 1)) / count);
            float cardH = wide ? 180 : 254;
            float top = bottom + (wide ? 24 : -12) - cardH;
            float left = (layout.DesignSize().x - count * cardW - (count - 1) * Gap) / 2;
            for (int n = 0; n < m.Picks; n++)
            {
                float x = field.center.x + (n - (m.Picks - 1) / 2f) * 52 - 21;
                UiFactory.Panel(hand, x, field.center.y - 80, 42, 6, n <= m.Picks - m.PicksLeft ? Theme.Mint : Theme.Raised);
            }

            for (int i = 0; i < count; i++)
            {
                int slot = i;
                var offer = m.Offers[i];
                var def = content.Db.GetById(offer.ShipId);
                var prey = RoleCounters.Prey(def.Role);
                bool counters = false;
                foreach (int id in m.Rival.Deck)
                    if (m.Rival.Count(id) > 0 && content.Catalog.Get(id).Role == prey) counters = true;
                UiFactory.Button(hand, left + i * (cardW + Gap), top, cardW, cardH, counters ? MenuSprite.Active : MenuSprite.Panel, () => screen.Pick(slot), out var card);
                if (counters) UiFactory.Panel(card, 4, 28, 8, cardH - 56, Theme.Mint);

                string name = ShipText.ShipName(def), gives = OfferText(offer, session.Config.PerLevelPercent).Replace(" · ", "\n"); // the kind of the order on its own line
                string beats = Loc.Tr("ship.beats", ShipText.RoleName(prey));
                float size = wide ? 140 : Mathf.Min(116, cardW * 0.36f);
                float x = size + 22, w = cardW - x - 14;
                float iconY = wide ? 20 : 16;
                MenuSkin.Glow(card, 14 + size / 2, iconY + size / 2, size, size, new Color(0.1f, 0.75f, 1, 0.36f));
                UiFactory.ShipIcon(card, 14, iconY, size, size, content.Looks[def.Id], session.Skins[def.Id].Paint);
                UiFactory.FitText(UiFactory.Label(card, x, wide ? 14 : 20, w, 46, name, 36, Color.white, true), 22);
                if (wide)
                {
                    UiFactory.Label(card, x, 60, w, 64, gives, 25, Theme.Mint, true);
                    UiFactory.FitText(UiFactory.Label(card, x, 128, w, 34, beats, 24, counters ? Theme.Sand : Theme.Muted), 18);
                }
                else
                {
                    UiFactory.Label(card, x, 68, w, 62, beats, 24, counters ? Theme.Sand : Theme.Muted, false, TextAnchor.UpperLeft);
                    UiFactory.Label(card, 16, 142, cardW - 32, 92, gives, 27, Theme.Mint, true, TextAnchor.MiddleCenter);
                }
            }

            screen.arrival = arrival;
            screen.view = view;
            screen.pick = pick;
            screen.cards = hand.gameObject.AddComponent<CanvasGroup>();
            (screen.rivalFleet, screen.ownFleet, screen.title, screen.note) = (rivalFleet, ownFleet, title, note);
            screen.pickTitle = Loc.Tr("draft.pick_n", m.Picks - m.PicksLeft + 1, m.Picks);
            screen.pickNote = Loc.Tr(m.Picks > session.Config.PicksPerRound ? "draft.comeback" : "draft.one_order");
            screen.rivalName = session.RivalName;
            screen.rivalBonus = session.Config.RivalCommanderPercent;
            screen.Refresh();
        }

        void Update()
        {
            arrival.Advance(Time.deltaTime);
            view.Advance(Time.deltaTime, 1f);
            Refresh();
        }

        void Pick(int slot)
        {
            if (arrival.PlayerTurn >= 0f) pick(slot);
        }

        /// <summary>Whose turn it is. The hand and the numbers wait until the rival's pick has been seen.</summary>
        void Refresh()
        {
            bool myTurn = arrival.PlayerTurn >= 0f;
            // A new hand fades in, or two similar ones would look like nothing has happened.
            cards.alpha = Mathf.Clamp01(arrival.PlayerTurn / CardFadeSeconds);
            cards.blocksRaycasts = myTurn;
            title.text = myTurn ? pickTitle : Loc.Tr("draft.rival_turn");
            title.color = myTurn ? Color.white : Theme.Enemy;
            note.text = myTurn ? pickNote : "";

            int count = 0;
            for (int i = 0; i < arrival.Battle.Ships.Count; i++)
                if (arrival.TookOff(i)) count++;
            if (count == shown) return;
            shown = count;
            string rival = FleetText(false);
            rivalFleet.text = rivalBonus > 0 ? Loc.Tr("draft.rival_fleet_bonus", rivalBonus, rival, rivalName) : Loc.Tr("draft.rival_fleet", rival, rivalName);
            ownFleet.text = Loc.Tr("draft.your_fleet", FleetText(true));
        }

        string FleetText(bool ally)
        {
            var byRole = new int[6];
            for (int i = 0; i < arrival.Battle.Ships.Count; i++)
            {
                var ship = arrival.Battle.Ships[i];
                if (ship.Ally == ally && arrival.TookOff(i)) byRole[(int)ship.Role]++;
            }

            var sb = new StringBuilder();
            for (int r = 0; r < byRole.Length; r++)
                if (byRole[r] > 0)
                {
                    if (sb.Length > 0) sb.Append("  ");
                    sb.Append(ShipText.RoleName((ShipRole)r)).Append(" ×").Append(byRole[r]);
                }
            return sb.Length > 0 ? sb.ToString() : "—";
        }

        static string OfferText(DraftOffer offer, int upgradePercent)
        {
            switch (offer.Option)
            {
                case DraftOption.Upgrade: return Loc.Tr("offer.upgrade", upgradePercent);
                case DraftOption.Double: return Loc.Tr("offer.double", offer.Amount);
                default: return Loc.Tr("offer.reinforce", offer.Amount);
            }
        }
    }
}
