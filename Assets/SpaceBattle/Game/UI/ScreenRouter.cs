using System;
using System.Globalization;
using UnityEngine;
using SpaceBattle.Core.Match;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>
    /// Decides which screen is on and what its buttons lead to. Each screen gets only
    /// the data and callbacks it needs; rules live in MatchSession and ProfileService.
    /// </summary>
    public sealed class ScreenRouter
    {
        readonly RectTransform host;
        readonly GameContent content;
        readonly ProfileService profiles;
        Arena arena; // battlefield theme of the league the player entered the hangar with

        public ScreenRouter(RectTransform host, GameContent content, ProfileService profiles)
        {
            this.host = host;
            this.content = content;
            this.profiles = profiles;
        }

        // ---- Hangar and collection ----

        public void ShowHangar()
        {
            arena = Arenas.ForTier(profiles.LeagueTier);
            Show(() => HangarScreen.Build(host, content, profiles, arena, StartDuel, ShowShipDetail, ShowCommanderPath, ToggleLanguage));
            ShowTip(Tutorial.Hangar, Loc.Tr("tut.hangar.title"), Loc.Tr("tut.hangar.body", profiles.Profile.deck.Length));
        }

        void ShowCommanderPath()
            => Show(() => CommanderPathScreen.Build(host, content.Balance, profiles, ShowHangar));

        void ShowShipDetail(int shipId)
            => Show(() => ShipDetailScreen.Build(host, content, profiles, shipId,
                back: ShowHangar,
                upgrade: () => { profiles.TryUpgrade(shipId); ShowShipDetail(shipId); },
                addToDeck: () => ShowReplaceSlot(shipId)));

        void ShowReplaceSlot(int shipId)
            => Show(() => ReplaceSlotScreen.Build(host, content, profiles.Profile, shipId,
                back: () => ShowShipDetail(shipId),
                chooseSlot: slot => { profiles.TrySetDeckSlot(slot, shipId); ShowHangar(); }));

        void ToggleLanguage()
        {
            profiles.SetLanguage(profiles.Language == "ru" ? "en" : "ru");
            ShowHangar();
        }

        // ---- Match ----

        void StartDuel() => ShowDraft(new MatchSession(content, profiles, Guid.NewGuid().GetHashCode()));

        void ShowDraft(MatchSession session)
        {
            Show(() => DraftScreen.Build(host, content, session, arena, slot =>
            {
                session.Pick(slot);
                if (session.Match.Phase == MatchPhase.Battle) ShowBattle(session);
                else ShowDraft(session);
            }));
            string counterDamage = (1f + content.Balance.counterBonusPercent / 100f).ToString("0.##", CultureInfo.InvariantCulture);
            ShowTip(Tutorial.Draft, Loc.Tr("tut.draft.title"), Loc.Tr("tut.draft.body", content.Balance.picksPerRound, counterDamage));
        }

        void ShowBattle(MatchSession session)
        {
            var runner = new BattleRunner(session);
            string arenaName = profiles.LeagueName;
            Show(() => BattleScreen.Build(host, session, runner, content, arena, arenaName, () => ShowResult(session)));
            runner.Paused = ShowTip(Tutorial.Battle, Loc.Tr("tut.battle.title"), Loc.Tr("tut.battle.body"), () => runner.Paused = false);
        }

        void ShowResult(MatchSession session)
        {
            Show(() => ResultScreen.Build(host, content, session, arena, profiles.Profile, () =>
            {
                if (session.Finished)
                {
                    ShowHangar();
                    return;
                }
                session.NextRound();
                ShowDraft(session);
            }));
            ShowTip(Tutorial.Result, Loc.Tr("tut.result.title"), Loc.Tr("tut.result.body", content.Balance.startingLives));
        }

        // ---- Mechanics ----

        void Show(Action build)
        {
            for (int i = host.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(host.GetChild(i).gameObject);
            build();
            Fade.Play(host);
        }

        /// <summary>Shows a first-time tip over the current screen; false if it was already seen.</summary>
        bool ShowTip(int tip, string title, string body, Action onDismiss = null)
        {
            if (profiles.HasSeenTip(tip)) return false;
            Coach.Show(host, title, body, () =>
            {
                profiles.MarkTipSeen(tip);
                onDismiss?.Invoke();
            });
            return true;
        }
    }
}
