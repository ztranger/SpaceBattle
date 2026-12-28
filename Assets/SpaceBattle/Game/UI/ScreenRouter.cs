using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using SpaceBattle.Core.Match;
using SpaceBattle.Data;
using SpaceBattle.Game.Services;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>
    /// Decides which screen is on and what its buttons lead to. Each screen gets only
    /// the data and callbacks it needs; rules live in MatchSession and ProfileService.
    /// When the layout changes, the current screen is redrawn in place: building a screen
    /// must therefore only show the current state and never change it.
    /// </summary>
    public sealed class ScreenRouter
    {
        readonly UiRoot ui;
        readonly RectTransform host;
        readonly GameContent content;
        readonly ProfileService profiles;
        readonly IAnalyticsService analytics; // null in tests
        Arena arena; // battlefield theme of the league the player entered the hangar with
        Action screen; // draws the current screen
        Action tip;    // draws the open tip, null if there is none
        float scroll = 1f; // where the list was before the last redraw, 1 is the top

        public ScreenRouter(UiRoot ui, GameContent content, ProfileService profiles, IAnalyticsService analytics = null)
        {
            this.ui = ui;
            host = ui.Host;
            ui.LayoutChanged += Redraw;
            this.content = content;
            this.profiles = profiles;
            this.analytics = analytics;
        }

        // ---- Hangar and collection ----

        public void ShowHangar()
        {
            RefreshDay();
            arena = Arenas.ForTier(profiles.LeagueTier);
            Show(() => HangarScreen.Build(host, ui.Layout, content, profiles, StartDuel, ShowShipDetail, ShowCommanderPath, ShowDaily, ShowAchievements, ToggleLanguage));
            ShowTip(Tutorial.Hangar, Loc.Tr("tut.hangar.title"), Loc.Tr("tut.hangar.body", profiles.Profile.deck.Length));
        }

        void ShowCommanderPath()
            => Show(() => CommanderPathScreen.Build(host, ui.Layout, content, profiles, ShowHangar));

        void ShowAchievements()
            => Show(() => AchievementsScreen.Build(host, ui.Layout, profiles, ShowHangar));

        void ShowShipDetail(int shipId)
            => Show(() => ShipDetailScreen.Build(host, ui.Layout, content, profiles, shipId,
                back: ShowHangar,
                upgrade: () => { profiles.TryUpgrade(shipId); ShowShipDetail(shipId); },
                addToDeck: () => ShowReplaceSlot(shipId),
                openStyle: () => ShowShipStyle(shipId),
                openStats: () => ShowShipStats(shipId)));

        void ShowShipStats(int shipId)
            => Show(() => ShipStatsScreen.Build(host, ui.Layout, content, profiles, shipId, () => ShowShipDetail(shipId)));

        /// <param name="tried">A cosmetic the player only looks at, 0 = none.</param>
        void ShowShipStyle(int shipId, int tried = 0)
            => Show(() => ShipStyleScreen.Build(host, ui.Layout, content, profiles, shipId, tried,
                choose: (slot, id) => ChooseCosmetic(shipId, slot, id),
                buy: () => BuyCosmetic(shipId, tried),
                back: () => ShowShipDetail(shipId)));

        void ChooseCosmetic(int shipId, CosmeticSlot slot, int id)
        {
            bool owned = profiles.Mastery.Owns(shipId, id);
            if (owned) profiles.Mastery.TryEquip(shipId, slot, id);
            ShowShipStyle(shipId, owned ? 0 : id);
        }

        void BuyCosmetic(int shipId, int id)
        {
            if (profiles.Mastery.TryBuy(shipId, id))
            {
                var item = profiles.Mastery.Get(id);
                analytics?.Track("cosmetic_bought", ("ship", shipId), ("cosmetic", item.key), ("cores", item.cores));
            }
            ShowShipStyle(shipId);
        }

        void ShowReplaceSlot(int shipId)
            => Show(() => ReplaceSlotScreen.Build(host, ui.Layout, content, profiles, shipId,
                back: () => ShowShipDetail(shipId),
                chooseSlot: slot => { profiles.TrySetDeckSlot(slot, shipId); ShowHangar(); }));

        void ToggleLanguage()
        {
            profiles.SetLanguage(profiles.Language == "ru" ? "en" : "ru");
            ShowHangar();
        }

        // ---- Daily ----

        void ShowDaily()
        {
            RefreshDay();
            Show(() => DailyScreen.Build(host, ui.Layout, content, profiles, ClaimGift, StartDailyDuel, ShowHangar));
        }

        void ClaimGift()
        {
            // Midnight may have passed on the open screen: the gift is then the new day's.
            RefreshDay();
            int day = profiles.Daily.GiftDay;
            if (profiles.Daily.TryClaimGift()) analytics?.Track("gift_claimed", ("gift_day", day + 1));
            ShowDaily();
        }

        void RefreshDay()
        {
            if (!profiles.Daily.Refresh()) return;
            var s = profiles.Daily.State;
            analytics?.Track("day_start", ("days_since_install", s.day - s.firstDay), ("active_days", s.activeDays), ("trophies", profiles.Profile.trophies));
        }

        // ---- Match ----

        void StartDuel()
        {
            RefreshDay();
            StartMatch(MatchSession.Ranked(content, profiles, Guid.NewGuid().GetHashCode()));
        }

        void StartDailyDuel()
        {
            RefreshDay();
            var session = MatchSession.Daily(content, profiles);
            if (session == null) ShowDaily();
            else StartMatch(session);
        }

        void StartMatch(MatchSession session)
        {
            analytics?.Track("match_start", ("daily", session.IsDaily), ("trophies", profiles.Profile.trophies));
            ShowDraft(session);
        }

        void TrackMatchEnd(MatchSession session)
        {
            var rewards = session.Rewards;
            analytics?.Track("match_end", ("daily", session.IsDaily), ("outcome", session.Match.Outcome), ("rounds", session.Match.Round), ("trophies", profiles.Profile.trophies));
            foreach (int id in rewards.NewShips) analytics?.Track("ship_unlocked", ("ship", id));
            if (rewards.NewCommanderLevel > 0) analytics?.Track("commander_level", ("level", rewards.NewCommanderLevel));
            foreach (int id in rewards.MasteredShips) analytics?.Track("mastery_level", ("ship", id), ("level", profiles.Mastery.Level(id)));
            foreach (var quest in rewards.CompletedQuests) analytics?.Track("quest_completed", ("quest", quest.kind));
            if (rewards.ChestOpened) analytics?.Track("quest_chest_opened");
            foreach (var unlock in rewards.Achievements)
                analytics?.Track("achievement_unlocked", ("achievement", unlock.Achievement.key), ("tier", unlock.Tier), ("ship", unlock.Ship));
        }

        void ShowDraft(MatchSession session)
        {
            Show(() => DraftScreen.Build(host, ui.Layout, content, session, slot =>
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
            Show(() => BattleScreen.Build(host, ui.Layout, session, runner, content, arena, arenaName, () => ShowResult(session)));
            runner.Paused = ShowTip(Tutorial.Battle, Loc.Tr("tut.battle.title"), Loc.Tr("tut.battle.body"), () => runner.Paused = false);
        }

        void ShowResult(MatchSession session)
        {
            if (session.Finished) TrackMatchEnd(session);
            UnityAction again = StartDuel;
            if (session.IsDaily) again = profiles.Daily.DuelAttemptsLeft > 0 ? StartDailyDuel : null;
            Show(() => ResultScreen.Build(host, ui.Layout, content, session, arena, profiles,
                nextRound: () => { session.NextRound(); ShowDraft(session); },
                toHangar: ShowHangar,
                again: again));
            ShowTip(Tutorial.Result, Loc.Tr("tut.result.title"), Loc.Tr("tut.result.body", content.Balance.startingLives));
        }

        // ---- Mechanics ----

        void Show(Action build)
        {
            screen = build;
            tip = null;
            scroll = 1f;
            Clear();
            screen();
            Fade.Play(host);
        }

        /// <summary>Draws the same screen again, for a new layout.</summary>
        void Redraw()
        {
            if (screen == null) return;
            var list = host.GetComponentInChildren<ScrollRect>();
            if (list != null && list.content.rect.height > list.viewport.rect.height + 1f) scroll = list.verticalNormalizedPosition;
            Clear();
            screen();
            list = host.GetComponentInChildren<ScrollRect>();
            if (list != null) list.verticalNormalizedPosition = scroll;
            tip?.Invoke();
        }

        void Clear()
        {
            for (int i = host.childCount - 1; i >= 0; i--)
            {
                var child = host.GetChild(i).gameObject;
                child.SetActive(false); // Destroy waits for the end of the frame, and the old screen must not run until then
                UnityEngine.Object.Destroy(child);
            }
        }

        /// <summary>Shows a first-time tip over the current screen; false if it was already seen.</summary>
        bool ShowTip(int id, string title, string body, Action onDismiss = null)
        {
            if (profiles.HasSeenTip(id)) return false;
            tip = () => Coach.Show(host, title, body, () =>
            {
                tip = null;
                profiles.MarkTipSeen(id);
                onDismiss?.Invoke();
            });
            tip();
            return true;
        }
    }
}
