using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using SpaceBattle.Core.Combat;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>What the draft and the battle share, so that one turns into the other without a seam: the header and the field.</summary>
    internal static class Battlefield
    {
        /// <summary>All the height under the header, whatever the shape of the screen.</summary>
        public static Rect Area(RectTransform host, ScreenLayout layout)
        {
            float top = layout == ScreenLayout.Landscape ? 84 : 150;
            return new Rect(36, top, host.rect.width - 72, host.rect.height - top - 36);
        }

        /// <summary>How much of the field's bottom the fleets leave to the offer cards. In landscape only the last row could get under them.</summary>
        public static float HandRoom(bool wide) => wide ? 96f : 278f;

        /// <summary>The last order plays on the battle screen while the fleets get into position.</summary>
        public sealed class OrderText
        {
            readonly Text title, note;
            readonly GameContent content;
            readonly int percent;
            ShipInstance shown;

            public OrderText(RectTransform host, Rect field, bool wide, GameContent content, int percent)
            {
                this.content = content;
                this.percent = percent;
                float width = wide ? 420 : 900;
                float x = field.center.x - width / 2;
                title = UiFactory.Label(host, x, field.center.y - 62, width, 60, "", 46, Color.white, true, TextAnchor.MiddleCenter);
                note = UiFactory.Label(host, x, field.center.y + 4, width, 68, "", 26, Theme.Muted, false, TextAnchor.UpperCenter);
            }

            public void Show(FleetArrival arrival, string pickTitle = "", string pickNote = "")
            {
                var upgrade = arrival.Upgrading;
                if (upgrade != null)
                {
                    if (upgrade == shown) return;
                    string name = ShipText.ShipName(content.Db.GetById(upgrade.ArchetypeId));
                    title.text = $"{name}  +{percent}%";
                    title.color = upgrade.Ally ? Theme.Mint : Theme.Enemy;
                    note.text = Loc.Tr(upgrade.Ally ? "draft.your_upgrade" : "draft.rival_upgrade");
                }
                else
                {
                    bool rivalTurn = arrival.Drafting && arrival.PlayerTurn < 0f;
                    title.text = rivalTurn ? Loc.Tr("draft.rival_turn") : pickTitle;
                    title.color = rivalTurn ? Theme.Enemy : Color.white;
                    note.text = rivalTurn ? "" : pickNote;
                }
                shown = upgrade;
            }
        }

        /// <summary>The corner that the texts and the offer cards leave free, away from the gear.</summary>
        public static Rect SurrenderArea(Rect field, bool wide)
        {
            float w = wide ? 156 : 230;
            const float H = 76, Inset = 16;
            return new Rect(field.xMax - Inset - w, wide ? field.yMax - Inset - H : field.y + Inset, w, H);
        }

        /// <param name="arrival">The fleets to show and their way to the field.</param>
        public static (BattleView view, FleetLives lives) Build(RectTransform host, ScreenLayout layout, string tag, MatchSession session, GameContent content,
            FleetArrival arrival, Arena arena, string arenaName, UnityAction openSettings, UnityAction surrender)
        {
            // Portrait: the enemy is at the top. Landscape: on the right.
            bool wide = layout == ScreenLayout.Landscape;
            float right = wide ? 1872 : 1020; // right edge of the right-aligned texts

            UiFactory.Label(host, 44, 36, 620, 34, tag, 28, Theme.Mint, true);
            UiFactory.SettingsButton(host, right - (wide ? 84 : 92), wide ? 4 : 36, wide ? 84 : 92, wide ? 64 : 76, openSettings);
            UiFactory.Label(host, right - 570, 36, 460, 34, Loc.Tr("battle.arena", arenaName), 24, Theme.Muted, true, TextAnchor.MiddleRight);
            var lives = FleetLives.Build(host, wide, session);

            var field = Area(host, layout);
            UiFactory.Art(host, field.x - 12, field.y - 12, field.width + 24, field.height + 24, MenuSprite.Panel);
            UiFactory.Sky(host, field.x, field.y, field.width, field.height, arena);
            var view = UiFactory.Graphic<BattleView>("Battle", host, field.x, field.y, field.width, field.height);
            view.Show(arrival.Battle, content.Looks, wide, session.Skins, arrival);

            var corner = SurrenderArea(field, wide);
            var button = UiFactory.TextButton(host, corner.x, corner.y, corner.width, corner.height, MenuSprite.Panel, Loc.Tr("battle.surrender"), 26, Theme.Muted, surrender);
            var caption = button.GetComponentInChildren<Text>();
            caption.rectTransform.sizeDelta -= new Vector2(24, 0);
            caption.rectTransform.anchoredPosition += new Vector2(12, 0);
            UiFactory.FitText(caption, 18);
            return (view, lives);
        }
    }
}
