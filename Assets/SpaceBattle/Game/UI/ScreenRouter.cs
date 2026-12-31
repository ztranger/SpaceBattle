using System;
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
        readonly Reminders reminders; // null where the device cannot remind
        Arena arena; // battlefield theme of the league the player entered the hangar with
        readonly Action leave; // hides the app, null in tests
        Action screen; // draws the current screen
        Action back;   // where the system's "back" leads from it
        Action tip;    // draws the open tip, null if there is none
        UnityAction closeTip;
        float scroll = 1f; // where the list was before the last redraw, 1 is the top
        int featuredShip = 3; // Lance, when present in the deck

        public ScreenRouter(UiRoot ui, GameContent content, ProfileService profiles, IAnalyticsService analytics = null, Reminders reminders = null, Action leave = null)
        {
            this.ui = ui;
            host = ui.Host;
            ui.LayoutChanged += Redraw;
            ui.BackPressed += Back;
            this.content = content;
            this.profiles = profiles;
            ApplyStyle();
            this.analytics = analytics;
            this.reminders = reminders;
            this.leave = leave;
        }

        // ---- Hangar and collection ----

        public void ShowHangar()
        {
            RefreshDay();
            arena = Arenas.ForTier(profiles.LeagueTier);
            Show(() => HangarScreen.Build(host, ui.Layout, content, profiles, StartDuel, ShowShipDetail, ShowCommanderPath,
                ShowDaily, ShowAchievements, ShowSeason, () => ShowSettings(false), ShowRename, featuredShip,
                id => { featuredShip = id; Redraw(); }), leave);
            if (!ShowTip(Tutorial.Hangar, Loc.Tr("tut.hangar.title"), Loc.Tr("tut.hangar.body", profiles.Profile.deck.Length))) ShowSeasonReport();
        }

        void ShowRename()
        {
            string typed = profiles.Profile.name;
            Show(() => RenameScreen.Build(host, content.Balance, profiles, typed, text => typed = text, () => Rename(typed), ShowHangar), ShowHangar);
        }

        void Rename(string name)
        {
            int cost = profiles.RenameCost;
            if (!profiles.TryRename(name)) return;
            analytics?.Track("renamed", ("times", profiles.Profile.renames), ("cores", cost)); // the name itself is the player's business
            ShowHangar();
        }

        // ---- Season ----

        void ShowSeason()
        {
            RefreshDay();
            Show(() => SeasonScreen.Build(host, ui.Layout, content, profiles, ShowLeagues, ShowSeasonRewards,
                ShowWeekend, StartWeekendDuel, ShowHangar), ShowHangar);
        }

        void ShowLeagues() => Show(() => SeasonScreen.Leagues(host, ui.Layout, content, profiles, ShowSeason), ShowSeason);

        void ShowSeasonRewards() => Show(() => SeasonScreen.Rewards(host, ui.Layout, content, profiles, ShowSeason), ShowSeason);

        void ShowWeekend() => Show(() => SeasonScreen.Weekend(host, ui.Layout, profiles, () => StartWeekendDuel(ShowWeekend), ShowSeason), ShowSeason);

        /// <summary>Tells once how the last season ended.</summary>
        void ShowSeasonReport()
        {
            var report = profiles.Season.State.report;
            if (report.number == 0) return;
            string trophies = report.trophiesAfter < report.trophiesBefore
                ? Loc.Tr("season.report_reset", report.trophiesBefore, report.trophiesAfter) : Loc.Tr("season.report_kept", report.trophiesAfter);
            ShowNotice(Loc.Tr("season.report_tag"), Loc.Tr("season.report_title", report.number),
                Loc.Tr("season.report", League.Name(report.peak, content.Balance), DailyText.Reward(new Reward(report.credits, report.cores)), trophies),
                profiles.Season.MarkReportRead);
        }

        void ShowCommanderPath()
            => Show(() => CommanderPathScreen.Build(host, ui.Layout, content, profiles, ShowCommanderRewards, ShowHangar), ShowHangar);

        void ShowCommanderRewards()
            => Show(() => CommanderPathScreen.Rewards(host, ui.Layout, content, profiles, ShowCommanderPath), ShowCommanderPath);

        void ShowAchievements()
            => Show(() => AchievementsScreen.Build(host, ui.Layout, content, profiles,
                ShowPersonalAchievements, ShowFleetAchievements, ShowHangar), ShowHangar);

        void ShowPersonalAchievements()
            => Show(() => AchievementsScreen.Personal(host, ui.Layout, profiles, ShowAchievements), ShowAchievements);

        void ShowFleetAchievements()
            => Show(() => AchievementsScreen.Fleet(host, ui.Layout, content, profiles,
                id => ShowShipStats(id, ShowFleetAchievements), ShowAchievements), ShowAchievements);

        void ShowShipDetail(int shipId)
            => Show(() => ShipDetailScreen.Build(host, ui.Layout, content, profiles, shipId,
                back: ShowHangar,
                upgrade: () => { profiles.TryUpgrade(shipId); ShowShipDetail(shipId); },
                addToDeck: () => ShowReplaceSlot(shipId),
                openStyle: () => ShowShipStyle(shipId),
                openStats: () => ShowShipStats(shipId, () => ShowShipDetail(shipId))), ShowHangar);

        void ShowShipStats(int shipId, Action back)
            => Show(() => ShipStatsScreen.Build(host, ui.Layout, content, profiles, shipId, () => back()), back);

        /// <param name="tried">A cosmetic the player only looks at, 0 = none.</param>
        void ShowShipStyle(int shipId, CosmeticSlot slot = CosmeticSlot.Paint, int tried = 0, bool fade = true)
            => Show(() => ShipStyleScreen.Build(host, ui.Layout, content, profiles, shipId, slot, tried,
                showSlot: next => ShowShipStyle(shipId, next, fade: false),
                choose: id => ChooseCosmetic(shipId, slot, id),
                buy: () => BuyCosmetic(shipId, slot, tried),
                back: () => ShowShipDetail(shipId)), () => ShowShipDetail(shipId), fade);

        void ChooseCosmetic(int shipId, CosmeticSlot slot, int id)
        {
            bool owned = profiles.Mastery.Owns(shipId, id);
            if (owned) profiles.Mastery.TryEquip(shipId, slot, id);
            ShowShipStyle(shipId, slot, owned ? 0 : id, fade: false);
        }

        void BuyCosmetic(int shipId, CosmeticSlot slot, int id)
        {
            if (profiles.Mastery.TryBuy(shipId, id))
            {
                var item = profiles.Mastery.Get(id);
                analytics?.Track("cosmetic_bought", ("ship", shipId), ("cosmetic", item.key), ("cores", item.cores));
            }
            ShowShipStyle(shipId, slot, fade: false);
        }

        void ShowReplaceSlot(int shipId)
            => Show(() => ReplaceSlotScreen.Build(host, ui.Layout, content, profiles, shipId,
                back: () => ShowShipDetail(shipId),
                chooseSlot: slot => { profiles.TrySetDeckSlot(slot, shipId); ShowHangar(); }), () => ShowShipDetail(shipId));

        // ---- Settings ----

        /// <summary>
        /// Opens over the hangar or a battle and returns there. A battle waits meanwhile:
        /// its runner only advances while the battle's screen is on.
        /// </summary>
        void ShowSettings(bool inMatch)
        {
            var (from, fromBack) = (screen, back);
            Action leaveSettings = inMatch ? () => Show(from, fromBack) : (Action)ShowHangar;
            Show(() => SettingsScreen.Build(host, ui.Layout, content, profiles, SetLanguage, SetShipArtStyle, ToggleOption,
                toggleReminders: reminders == null ? null : (UnityAction)ToggleReminders,
                replayTips: inMatch ? null : (UnityAction)ReplayTips,
                back: () => leaveSettings()), leaveSettings);
        }

        void SetLanguage(string language)
        {
            profiles.SetLanguage(language);
            analytics?.Track("language", ("language", language));
            Redraw();
        }

        void SetShipArtStyle(ShipArtStyle style)
        {
            if (profiles.Profile.shipArtStyle == style) return;
            profiles.SetShipArtStyle(style);
            ApplyStyle();
            Redraw();
        }

        void ApplyStyle()
        {
            var style = profiles.Profile.shipArtStyle;
            content.SetShipArtStyle(style);
            ui.ApplyStyle(style);
        }

        void ToggleOption(GameOption option)
        {
            profiles.Toggle(option);
            Options.Apply(profiles);
            bool on = profiles.IsOn(option);
            analytics?.Track("option", ("option", option), ("on", on));
            // Let the player feel what has just been switched on.
            if (on && option == GameOption.Sound) Sfx.Click();
            else if (on && option == GameOption.Vibration) Haptics.Heavy();
            else if (on && option == GameOption.Shake) Juice.Shake(14f);
            Redraw();
        }

        void ReplayTips()
        {
            profiles.ForgetTips();
            ShowHangar();
        }

        // ---- Daily ----

        void ShowDaily()
        {
            RefreshDay();
            Show(() => DailyScreen.Build(host, ui.Layout, content, profiles, ShowGiftCalendar, ShowDailyChallenge,
                ClaimGift, StartDailyDuel, ShowHangar), ShowHangar);
        }

        void ShowGiftCalendar()
        {
            RefreshDay();
            Show(() => DailyScreen.Calendar(host, ui.Layout, profiles, ClaimGift, ShowDaily), ShowDaily);
        }

        void ShowDailyChallenge()
        {
            RefreshDay();
            Show(() => DailyScreen.Challenge(host, ui.Layout, content, profiles, StartDailyDuel, ShowDaily), ShowDaily);
        }

        void ClaimGift()
        {
            // Midnight may have passed on the open screen: the gift is then the new day's.
            RefreshDay();
            int day = profiles.Daily.GiftDay;
            if (profiles.Daily.TryClaimGift()) analytics?.Track("gift_claimed", ("gift_day", day + 1));
            ShowDaily();
        }

        // ---- Reminders ----

        /// <summary>
        /// Asks once, in the hangar after a duel: the player has just had their fun. The system
        /// shows its own dialog only a time or two in a lifetime, so it follows a "yes" to ours.
        /// </summary>
        void AskAboutReminders()
        {
            if (reminders == null || !reminders.ShouldAsk || tip != null) return;
            ShowNotice(Loc.Tr("reminder.tag"), Loc.Tr("reminder.ask"), Loc.Tr("reminder.ask.body"),
                () => reminders.TurnOn(on => TrackReminders(on, "ask")),
                Loc.Tr("reminder.yes"), Loc.Tr("reminder.no"),
                () => { reminders.TurnOff(); TrackReminders(false, "ask"); });
        }

        void ToggleReminders()
        {
            if (reminders.On)
            {
                reminders.TurnOff();
                TrackReminders(false, "settings");
                Redraw();
                return;
            }
            reminders.TurnOn(on =>
            {
                TrackReminders(on, "settings");
                Redraw();
                if (!on) ShowNotice(Loc.Tr("reminder.tag"), Loc.Tr("reminder.blocked"), Loc.Tr("reminder.blocked.body"), reminders.OpenSettings, Loc.Tr("reminder.settings"), Loc.Tr("reminder.no"));
            });
        }

        void TrackReminders(bool on, string where) => analytics?.Track("reminders_choice", ("on", on), ("where", where));

        void RefreshDay()
        {
            profiles.Refresh(out bool newDay, out bool newSeason);
            if (newSeason) analytics?.Track("season_start", ("season", profiles.Season.State.number), ("trophies", profiles.Profile.trophies), ("last_peak", profiles.Season.State.report.peak));
            if (!newDay) return;
            var s = profiles.Daily.State;
            analytics?.Track("day_start", ("days_since_install", s.day - s.firstDay), ("active_days", s.activeDays), ("trophies", profiles.Profile.trophies));
        }

        // ---- Match ----
        // "Back" never drops a duel: until it is over, it opens the settings, and "back" again returns.

        void StartDuel()
            => FindRival(() => MatchSession.Ranked(content, profiles, Guid.NewGuid().GetHashCode()),
                () => Loc.Tr("hangar.league", profiles.LeagueName), ShowHangar);

        /// <summary>Starts without a search: the rival of the day is the same for everyone.</summary>
        void StartDailyDuel()
        {
            RefreshDay();
            var session = MatchSession.Daily(content, profiles);
            if (session == null) ShowDaily();
            else StartMatch(session);
        }

        void StartWeekendDuel() => StartWeekendDuel(ShowSeason);

        void StartWeekendDuel(Action cancel)
        {
            RefreshDay();
            if (!profiles.Weekend.Active) ShowSeason(); // the weekend ended on the open screen
            else FindRival(() => MatchSession.Weekend(content, profiles, Guid.NewGuid().GetHashCode()),
                () => WeekendText.Name(profiles.Weekend.Rule), cancel);
        }

        /// <summary>Until the rival is found there is no duel yet, so "back" simply cancels the search.</summary>
        /// <param name="find">Makes the duel; null if it is no longer available.</param>
        /// <param name="where">Names the league or the event.</param>
        void FindRival(Func<MatchSession> find, Func<string> where, Action cancel)
        {
            var search = new Matchmaking(() =>
            {
                RefreshDay(); // midnight may have passed meanwhile
                return find();
            });
            Show(() => MatchmakingScreen.Build(host, ui.Layout, content, profiles, search, where(), cancel, () =>
            {
                if (search.Session == null) cancel();
                else StartMatch(search.Session);
            }), () =>
            {
                if (search.Session == null) cancel();
                else ShowSettings(true);
            });
        }

        void StartMatch(MatchSession session)
        {
            analytics?.Track("match_start", ("mode", session.Mode), ("trophies", profiles.Profile.trophies));
            ShowDraft(session, new FleetArrival());
        }

        void TrackMatchEnd(MatchSession session)
        {
            var rewards = session.Rewards;
            analytics?.Track("match_end", ("mode", session.Mode), ("outcome", session.Match.Outcome), ("rounds", session.Match.Round), ("surrendered", session.Match.Surrendered), ("trophies", profiles.Profile.trophies));
            foreach (int id in rewards.NewShips) analytics?.Track("ship_unlocked", ("ship", id));
            if (rewards.NewCommanderLevel > 0) analytics?.Track("commander_level", ("level", rewards.NewCommanderLevel));
            foreach (int id in rewards.MasteredShips) analytics?.Track("mastery_level", ("ship", id), ("level", profiles.Mastery.Level(id)));
            if (rewards.SeasonLevel > 0) analytics?.Track("season_level", ("season", profiles.Season.State.number), ("level", rewards.SeasonLevel));
            if (rewards.WeekendGoal > 0) analytics?.Track("weekend_goal", ("rule", profiles.Weekend.Rule.key), ("wins", rewards.WeekendGoal));
            foreach (var quest in rewards.CompletedQuests) analytics?.Track("quest_completed", ("quest", quest.kind));
            if (rewards.ChestOpened) analytics?.Track("quest_chest_opened");
            foreach (var unlock in rewards.Achievements)
                analytics?.Track("achievement_unlocked", ("achievement", unlock.Achievement.key), ("tier", unlock.Tier), ("ship", unlock.Ship));
        }

        /// <param name="arrival">The fleets as they were before this round; the rival may have made its first pick since.</param>
        void ShowDraft(MatchSession session, FleetArrival arrival)
        {
            arrival.Deploy(session.Match.Lineup());
            ShowOffers(session, arrival);
            string counterDamage = WeekendText.Factor(session.Config.CounterBonusPercent);
            arrival.Paused = ShowTip(Tutorial.Draft, Loc.Tr("tut.draft.title"), Loc.Tr("tut.draft.body", session.Config.PicksPerRound, counterDamage), () => arrival.Paused = false);
        }

        /// <summary>From here to the end of the battle the field stays on: no fades between the picks.</summary>
        void ShowOffers(MatchSession session, FleetArrival arrival, bool fade = true)
            => Show(() => DraftScreen.Build(host, ui.Layout, content, session, arrival, arena, profiles.LeagueName, () => ShowSettings(true),
                () => AskToSurrender(session, hold => arrival.Paused = hold, () =>
                {
                    BattleScreen.PlayMatchEnd(session.Match.Outcome);
                    ShowResult(session);
                }), slot =>
            {
                session.Pick(slot);
                Haptics.Light();
                bool ready = session.Match.Phase == MatchPhase.Battle;
                arrival.Drafting = !ready;
                arrival.Deploy(ready ? session.Match.Battle : session.Match.Lineup());
                if (ready) ShowBattle(session, arrival);
                else ShowOffers(session, arrival, false);
            }), () => ShowSettings(true), fade);

        void ShowBattle(MatchSession session, FleetArrival arrival)
        {
            var runner = new BattleRunner(session);
            Show(() => BattleScreen.Build(host, ui.Layout, session, runner, content, arrival, arena, profiles.LeagueName, () => ShowSettings(true),
                () => AskToSurrender(session, hold => runner.Paused = hold), () => ShowResult(session)), () => ShowSettings(true), false);
            runner.Paused = ShowTip(Tutorial.Battle, Loc.Tr("tut.battle.title"), Loc.Tr("tut.battle.body"), () => runner.Paused = false);
        }

        /// <param name="hold">Makes the duel wait for the answer.</param>
        /// <param name="then">After a "yes". A battle needs none: its runner finds the match finished and ends as usual.</param>
        void AskToSurrender(MatchSession session, Action<bool> hold, Action then = null)
        {
            if (!session.Match.CanSurrender) return; // the last explosions are still on
            hold(true);
            ShowNotice(Loc.Tr("surrender.tag"), Loc.Tr("surrender.ask"), Loc.Tr("surrender.ask.body"),
                () => { session.Surrender(); hold(false); then?.Invoke(); },
                Loc.Tr("surrender.yes"), Loc.Tr("surrender.no"),
                () => hold(false));
        }

        void ShowResult(MatchSession session)
        {
            if (session.Finished) TrackMatchEnd(session);
            UnityAction again = StartDuel;
            if (session.Mode == MatchMode.DailyDuel) again = profiles.Daily.DuelAttemptsLeft > 0 ? StartDailyDuel : null;
            else if (session.Mode == MatchMode.Weekend) again = profiles.Weekend.Active ? StartWeekendDuel : null;
            Action toHangar = () => { ShowHangar(); AskAboutReminders(); };
            Show(() => ResultScreen.Build(host, ui.Layout, content, session, profiles,
                nextRound: () =>
                {
                    var arrival = new FleetArrival(session.Match.Lineup());
                    session.NextRound();
                    ShowDraft(session, arrival);
                },
                toHangar: () => toHangar(),
                again: again), session.Finished ? toHangar : () => ShowSettings(true));
            ShowTip(Tutorial.Result, Loc.Tr("tut.result.title"), Loc.Tr("tut.result.body", session.Config.StartingLives));
        }

        // ---- Mechanics ----

        /// <param name="back">Where the system's "back" leads: as a rule, the same as the screen's own button.</param>
        void Show(Action build, Action back, bool fade = true)
        {
            screen = build;
            this.back = back;
            tip = null;
            scroll = 1f;
            Clear();
            screen();
            if (fade) Fade.Play(host);
        }

        /// <summary>Android's back button or gesture: closes the open tip, else leaves the screen.</summary>
        void Back()
        {
            var go = tip != null ? () => closeTip() : back;
            if (go == null) return;
            Sfx.Click();
            go();
        }

        /// <summary>Draws the same screen again after a resize, rotation or selection change.</summary>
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
            ShowNotice(Loc.Tr("tut.tag"), title, body, () =>
            {
                profiles.MarkTipSeen(id);
                onDismiss?.Invoke();
            });
            return true;
        }

        /// <param name="no">Text of a second button, which makes the notice a question.</param>
        void ShowNotice(string tag, string title, string body, Action onDismiss, string yes = null, string no = null, Action onNo = null)
        {
            tip = () => closeTip = Coach.Show(host, tag, title, body, () =>
            {
                tip = null;
                onDismiss();
            }, yes, no, () =>
            {
                tip = null;
                onNo?.Invoke();
            });
            tip();
        }
    }
}
