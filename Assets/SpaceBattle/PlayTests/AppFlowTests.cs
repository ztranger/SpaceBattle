using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;
using SpaceBattle.Core.Ships;
using SpaceBattle.Data;
using SpaceBattle.Game;
using SpaceBattle.Game.Services;
using SpaceBattle.Game.UI;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;
using Object = UnityEngine.Object;

namespace SpaceBattle.PlayTests
{
    /// <summary>Plays the app through its real buttons, on an in-memory save.</summary>
    public class AppFlowTests
    {
        sealed class FakeDevice : INotificationService
        {
            public bool Permits, SettingsOpened;
            public int Planned;

            public void RequestPermission(Action<bool> done) => done(Permits);
            public void OpenSettings() => SettingsOpened = true;
            public void Replace(IReadOnlyList<(DateTime time, string title, string body)> notifications) => Planned = notifications.Count;
        }

        GameObject root;
        UiRoot ui;
        GameContent content;
        ProfileService profiles;
        string languageBefore;
        DateTime now;
        FakeDevice device;
        Keyboard keyboard;
        InputSettings.BackgroundBehavior focusBefore;
        InputSettings.EditorInputBehaviorInPlayMode editorInputBefore;
        int timesLeft; // how often "back" has led out of the app

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // The app boots itself in Play Mode on the real save; these tests use their own.
            foreach (var app in Object.FindObjectsByType<AppRoot>(FindObjectsSortMode.None)) Object.Destroy(app.gameObject);
            yield return null;

            languageBefore = Loc.Language;
            Time.captureDeltaTime = 0.1f; // run battles faster than real time
            Application.targetFrameRate = -1; // the app has set its own limit
            content = GameContent.Load();
            now = DateTime.Now;
            profiles = new ProfileService(new InMemorySaveStore(), content.Db, content.Balance, () => now);
            root = new GameObject("Test App");
            ui = UiRoot.Create(root.transform);
            ui.enabled = false; // the tests play the role of the screen
            Turn(ScreenLayout.Portrait);
            device = new FakeDevice();
            timesLeft = 0;

            // Without Game view focus, Input System can disable a keyboard as soon as it is added.
            // Set the focus policy first so queued Escape events reach the game in batch mode too.
            focusBefore = InputSystem.settings.backgroundBehavior;
            editorInputBefore = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();

            new ScreenRouter(ui, content, profiles, reminders: new Reminders(profiles, device), leave: () => timesLeft++).ShowHangar();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = 0f;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = focusBefore;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInputBefore;
            Application.targetFrameRate = -1;
            Loc.SetLanguage(languageBefore);
            Object.Destroy(root);
            yield return null;
        }

        void Turn(ScreenLayout layout, float extraHeight = 0)
        {
            var size = layout.DesignSize();
            size.y += extraHeight;
            ui.ApplySafeArea(new Rect(Vector2.zero, size), size.x, size.y);
            Assert.AreEqual(layout, ui.Layout);
            Assert.AreEqual(size, ui.Host.rect.size);
        }

        /// <summary>Turns the screen both ways and checks that it still shows the text and fits.</summary>
        void TurnAround(string text)
        {
            var before = ui.Layout;
            foreach (var (layout, extra) in new[] { (ScreenLayout.Landscape, 0), (ScreenLayout.Landscape, 360),
                         (ScreenLayout.Portrait, 0), (ScreenLayout.Portrait, 284), (before, 0) })
            {
                Turn(layout, extra);
                Assert.IsTrue(Shows(text), $"'{text}' is lost in {layout}");
                EverythingFits();
            }
        }

        void EverythingFits()
        {
            var corners = new Vector3[4];
            foreach (var graphic in ui.Host.GetComponentsInChildren<Graphic>())
            {
                var scroll = graphic.GetComponentInParent<ScrollRect>();
                if (scroll != null && graphic.rectTransform != scroll.viewport) continue;
                if (graphic.GetComponentInParent<BattleView>() != null && !(graphic is BattleView)) continue;
                graphic.rectTransform.GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    Vector2 p = ui.Host.InverseTransformPoint(corner);
                    var area = ui.Host.rect;
                    bool inside = p.x > area.xMin - 1f && p.x < area.xMax + 1f && p.y > area.yMin - 1f && p.y < area.yMax + 1f;
                    var text = graphic as Text;
                    Assert.IsTrue(inside, $"{graphic.name} '{(text != null ? text.text : "")}' is off screen in {ui.Layout}");
                }
            }
        }

        bool Shows(string text) => root.GetComponentsInChildren<Text>().Any(t => t.text == text);

        bool ShowsWithRivalName(Func<string, string> text) => content.RivalNames.Any(name => Shows(text(name)));

        IEnumerator Click(string text)
        {
            var button = root.GetComponentsInChildren<Button>().FirstOrDefault(b => b.interactable && b.GetComponentsInChildren<Text>().Any(t => t.text == text));
            Assert.IsNotNull(button, $"No active button '{text}' on screen");
            button.onClick.Invoke();
            yield return null;
        }

        /// <summary>Presses the button and waits until a rival is found and the draft begins.</summary>
        IEnumerator StartDuel(string button = "hangar.start_duel")
        {
            yield return Click(Loc.Tr(button));
            for (int frame = 0; ui.Host.Find("Radar") != null; frame++)
            {
                Assert.Less(frame, 60, "No rival was found");
                yield return null;
            }
            yield return null;
        }

        IEnumerator ClickSettings()
        {
            var button = root.GetComponentsInChildren<Button>().FirstOrDefault(b => b.transform.Find(nameof(MenuSprite.Settings)) != null);
            Assert.IsNotNull(button, "No way to the settings on screen");
            button.onClick.Invoke();
            yield return null;
        }

        /// <summary>The system's "back" as Android sends it: the key goes down and up within one frame.</summary>
        IEnumerator PressBack()
        {
            Assert.IsTrue(keyboard.enabled, "Input System disabled the test keyboard before Escape could be sent.");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
        }

        IEnumerator DismissTip(string titleKey)
        {
            Assert.IsTrue(Shows(Loc.Tr(titleKey)), $"Expected the tip '{titleKey}'");
            yield return Click(Loc.Tr("common.ok"));
            Assert.IsFalse(Shows(Loc.Tr("tut.tag")), "The tip should close");
        }

        Button[] OfferButtons() => ui.Host.Find("Offers").GetComponentsInChildren<Button>();

        bool MyTurn => ui.Host.Find("Offers").GetComponent<CanvasGroup>().blocksRaycasts;

        IEnumerator WaitForMyTurn()
        {
            for (int frame = 0; !MyTurn; frame++)
            {
                Assert.Less(frame, 40, "The enemy never ended its turn");
                yield return null;
            }
        }

        /// <summary>Takes the first offer until the battle is on.</summary>
        IEnumerator Draft(bool waitForArrival = true)
        {
            for (int pick = 0; pick < 4 && !Shows(Loc.Tr("hangar.your_fleet")); pick++)
            {
                yield return WaitForMyTurn();
                OfferButtons()[0].onClick.Invoke();
                yield return null;
            }
            if (waitForArrival)
                for (int frame = 0; frame < 20; frame++) yield return null; // two seconds
        }

        IEnumerator WaitForBattleToEnd()
        {
            for (int frame = 0; frame < 400; frame++)
            {
                if (!Shows(Loc.Tr("hangar.your_fleet"))) yield break;
                yield return null;
            }
            Assert.Fail("The battle never reached the result screen");
        }

        [UnityTest]
        public IEnumerator FirstMatchFromHangarToRewards([Values] ScreenLayout layout)
        {
            Turn(layout);
            yield return DismissTip("tut.hangar.title");
            yield return StartDuel();
            yield return DismissTip("tut.draft.title");

            for (int round = 1; round <= 8; round++)
            {
                Assert.IsTrue(Shows(Loc.Tr("draft.tag", round)), $"Expected the draft of round {round}");
                yield return Draft();
                Assert.IsTrue(Shows(Loc.Tr("battle.tag", round)), "Drafting should lead to the battle");
                Assert.IsTrue(ShowsWithRivalName(name => name), "The rival is called by name");
                Assert.IsTrue(Shows(profiles.Profile.name), "And so is the player");

                if (round == 1)
                {
                    var battle = root.GetComponentInChildren<BattleView>().Battle;
                    Assert.AreEqual(0, battle.Ticks, "The battle must wait for the tip");
                    yield return DismissTip("tut.battle.title");
                    // The last pick must still be visible after closing the tip.
                    Assert.AreEqual(0, battle.Ticks);
                    for (int frame = 0; frame < 25 && battle.Ticks == 0; frame++) yield return null;
                    Assert.Greater(battle.Ticks, 0);
                }

                yield return WaitForBattleToEnd();
                if (round == 1) yield return DismissTip("tut.result.title");
                if (Shows(Loc.Tr("result.match_over"))) break;

                if (Shows(Loc.Tr("result.round_won")))
                {
                    Assert.IsTrue(ShowsWithRivalName(name => Loc.Tr("result.rival_life_lost", round, name)));
                    Assert.IsTrue(ShowsWithRivalName(name => Loc.Tr("result.rival_comeback", name)));
                }
                Assert.AreEqual(0, profiles.Profile.credits, "No rewards before the match is over");
                yield return Click(Loc.Tr("result.next_round"));
            }

            Assert.IsTrue(Shows(Loc.Tr("result.match_over")));
            var p = profiles.Profile;
            int match = p.trophies > 0 ? content.Balance.winCredits : content.Balance.lossCredits;
            Assert.AreEqual(match + profiles.Daily.QuestsDone * content.Balance.questCredits, p.credits);
            Assert.IsTrue(Shows(Loc.Tr("result.credits")));
            Assert.IsTrue(Shows("+" + match), "The result shows the credits granted for the duel");
            Assert.IsTrue(Shows(Loc.Tr("result.trophies")));
            Assert.IsTrue(Shows(p.trophies.ToString("+0;-0;0")));
            Assert.IsTrue(Shows(Loc.Tr("result.points")));
            if (p.trophies > 0) Assert.IsTrue(Shows(Loc.Tr("result.win")));
            TurnAround(Loc.Tr("result.match_over"));
            Assert.AreEqual(15, p.tutorialSeen);

            yield return Click(Loc.Tr("common.to_hangar"));
            Assert.IsTrue(Shows(Loc.Tr("hangar.title")));
            Assert.IsFalse(Shows(Loc.Tr("tut.tag")), "Tips are shown once");
        }

        [UnityTest]
        public IEnumerator TiedRoundEndsInADrawOnlyWhenBothFleetsRunOutOfLives([Values] bool equalLives)
        {
            yield return DismissTip("tut.hangar.title");
            profiles.Profile.tutorialSeen = 15;
            yield return StartDuel();
            int lives = content.Balance.startingLives;
            for (int round = 1; round <= lives; round++)
            {
                yield return Draft(waitForArrival: false);
                // Resolve both fleets on the same tick, optionally giving the player a first-round lead.
                bool tie = equalLives || round > 1;
                foreach (var ship in root.GetComponentInChildren<BattleView>().Battle.Ships)
                    if (tie || !ship.Ally) ship.PendingDamage = ship.Health;
                yield return WaitForBattleToEnd();
                if (round == lives) break;
                if (tie)
                {
                    Assert.IsTrue(Shows(Loc.Tr("result.round_draw")));
                    Assert.IsTrue(Shows(Loc.Tr("result.draw_note")));
                    Assert.IsTrue(ShowsWithRivalName(name => Loc.Tr("result.draw_draft", name)));
                    Assert.IsFalse(Shows(Loc.Tr("result.change")));
                    if (round == 1) TurnAround(Loc.Tr("result.round_draw"));
                }
                yield return Click(Loc.Tr("result.next_round"));
            }

            Assert.IsTrue(Shows(Loc.Tr("result.match_over")));
            Assert.IsTrue(Shows(Loc.Tr("result.change")));
            Assert.IsTrue(Shows(equalLives ? "0 : 0" : "1 : 0"));
            Assert.AreEqual(equalLives, Shows(Loc.Tr("result.draw_final")));
            TurnAround(Loc.Tr(equalLives ? "result.draw" : "result.win"));
            yield return StartDuel("result.again");
            Assert.IsTrue(Shows(Loc.Tr("draft.tag", 1)));
        }

        IEnumerator WaitForRival()
        {
            for (int frame = 0; !Shows(Loc.Tr("search.found")); frame++)
            {
                Assert.Less(frame, 40, "No rival was found");
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator ARivalIsSoughtForAFewSecondsBeforeTheDuel([Values] ScreenLayout layout)
        {
            Turn(layout);
            yield return DismissTip("tut.hangar.title");
            profiles.Profile.tutorialSeen = 15;
            float start = Time.time;
            yield return Click(Loc.Tr("hangar.start_duel"));
            TurnAround(Loc.Tr("search.title"));
            Assert.IsFalse(ShowsWithRivalName(name => name));

            yield return WaitForRival();
            Assert.IsTrue(ShowsWithRivalName(name => name));
            Assert.IsFalse(Shows(Loc.Tr("search.cancel")), "The duel is on");
            string rival = content.RivalNames.First(Shows);
            TurnAround(rival);
            yield return PressBack();
            Assert.IsTrue(Shows(Loc.Tr("settings.title")), "Back does not drop the duel");
            float opened = Time.time;
            for (int frame = 0; frame < 30; frame++) yield return null;
            yield return PressBack();
            start += Time.time - opened;
            Assert.IsTrue(Shows(Loc.Tr("search.found")), "The screen waits while the settings are open");

            for (int frame = 0; !Shows(Loc.Tr("draft.tag", 1)); frame++)
            {
                Assert.Less(frame, 40, "The duel never began");
                yield return null;
            }
            Assert.That(Time.time - start, Is.InRange(3f, 5.5f));
            Assert.IsTrue(Shows(rival), "The duel is with the rival that was found");
        }

        [UnityTest]
        public IEnumerator TheSearchForARivalIsCancelledAtNoCost()
        {
            yield return DismissTip("tut.hangar.title");
            profiles.Profile.tutorialSeen = 15;
            profiles.Profile.trophies = 100;
            foreach (bool system in new[] { false, true })
            {
                yield return Click(Loc.Tr("hangar.start_duel"));
                if (system) yield return PressBack();
                else yield return Click(Loc.Tr("search.cancel"));
                for (int frame = 0; frame < 60; frame++) yield return null; // longer than any search
                Assert.IsTrue(Shows(Loc.Tr("hangar.title")));
                Assert.AreEqual(100, profiles.Profile.trophies);
            }

            now = new DateTime(2027, 1, 2); // Saturday
            yield return Click(Loc.Tr("hangar.daily"));
            yield return Click(Loc.Tr("common.back"));
            if (Shows(Loc.Tr("season.report_tag"))) yield return Click(Loc.Tr("common.ok"));
            yield return Click(Loc.Tr("hangar.league", profiles.LeagueName));
            yield return Click(Loc.Tr("weekend.start"));
            yield return Click(Loc.Tr("search.cancel"));
            Assert.IsTrue(Shows(Loc.Tr("weekend.title")), "Cancel returns to where the search was started");
            yield return Click(Loc.Tr("weekend.title"));
            yield return Click(Loc.Tr("weekend.start"));
            yield return Click(Loc.Tr("search.cancel"));
            TurnAround(Loc.Tr("weekend.goal", profiles.Weekend.Goals[0]));
        }

        IEnumerator PlayToTheEnd()
        {
            for (int round = 1; round <= 8; round++)
            {
                yield return Draft();
                yield return WaitForBattleToEnd();
                if (Shows(Loc.Tr("result.match_over"))) yield break;
                yield return Click(Loc.Tr("result.next_round"));
            }
            Assert.Fail("The match never ended");
        }

        [UnityTest]
        public IEnumerator AnotherDuelStartsFromTheResult()
        {
            yield return DismissTip("tut.hangar.title");
            profiles.Profile.tutorialSeen = 15;
            yield return StartDuel();
            yield return PlayToTheEnd();
            yield return StartDuel("result.again");
            Assert.IsTrue(Shows(Loc.Tr("draft.tag", 1)));
        }

        [UnityTest]
        public IEnumerator TodayGivesAGiftAndTheDailyDuel()
        {
            yield return DismissTip("tut.hangar.title");
            profiles.Profile.tutorialSeen = 15;
            yield return Click(Loc.Tr("hangar.daily"));
            TurnAround(Loc.Tr("daily.title"));

            int gift = content.Balance.giftCredits[0];
            yield return Click(Loc.Tr("daily.take"));
            Assert.AreEqual(gift, profiles.Profile.credits);
            TurnAround(Loc.Tr("daily.gift_tomorrow"));

            int attempts = content.Balance.dailyDuelAttempts;
            yield return Click(Loc.Tr("daily.duel_start"));
            for (int attempt = 1; attempt <= attempts; attempt++)
            {
                Assert.AreEqual(attempts - attempt, profiles.Daily.DuelAttemptsLeft);
                yield return PlayToTheEnd();
                Assert.AreEqual(0, profiles.Profile.trophies, "The lent fleet does not earn trophies");
                TurnAround(Loc.Tr("result.match_over"));
                if (attempt < attempts) yield return Click(Loc.Tr("result.try_again"));
            }
            Assert.IsFalse(Shows(Loc.Tr("result.try_again")));

            yield return Click(Loc.Tr("common.to_hangar"));
            yield return Click(Loc.Tr("hangar.daily"));
            TurnAround(Loc.Tr("daily.duel_over"));
        }

        [UnityTest]
        public IEnumerator DailyDetailsKeepGiftsAndAttemptsSeparate()
        {
            yield return DismissTip("tut.hangar.title");
            var daily = profiles.Daily;
            var p = profiles.Profile;
            p.daily.giftCount = daily.GiftDays - 1;
            int credits = p.credits, cores = p.cores, attempts = daily.DuelAttemptsLeft;
            var gift = daily.Gift(daily.GiftDay);
            yield return Click(Loc.Tr("hangar.daily"));
            yield return Click(Loc.Tr("daily.duel"));
            TurnAround(Loc.Tr("hangar.your_fleet"));
            Assert.IsTrue(Shows(Loc.Tr("battle.enemy")));
            yield return PressBack();
            Assert.AreEqual(attempts, daily.DuelAttemptsLeft);

            yield return Click(Loc.Tr("daily.gift"));
            TurnAround(Loc.Tr("daily.day", daily.GiftDays));
            Assert.AreEqual(credits, p.credits);
            Assert.AreEqual(cores, p.cores);
            yield return Click(Loc.Tr("daily.claim", Loc.Tr("reward.credits_cores", gift.Credits, gift.Cores)));
            TurnAround(Loc.Tr("daily.gift_tomorrow"));
            Assert.AreEqual(credits + gift.Credits, p.credits);
            Assert.AreEqual(cores + gift.Cores, p.cores);
            Assert.IsFalse(Shows(Loc.Tr("daily.take")));
            yield return Click(Loc.Tr("daily.gift"));
            TurnAround(Loc.Tr("daily.gift_tomorrow"));
            now = now.AddDays(1);
            yield return Click(Loc.Tr("common.back"));
            Assert.AreEqual(0, daily.GiftDay);
            Assert.IsTrue(Shows(Loc.Tr("daily.take")));
        }

        [UnityTest]
        public IEnumerator DailyQuestsShowTheChestAndRefreshAtMidnight()
        {
            yield return DismissTip("tut.hangar.title");
            var daily = profiles.Daily;
            foreach (var quest in daily.State.quests) quest.progress = quest.target;
            daily.State.duelAttempts = content.Balance.dailyDuelAttempts;
            int credits = profiles.Profile.credits, cores = profiles.Profile.cores;
            yield return Click(Loc.Tr("hangar.daily"));
            TurnAround(Loc.Tr("daily.chest_open"));
            Assert.IsFalse(Shows(Loc.Tr("daily.duel_start")));
            yield return Click(Loc.Tr("daily.duel"));
            TurnAround(Loc.Tr("daily.duel_over"));
            Assert.AreEqual(credits, profiles.Profile.credits);
            Assert.AreEqual(cores, profiles.Profile.cores);
            now = now.AddDays(1);
            yield return PressBack();
            TurnAround(Loc.Tr("daily.chest"));
            Assert.AreEqual(0, daily.QuestsDone);
            Assert.IsTrue(Shows(Loc.Tr("daily.duel_start")));
        }

        [UnityTest]
        public IEnumerator LeagueOverviewKeepsDetailsOneTapAway()
        {
            yield return DismissTip("tut.hangar.title");
            now = new DateTime(2026, 12, 29);
            yield return Click(Loc.Tr("hangar.league", profiles.LeagueName));
            int silver = content.Balance.leagueTrophies[1];
            TurnAround(Loc.Tr("league.next", silver, League.Name(silver, content.Balance)));
            Assert.IsFalse(Shows(Loc.Tr("cmd.tile_level", 1)));

            yield return Click(Loc.Tr("league.all"));
            TurnAround(Loc.Tr("season.end"));
            yield return PressBack();
            yield return Click(Loc.Tr("season.rewards"));
            TurnAround(Loc.Tr("cmd.tile_level", profiles.Season.MaxLevel));
            yield return Click(Loc.Tr("common.back"));
            yield return Click(Loc.Tr("weekend.title"));
            TurnAround(Loc.Tr("weekend.goal", profiles.Weekend.Goals[0]));
            Assert.IsFalse(Shows(Loc.Tr("weekend.start")));

            profiles.Profile.trophies = content.Balance.leagueTrophies[League.Count - 1];
            yield return PressBack();
            TurnAround(Loc.Tr("league.highest"));
            yield return PressBack();
            Assert.IsTrue(Shows(Loc.Tr("hangar.title")));
        }

        [UnityTest]
        public IEnumerator TheSeasonLeadsToTheWeekendEventAndEndsWithAReport()
        {
            yield return DismissTip("tut.hangar.title");
            profiles.Profile.tutorialSeen = 15;
            now = new DateTime(2026, 12, 29); // a Tuesday of season 1
            yield return Click(Loc.Tr("hangar.daily"));
            yield return Click(Loc.Tr("common.back"));
            yield return Click(Loc.Tr("hangar.season", 1, 0));
            TurnAround(Loc.Tr("weekend.closed"));

            now = new DateTime(2027, 1, 2); // Saturday
            yield return Click(Loc.Tr("common.back"));
            TurnAround(Loc.Tr("hangar.title"));
            yield return Click(Loc.Tr("hangar.league", profiles.LeagueName));
            TurnAround(Loc.Tr("weekend.title"));
            yield return StartDuel("weekend.start");
            yield return PlayToTheEnd();
            Assert.AreEqual(0, profiles.Profile.trophies);
            Assert.AreEqual(Shows(Loc.Tr("result.win")) ? 1 : 0, profiles.Weekend.Wins);
            TurnAround(Loc.Tr("result.match_over"));
            yield return StartDuel("result.again");
            yield return PlayToTheEnd();

            profiles.Profile.trophies = 1500;
            now = now.AddDays(content.Balance.seasonDays);
            yield return Click(Loc.Tr("common.to_hangar"));
            string title = Loc.Tr("season.report_title", 1);
            TurnAround(title);
            Assert.AreEqual(profiles.Season.AfterReset(1500), profiles.Profile.trophies);
            yield return Click(Loc.Tr("common.ok"));
            Assert.IsFalse(Shows(title));
            yield return Click(Loc.Tr("hangar.daily"));
            yield return Click(Loc.Tr("common.back"));
            Assert.IsFalse(Shows(title), "The report is shown once");
        }

        [UnityTest]
        public IEnumerator RemindersAreOfferedAfterADuelAndSwitchedInTheSettings()
        {
            yield return DismissTip("tut.hangar.title");
            profiles.Profile.tutorialSeen = 15;
            yield return StartDuel();
            yield return PlayToTheEnd();
            yield return Click(Loc.Tr("common.to_hangar"));
            Assert.IsFalse(Shows(Loc.Tr("reminder.ask")), "Too early to ask a new player");

            profiles.Profile.daily.activeDays = content.Balance.reminderActiveDays;
            yield return StartDuel();
            yield return PlayToTheEnd();
            yield return Click(Loc.Tr("common.to_hangar"));
            TurnAround(Loc.Tr("reminder.ask"));
            yield return Click(Loc.Tr("reminder.yes")); // the phone refuses
            Assert.IsFalse(Shows(Loc.Tr("reminder.ask")));
            Assert.AreEqual(0, device.Planned);

            yield return ClickSettings();
            yield return Click(Loc.Tr("settings.reminders"));
            TurnAround(Loc.Tr("reminder.blocked"));
            yield return Click(Loc.Tr("reminder.settings"));
            Assert.IsTrue(device.SettingsOpened);
            device.Permits = true;
            yield return Click(Loc.Tr("settings.reminders"));
            TurnAround(Loc.Tr("settings.reminders"));
            Assert.IsTrue(profiles.Reminders.On);
            Assert.AreEqual(content.Balance.reminderDays.Length, device.Planned);
            yield return Click(Loc.Tr("settings.reminders"));
            Assert.IsFalse(profiles.Reminders.On);
            Assert.AreEqual(0, device.Planned);
        }

        [UnityTest]
        public IEnumerator ALookIsTriedOnBoughtAndFliesInBattle()
        {
            yield return DismissTip("tut.hangar.title");
            profiles.Profile.tutorialSeen = 15;
            var paint = content.Balance.cosmetics.First(c => c.slot == CosmeticSlot.Paint && c.cores > 0);
            string name = Loc.Tr("cosmetic." + paint.key), buy = Loc.Tr("style.buy");

            yield return Click(Loc.Tr("ship.0.name"));
            yield return Click(Loc.Tr("style.open"));
            TurnAround(Loc.Tr("style.paint"));
            yield return Click(name);
            TurnAround(Loc.Tr("style.earn"));
            Assert.IsNull(profiles.Mastery.Equipped(0, CosmeticSlot.Paint), "Trying a look on is free and changes nothing");

            profiles.Profile.cores = paint.cores;
            yield return Click(name);
            TurnAround(buy);
            yield return Click(buy);
            Assert.AreEqual(0, profiles.Profile.cores);
            Assert.AreSame(paint, profiles.Mastery.Equipped(0, CosmeticSlot.Paint));
            TurnAround(Loc.Tr("style.equipped"));

            yield return Click(Loc.Tr("common.back"));
            yield return Click(Loc.Tr("common.back"));
            foreach (int id in profiles.Profile.deck) profiles.Profile.ships[id].paint = 1;
            foreach (int id in profiles.Profile.deck) profiles.Profile.ships[id].bought = 1;
            yield return StartDuel();
            yield return Draft();
            var view = root.GetComponentInChildren<BattleView>();
            var hulls = view.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < hulls.Length; i++)
                Assert.AreEqual(view.Battle.Ships[i].Ally ? 1f : 0f, hulls[i].material.GetVector("_Paint").w, "Only the player's ships are painted");
        }

        [UnityTest]
        public IEnumerator ShipStylePreviewsTrailsAndCancelsWithoutSpending()
        {
            yield return DismissTip("tut.hangar.title");
            var trail = content.Balance.cosmetics.First(c => c.slot == CosmeticSlot.Trail && c.cores > 0);
            string name = Loc.Tr("cosmetic." + trail.key);
            profiles.Profile.cores = trail.cores;
            yield return Click(Loc.Tr("ship.0.name"));
            yield return Click(Loc.Tr("style.open"));
            yield return Click(Loc.Tr("style.trail"));
            yield return Click(name);
            TurnAround(Loc.Tr("style.preview", Loc.Tr("cosmetic.trail", name)));
            Assert.IsTrue(Shows(Loc.Tr("style.equipped")));
            Assert.IsTrue(Shows(Loc.Tr("style.or_free", trail.masteryLevel)));
            yield return Click(Loc.Tr("style.cancel"));
            Assert.IsNull(profiles.Mastery.Equipped(0, CosmeticSlot.Trail));
            Assert.AreEqual(trail.cores, profiles.Profile.cores);
            Assert.IsFalse(Shows(Loc.Tr("style.buy")));
            yield return Click(name);
            yield return Click(Loc.Tr("style.buy"));
            TurnAround(name);
            Assert.AreSame(trail, profiles.Mastery.Equipped(0, CosmeticSlot.Trail));
            Assert.AreEqual(0, profiles.Profile.cores);
            yield return Click(Loc.Tr("cosmetic.stock"));
            Assert.IsNull(profiles.Mastery.Equipped(0, CosmeticSlot.Trail));
            yield return Click(name);
            Assert.AreSame(trail, profiles.Mastery.Equipped(0, CosmeticSlot.Trail));
        }

        [UnityTest]
        public IEnumerator ShipStyleShowsUnlockConditionsAndKeepsTheChosenTab()
        {
            yield return DismissTip("tut.hangar.title");
            var paint = content.Balance.cosmetics.First(c => c.slot == CosmeticSlot.Paint && c.masteryLevel > 0 && c.cores == 0);
            var trail = content.Balance.cosmetics.First(c => c.slot == CosmeticSlot.Trail && c.commanderLevel > 0);
            yield return Click(Loc.Tr("ship.0.name"));
            yield return Click(Loc.Tr("style.open"));
            yield return Click(Loc.Tr("cosmetic." + paint.key));
            TurnAround(Loc.Tr("style.mastery_only", paint.masteryLevel));
            Assert.IsFalse(Shows(Loc.Tr("style.buy")));
            yield return Click(Loc.Tr("style.trail"));
            Assert.IsFalse(Shows(Loc.Tr("style.cancel")));
            yield return Click(Loc.Tr("cosmetic." + trail.key));
            TurnAround(Loc.Tr("style.commander_only", trail.commanderLevel));
            Assert.IsFalse(Shows(Loc.Tr("style.buy")));
            yield return PressBack();
            Assert.IsTrue(Shows(Loc.Tr("stats.open")));
            Assert.IsNull(profiles.Mastery.Equipped(0, CosmeticSlot.Trail));
        }

        [UnityTest]
        public IEnumerator ShipStyleHandlesSeasonRewardsAndMaxMastery()
        {
            yield return DismissTip("tut.hangar.title");
            var all = content.Balance.cosmetics;
            var current = profiles.Season.Look;
            var previous = all.Last(c => c.season > 0 && c != current);
            string name = Loc.Tr("cosmetic." + previous.key);
            profiles.Profile.ships[0].xp = 10000;
            yield return Click(Loc.Tr("ship.0.name"));
            yield return Click(Loc.Tr("style.open"));
            Assert.IsFalse(Shows(name));
            Assert.IsTrue(Shows(Loc.Tr("cmd.max")));
            yield return Click(Loc.Tr("cosmetic." + current.key));
            TurnAround(Loc.Tr("style.season_only"));
            yield return Click(Loc.Tr("common.back"));
            profiles.Season.State.looks |= 1 << Array.IndexOf(all, previous);
            yield return Click(Loc.Tr("style.open"));
            var gallery = ui.Host.GetComponentInChildren<ScrollRect>();
            Assert.Greater(gallery.content.rect.height, gallery.viewport.rect.height);
            gallery.verticalNormalizedPosition = 0;
            yield return Click(name);
            TurnAround(name);
            Assert.AreSame(previous, profiles.Mastery.Equipped(0, CosmeticSlot.Paint));
            Assert.AreEqual(0, ui.Host.GetComponentInChildren<ScrollRect>().verticalNormalizedPosition, .01f);
        }

        [UnityTest]
        public IEnumerator TurningTheScreenKeepsTheTipOpenUntilItIsRead()
        {
            TurnAround(Loc.Tr("tut.hangar.title"));
            Assert.IsFalse(profiles.HasSeenTip(0));
            yield return DismissTip("tut.hangar.title");
            TurnAround(Loc.Tr("hangar.title"));
            Assert.IsFalse(Shows(Loc.Tr("tut.tag")), "A read tip does not come back");
        }

        [UnityTest]
        public IEnumerator TurningTheScreenInAMatchChangesNothingInIt()
        {
            profiles.Profile.tutorialSeen = 15;
            yield return DismissTip("tut.hangar.title");
            yield return StartDuel();

            // The first button is the first offer: turning must not deal a new hand.
            var offers = Offers();
            TurnAround(Loc.Tr("draft.tag", 1));
            CollectionAssert.AreEqual(offers, Offers());
            yield return Draft();

            var battle = root.GetComponentInChildren<BattleView>().Battle;
            for (int i = 0; i < 20; i++) yield return null;
            int ticks = battle.Ticks;
            Assert.Greater(ticks, 0);
            ui.ApplySafeArea(new Rect(0, 0, 1080, 2204), 1080, 2340);
            var field = root.GetComponentInChildren<BattleView>().rectTransform;
            Assert.AreEqual(150, -field.anchoredPosition.y);
            Assert.AreEqual(36, ui.Host.rect.height + field.anchoredPosition.y - field.rect.height);
            Assert.AreSame(battle, field.GetComponent<BattleView>().Battle);
            TurnAround(Loc.Tr("hangar.your_fleet"));
            Assert.AreSame(battle, root.GetComponentInChildren<BattleView>().Battle);
            Assert.AreEqual(ticks, battle.Ticks);
            float perFrame = 0.1f * content.Balance.ticksPerSecond;
            for (int i = 0; i < 5; i++) yield return null;
            Assert.That(battle.Ticks - ticks, Is.InRange((int)(perFrame * 4f), (int)(perFrame * 5f) + 1), "Only one screen drives the battle");

            for (int frame = 0; Shows(Loc.Tr("hangar.your_fleet")); frame++)
            {
                Assert.Less(frame, 400, "The battle never reached the result screen");
                Turn(frame % 2 == 0 ? ScreenLayout.Landscape : ScreenLayout.Portrait);
                yield return null;
            }
            TurnAround(Loc.Tr("result.round_over"));
            yield return Click(Loc.Tr("result.next_round"));
            Assert.IsTrue(Shows(Loc.Tr("draft.tag", 2)));
        }

        string[] Offers() => OfferButtons().Select(b => b.GetComponentInChildren<Text>().text).ToArray();

        [UnityTest]
        public IEnumerator TheSidesPickInTurnsAndTheirShipsFlyInFromBeyondTheScreen([Values] ScreenLayout layout)
        {
            Turn(layout);
            yield return DismissTip("tut.hangar.title");
            profiles.Profile.tutorialSeen = 15;
            yield return StartDuel();

            var view = root.GetComponentInChildren<BattleView>();
            var first = view.Battle;
            Assert.AreEqual(0, first.AliveCount(true));
            Assert.Greater(first.AliveCount(false), 0, "The enemy goes first");
            Assert.IsTrue(Shows(Loc.Tr("draft.rival_turn")));
            foreach (var hull in view.GetComponentsInChildren<Image>()) Assert.IsFalse(OnScreen(hull));
            OfferButtons()[0].onClick.Invoke();
            Assert.AreSame(first, root.GetComponentInChildren<BattleView>().Battle, "It is not the player's turn yet");

            yield return WaitForMyTurn();
            Assert.IsTrue(Shows(Loc.Tr("draft.pick_n", 1, content.Balance.picksPerRound)));
            for (int frame = 0; frame < 10; frame++) yield return null;
            foreach (var hull in view.GetComponentsInChildren<Image>()) Assert.IsTrue(OnField(hull));

            Time.captureDeltaTime = 0.001f; // see the first moment of the flight
            OfferButtons()[0].onClick.Invoke();
            yield return null;
            Assert.IsFalse(MyTurn, "The enemy answers");
            view = root.GetComponentInChildren<BattleView>();
            Assert.Greater(view.Battle.AliveCount(true), 0);
            var hulls = view.GetComponentsInChildren<Image>();
            for (int i = 0; i < hulls.Length; i++)
                if (view.Battle.Ships[i].Ally) Assert.IsFalse(OnScreen(hulls[i]), $"Ship {i} must start beyond the edge");

            Time.captureDeltaTime = 0.1f;
            while (!Shows(Loc.Tr("hangar.your_fleet")))
            {
                yield return WaitForMyTurn();
                OfferButtons()[0].onClick.Invoke();
                yield return null;
            }
            var battle = root.GetComponentInChildren<BattleView>().Battle;
            for (int frame = 0; frame < 5; frame++) yield return null;
            Assert.AreEqual(0, battle.Ticks, "The battle must wait for the ships");
            Turn(layout == ScreenLayout.Portrait ? ScreenLayout.Landscape : ScreenLayout.Portrait);
            for (int frame = 0; frame < 20; frame++) yield return null;
            Assert.Greater(battle.Ticks, 0);
            foreach (var hull in root.GetComponentInChildren<BattleView>().GetComponentsInChildren<Image>()) Assert.IsTrue(OnField(hull));
        }

        // The game view of the editor may be smaller than the design, so the field is not all on screen here.
        static bool OnField(Image hull) => ((RectTransform)hull.transform.parent).rect.Contains(hull.transform.localPosition);

        bool OnScreen(Image hull)
        {
            var canvas = (RectTransform)ui.transform;
            return canvas.rect.Contains(canvas.InverseTransformPoint(hull.transform.position));
        }

        [UnityTest]
        public IEnumerator TallPhoneShowsTheWholeCollectionAboveTheLaunchButton()
        {
            yield return DismissTip("tut.hangar.title");
            var original = root.GetComponentInChildren<ScrollRect>();
            float height = original.viewport.rect.height;
            original.verticalNormalizedPosition = 0.4f;
            ui.ApplySafeArea(new Rect(0, 0, 1080, 2204), 1080, 2340);
            yield return null;
            var list = root.GetComponentInChildren<ScrollRect>();
            Assert.AreEqual(height + 284, list.viewport.rect.height, 0.01f);
            Assert.AreEqual(list.viewport.rect.height, list.content.rect.height, 0.01f);
            var launch = (RectTransform)ui.Host.Find(nameof(MenuSprite.Launch));
            Assert.AreEqual(46, ui.Host.rect.height + launch.anchoredPosition.y - launch.rect.height, 0.01f);
            Assert.Less(-list.viewport.anchoredPosition.y + list.viewport.rect.height, -launch.anchoredPosition.y);
            EverythingFits();

            Turn(ScreenLayout.Portrait);
            yield return null;
            Assert.AreEqual(0.4f, root.GetComponentInChildren<ScrollRect>().verticalNormalizedPosition, 0.01f);
        }

        [UnityTest]
        public IEnumerator TurningTheScreenKeepsThePlaceInTheCollection()
        {
            yield return DismissTip("tut.hangar.title");
            root.GetComponentInChildren<ScrollRect>().verticalNormalizedPosition = 0.4f;
            Turn(ScreenLayout.Landscape); // everything fits here, there is nothing to scroll
            yield return null;
            Turn(ScreenLayout.Portrait);
            yield return null;
            Assert.AreEqual(0.4f, root.GetComponentInChildren<ScrollRect>().verticalNormalizedPosition, 0.01f);
        }

        [UnityTest]
        public IEnumerator ShipStatisticsExplainTheFirstDuelAndShowItsResults()
        {
            yield return DismissTip("tut.hangar.title");
            int id = profiles.Profile.deck[0];
            var stats = profiles.Achievements.Stats(id);
            yield return Click(Loc.Tr($"ship.{id}.name"));
            yield return Click(Loc.Tr("stats.open"));
            TurnAround(Loc.Tr("stats.first_duel"));
            Assert.IsFalse(Shows("0%"), "A ship with no duels has no win rate yet");
            yield return Click(Loc.Tr("common.back"));

            stats.duels = 38;
            stats.wins = 24;
            stats.damage = 129480;
            stats.bestDamage = 10820;
            stats.kills = 426;
            stats.losses = 97;
            stats.drafted = 89;
            for (int i = 0; i < stats.paid.Length; i++) stats.paid[i] = 1;
            yield return Click(Loc.Tr("stats.open"));
            TurnAround("63%");
            Assert.IsFalse(Shows(Loc.Tr("stats.empty")));
            foreach (string value in new[] { "38", "24", "129 480", "10 820", "426", "97" })
                Assert.IsTrue(Shows(value), value);
            var nearest = ui.Host.GetComponentsInChildren<Image>().Single(image => image.name == nameof(MenuSprite.Active));
            Assert.IsTrue(nearest.GetComponentsInChildren<Text>().Any(t => t.text == Loc.Tr("achievement.ship_wins")));
            yield return PressBack();
            Assert.IsTrue(Shows(Loc.Tr("stats.open")));
        }

        [UnityTest]
        public IEnumerator ShipStatisticsKeepLargeTotalsAndCompletedGoals()
        {
            yield return DismissTip("tut.hangar.title");
            var service = profiles.Achievements;
            int id = profiles.Profile.deck[0];
            var stats = service.Stats(id);
            stats.damage = 9876543210L;
            stats.duels = stats.wins = stats.kills = stats.drafted = 100000;
            for (int i = 0; i < stats.paid.Length; i++) stats.paid[i] = service.OfShip[i].Tiers;
            yield return Click(Loc.Tr("hangar.achievements"));
            yield return Click(Loc.Tr("ach.fleet"));
            yield return Click(Loc.Tr($"ship.{id}.name"));
            TurnAround("9 876 543 210");
            Assert.IsTrue(Shows("100%"));
            int total = service.OfShip.Sum(a => a.Tiers);
            Assert.IsTrue(Shows(Loc.Tr("daily.progress", total, total)));
            Assert.AreEqual(service.OfShip.Count, ui.Host.GetComponentsInChildren<Text>().Count(t => t.text == Loc.Tr("ach.done")));
            Assert.IsFalse(ui.Host.GetComponentsInChildren<Image>().Any(image => image.name == nameof(MenuSprite.Active)));
            yield return Click(Loc.Tr("common.back"));
            Assert.IsTrue(Shows(Loc.Tr("ach.fleet")));
        }

        [UnityTest]
        public IEnumerator AchievementsShowProgressAndLeadToShipStats()
        {
            yield return DismissTip("tut.hangar.title");
            var service = profiles.Achievements;
            var p = profiles.Profile;
            int ownTotal = service.All.Sum(a => a.Tiers);
            int ship = p.deck[0];
            var stats = service.Stats(ship);
            int wins = Array.FindIndex(content.Balance.achievements, a => a.metric == AchievementMetric.Wins);
            int kills = Array.FindIndex(content.Balance.shipAchievements, a => a.metric == AchievementMetric.Kills);
            p.career.wins = service.All[wins].targets[1] - 1;
            p.career.paid[wins] = 1;
            stats.kills = service.OfShip[kills].targets[0];
            stats.paid[kills] = 1;
            yield return Click(Loc.Tr("hangar.achievements"));
            TurnAround(Loc.Tr("achievement.wins"));
            Assert.IsTrue(Shows(Loc.Tr("daily.progress", 2, service.TiersTotal)));
            Assert.IsTrue(Shows(Loc.Tr("ach.tiers", 1, ownTotal)));
            Assert.IsTrue(Shows(Loc.Tr("ach.tiers", 1, service.TiersTotal - ownTotal)));

            yield return Click(Loc.Tr("ach.personal"));
            TurnAround(Loc.Tr("achievement.days"));
            stats.kills = service.OfShip[kills].targets[1] - 1;
            yield return PressBack();
            string name = Loc.Tr($"ship.{ship}.name");
            TurnAround(name + " · " + Loc.Tr("achievement.ship_kills"));
            yield return Click(Loc.Tr("ach.fleet"));
            TurnAround(name);
            yield return Click(name);
            TurnAround(Loc.Tr("stats.achievements"));
            yield return PressBack();
            Assert.IsTrue(Shows(Loc.Tr("ach.fleet")));
            yield return Click(Loc.Tr("common.back"));
            Assert.IsTrue(Shows(Loc.Tr("ach.title")));
            yield return PressBack();
            Assert.IsTrue(Shows(Loc.Tr("hangar.title")));
        }

        [UnityTest]
        public IEnumerator AchievementsDistinguishPendingAndCompleteGoals()
        {
            yield return DismissTip("tut.hangar.title");
            var p = profiles.Profile;
            var service = profiles.Achievements;
            p.daily.activeDays = 100;
            int cores = p.cores;
            yield return Click(Loc.Tr("hangar.achievements"));
            TurnAround(Loc.Tr("ach.pending"));
            Assert.AreEqual(0, service.TiersPaid);
            Assert.AreEqual(cores, p.cores);
            yield return Click(Loc.Tr("common.back"));

            for (int i = 0; i < service.All.Count; i++) p.career.paid[i] = service.All[i].Tiers;
            foreach (var ship in p.ships)
                for (int i = 0; i < service.OfShip.Count; i++) ship.paid[i] = service.OfShip[i].Tiers;
            yield return Click(Loc.Tr("hangar.achievements"));
            TurnAround(Loc.Tr("ach.complete"));
            Assert.IsFalse(Shows(Loc.Tr("ach.closest")));
            Assert.IsTrue(Shows(Loc.Tr("daily.progress", service.TiersTotal, service.TiersTotal)));
        }

        [UnityTest]
        public IEnumerator CommanderPathShowsTheNextRewardAndTheLastLevel()
        {
            yield return DismissTip("tut.hangar.title");
            var b = content.Balance;
            yield return Click(Loc.Tr("hangar.commander"));
            TurnAround(Loc.Tr("cmd.first_bonus", b.commanderBonusPerLevel));
            Assert.IsFalse(Shows(Loc.Tr("cmd.tile_level", 2)));
            yield return Click(Loc.Tr("common.back"));

            profiles.Profile.commanderXp = 4 * b.commanderXpPerLevel - 10;
            profiles.Profile.commanderPaid = profiles.CommanderLevel;
            yield return Click(Loc.Tr("hangar.commander"));
            TurnAround(Loc.Tr("cmd.xp_to_next", 10, 5));
            Assert.IsTrue(Shows(Loc.Tr("cmd.reward", 5)));
            Assert.IsTrue(Shows(Loc.Tr("cmd.bonus", profiles.CommanderBonusPercent)));
            yield return Click(Loc.Tr("cmd.rewards"));
            TurnAround(Loc.Tr("cmd.tile_level", b.maxCommanderLevel));
            Assert.IsTrue(Shows(Loc.Tr("cmd.paid")));
            Assert.IsTrue(Shows(Loc.Tr("cmd.next")));
            yield return PressBack();
            Assert.IsTrue(Shows(Loc.Tr("cmd.title")));
            yield return PressBack();

            profiles.Profile.commanderXp = b.maxCommanderLevel * b.commanderXpPerLevel;
            profiles.Profile.commanderPaid = b.maxCommanderLevel;
            yield return Click(Loc.Tr("hangar.commander"));
            TurnAround(Loc.Tr("cmd.max"));
            Assert.IsTrue(Shows(Loc.Tr("cmd.reward", b.maxCommanderLevel)));
            Assert.IsFalse(Shows(Loc.Tr("cmd.earn")));
            yield return Click(Loc.Tr("cmd.rewards"));
            Assert.IsFalse(Shows(Loc.Tr("cmd.next")));
            yield return Click(Loc.Tr("common.back"));
            TurnAround(Loc.Tr("cmd.complete"));
        }

        [UnityTest]
        public IEnumerator ShipCardShowsUpgradeAndDeckState()
        {
            yield return DismissTip("tut.hangar.title");
            int id = profiles.Profile.deck[0];
            var def = content.Db.GetById(id);
            int cost = profiles.UpgradeCost(id);
            profiles.Profile.credits = cost;
            yield return Click(Loc.Tr($"ship.{id}.name"));
            TurnAround(Loc.Tr("detail.in_deck"));
            Assert.IsFalse(Shows(Loc.Tr("detail.add_to_deck")));
            Assert.IsTrue(Shows(Loc.Tr("detail.squad", def.SquadSize)));
            Assert.IsTrue(Shows(Loc.Tr("detail.strong")));
            Assert.IsTrue(Shows(Loc.Tr("detail.weak")));
            Assert.IsNotNull(ui.Host.Find("ShipSummary/Preview/Ship"));
            var current = ShipStats.FromArchetype(def, 1, 0, content.Balance.perLevelPercent, 0);
            var next = ShipStats.FromArchetype(def, 2, 0, content.Balance.perLevelPercent, 0);
            Assert.IsTrue(Shows("+" + (next.Health - current.Health)));
            Assert.IsTrue(Shows("+" + (next.Damage - current.Damage)));

            yield return Click(Loc.Tr("detail.upgrade", 2));
            Assert.AreEqual(0, profiles.Profile.credits);
            Assert.IsTrue(Shows(Loc.Tr("cmd.level", 2, content.Balance.maxShipLevel)));
            Assert.IsTrue(Shows(next.Health.ToString()));
            TurnAround(Loc.Tr("detail.short", profiles.UpgradeCost(id)));
            var upgrade = ui.Host.GetComponentsInChildren<Text>().Single(t => t.text == Loc.Tr("detail.upgrade", 3));
            Assert.IsFalse(upgrade.GetComponentInParent<Button>().interactable);
        }

        [UnityTest]
        public IEnumerator ShipCardShowsUnlockProgressAndMaxLevel()
        {
            yield return DismissTip("tut.hangar.title");
            var ship = content.Db.Ships.First(s => !profiles.IsUnlocked(s.Id));
            string name = Loc.Tr($"ship.{ship.Id}.name");
            profiles.Profile.peakTrophies = ship.UnlockTrophies - 1;
            yield return Click(name);
            TurnAround(Loc.Tr("detail.locked", ship.UnlockTrophies));
            Assert.IsTrue(Shows(Loc.Tr("daily.progress", profiles.Profile.peakTrophies, ship.UnlockTrophies)));
            Assert.AreEqual(1, ui.Host.GetComponentsInChildren<Button>().Length, "Only Back is available before unlock");
            yield return PressBack();

            profiles.Profile.peakTrophies = ship.UnlockTrophies;
            profiles.Profile.levels[ship.Id] = content.Balance.maxShipLevel;
            yield return Click(name);
            TurnAround(Loc.Tr("cmd.max"));
            Assert.IsTrue(Shows(Loc.Tr("detail.add_to_deck")));
            Assert.IsTrue(Shows(Loc.Tr("style.open")));
            Assert.IsTrue(Shows(Loc.Tr("stats.open")));
            Assert.IsFalse(ui.Host.GetComponentsInChildren<Text>().Any(t => t.text.StartsWith("+")));
        }

        [UnityTest]
        public IEnumerator ReplaceSlotShowsTheIncomingShipAndPreservesTheDeckOnBack()
        {
            yield return DismissTip("tut.hangar.title");
            var profile = profiles.Profile;
            int[] original = profile.deck.ToArray();
            var incoming = content.Db.GetById(4);
            profile.levels[incoming.Id] = 3;
            string name = Loc.Tr($"ship.{incoming.Id}.name");
            yield return Click(name);
            yield return Click(Loc.Tr("detail.add_to_deck"));
            TurnAround(Loc.Tr("replace.incoming"));
            Assert.IsTrue(Shows(name));
            Assert.IsTrue(Shows(Loc.Tr("replace.summary", Loc.Tr("role.escort"), 3, incoming.SquadSize)));
            Assert.IsTrue(Shows(Loc.Tr("replace.reserve")));
            var preview = ui.Host.Find("ShipSummary/Preview/Ship").GetComponent<Image>();
            Assert.AreSame(content.Looks[incoming.Id].sprite, preview.sprite);
            var cards = ui.Host.Find("Deck").GetComponentsInChildren<Button>();
            Assert.AreEqual(original.Length, cards.Length);
            for (int i = 0; i < original.Length; i++)
            {
                string member = Loc.Tr($"ship.{original[i]}.name");
                Assert.IsTrue(cards[i].GetComponentsInChildren<Text>().Any(t => t.text == member), member);
            }
            yield return PressBack();
            Assert.IsTrue(Shows(Loc.Tr("detail.add_to_deck")));
            CollectionAssert.AreEqual(original, profile.deck);
        }

        [UnityTest]
        public IEnumerator ReplaceSlotOnlyChangesTheChosenPosition()
        {
            yield return DismissTip("tut.hangar.title");
            var profile = profiles.Profile;
            profile.deck = new[] { 2, 0, 3, 1 };
            profile.levels[3] = 5;
            yield return Click(Loc.Tr("ship.4.name"));
            yield return Click(Loc.Tr("detail.add_to_deck"));
            TurnAround(Loc.Tr("cmd.tile_level", 5));
            Turn(ScreenLayout.Landscape);
            yield return Click(Loc.Tr("ship.3.name"));
            CollectionAssert.AreEqual(new[] { 2, 0, 4, 1 }, profile.deck);
            Assert.AreEqual(5, profile.levels[3]);
            Assert.IsTrue(Shows(Loc.Tr("hangar.title")));
        }

        [UnityTest]
        public IEnumerator CollectionScreensLeadWhereTheySay()
        {
            yield return DismissTip("tut.hangar.title");
            profiles.Profile.credits = content.Balance.upgradeCostPerLevel;

            string ship = Loc.Tr("ship.4.name");
            yield return Click(ship);
            TurnAround(ship);
            yield return Click(Loc.Tr("detail.upgrade", 2));
            Assert.AreEqual(2, profiles.Profile.levels[4]);
            Assert.AreEqual(0, profiles.Profile.credits);

            yield return Click(Loc.Tr("detail.add_to_deck"));
            yield return Click(Loc.Tr("common.back"));
            Assert.IsTrue(Shows(Loc.Tr("detail.add_to_deck")), "Back returns to the same ship");
            yield return Click(Loc.Tr("detail.add_to_deck"));
            TurnAround(Loc.Tr("replace.title"));
            yield return Click(Loc.Tr("ship.0.name"));
            CollectionAssert.AreEqual(new[] { 4, 1, 2, 3 }, profiles.Profile.deck);
            Assert.IsTrue(Shows(Loc.Tr("hangar.title")));

            yield return Click(Loc.Tr("hangar.commander"));
            TurnAround(Loc.Tr("cmd.title"));
            yield return Click(Loc.Tr("common.back"));

            yield return Click(Loc.Tr("hangar.achievements"));
            TurnAround(Loc.Tr("ach.title"));
            yield return Click(Loc.Tr("common.back"));

            yield return Click(ship);
            yield return Click(Loc.Tr("stats.open"));
            TurnAround(Loc.Tr("stats.achievements"));
            yield return Click(Loc.Tr("common.back"));
            Assert.IsTrue(Shows(Loc.Tr("stats.open")), "Back returns to the same ship");
            yield return Click(Loc.Tr("common.back"));

        }

        [UnityTest]
        public IEnumerator ShipArtSelectionUpdatesTheHangar()
        {
            yield return DismissTip("tut.hangar.title");
            foreach (var (key, style) in new[] { ("cartoon", ShipArtStyle.Cartoon),
                ("realistic", ShipArtStyle.Realistic), ("classic", ShipArtStyle.Classic) })
            {
                yield return ClickSettings();
                yield return Click(Loc.Tr("settings." + key));
                TurnAround(Loc.Tr("settings.ship_art"));
                Assert.IsTrue(Shows(Loc.Tr("settings." + key + ".theme")));
                var panel = ui.Host.GetComponentsInChildren<Image>().First(image => image.name == "Panel" && image.hasBorder);
                Assert.AreEqual(style + ".Panel", panel.sprite.name);
                Assert.AreEqual(style, profiles.Profile.shipArtStyle);
                yield return Click(Loc.Tr("common.back"));
                TurnAround(Loc.Tr("hangar.start_duel"));
                string backdrop = style == ShipArtStyle.Cartoon ? "Spaceport" : style == ShipArtStyle.Realistic ? "Bridge" : "Horizon";
                Assert.IsNotNull(ui.Host.Find(backdrop));
                var displayed = ui.Host.GetComponentsInChildren<Image>().Select(image => image.sprite).ToArray();
                foreach (var ship in content.Db.Ships)
                {
                    var expected = style == ShipArtStyle.Classic ? ship.Look.sprite
                        : Resources.Load<Sprite>($"ShipArt/{style}/{ship.Look.sprite.name}");
                    Assert.IsTrue(expected != null && displayed.Contains(expected), $"{style}: {ship.name}");
                }
            }
        }

        [UnityTest]
        public IEnumerator BridgeSelectionSurvivesRotationAndOpensTheSelectedShip()
        {
            yield return DismissTip("tut.hangar.title");
            yield return ClickSettings();
            yield return Click(Loc.Tr("settings.realistic"));
            yield return Click(Loc.Tr("common.back"));
            var ship = content.Db.GetById(profiles.Profile.deck[0]);
            string name = Loc.Tr("ship." + ship.Id + ".name");
            string slot = $"{name} ×{ship.SquadSize}";
            yield return Click(slot);
            TurnAround(name.ToUpperInvariant());
            yield return Click(slot);
            Assert.IsTrue(Shows(name));
            Assert.IsTrue(Shows(Loc.Tr("stats.open")));
            yield return PressBack();
            Assert.IsTrue(Shows(name.ToUpperInvariant()));
        }

        [UnityTest]
        public IEnumerator TheHangarShowsEveryBalance()
        {
            yield return DismissTip("tut.hangar.title");
            var p = profiles.Profile;
            (p.trophies, p.credits, p.cores) = (2417, 31586, 1069);
            foreach (int balance in new[] { p.trophies, p.credits, p.cores }) TurnAround(balance.ToString());
        }

        [UnityTest]
        public IEnumerator ThePlayerChangesTheNameFromTheHangar([Values] ScreenLayout layout)
        {
            Turn(layout);
            yield return DismissTip("tut.hangar.title");
            string given = profiles.Profile.name;
            TurnAround(given);

            yield return Click(given);
            TurnAround(Loc.Tr("rename.free", 2, content.Balance.renameCores));
            NothingToSave(Loc.Tr("rename.save"));
            Type("ab");
            NothingToSave(Loc.Tr("rename.save"));
            Type("Первое Имя");
            TurnAround("Первое Имя");
            yield return PressBack();
            Assert.IsTrue(Shows(given), "Back changes nothing");

            foreach (string name in new[] { "Первое Имя", "WWWWWWWWWWWWWWWW" })
            {
                yield return Click(Loc.Tr("hangar.title"));
                Type(name);
                yield return Click(Loc.Tr("rename.save"));
                TurnAround(name);
            }

            int cost = content.Balance.renameCores;
            yield return Click(Loc.Tr("hangar.title"));
            Type("Third");
            NothingToSave(Loc.Tr("rename.buy", cost, 0));
            TurnAround(Loc.Tr("style.earn"));
            yield return Click(Loc.Tr("common.back"));
            profiles.Profile.cores = cost;
            yield return Click(Loc.Tr("hangar.title"));
            Type("Third");
            yield return Click(Loc.Tr("rename.buy", cost, cost));
            Assert.IsTrue(Shows("Third"));
            Assert.AreEqual(0, profiles.Profile.cores);

            void Type(string text) => root.GetComponentInChildren<InputField>().text = text;

            void NothingToSave(string caption)
            {
                Assert.IsTrue(Shows(caption));
                Assert.IsFalse(root.GetComponentsInChildren<Button>().Any(b => b.interactable && b.GetComponentsInChildren<Text>().Any(t => t.text == caption)));
            }
        }

        [UnityTest]
        public IEnumerator SettingsWorkAtOnceAndLeadBackToTheHangar()
        {
            yield return DismissTip("tut.hangar.title");
            yield return ClickSettings();
            TurnAround(Loc.Tr("settings.title"));

            foreach (var (name, language) in new[] { ("English", "en"), ("Русский", "ru") })
            {
                yield return Click(name);
                Assert.AreEqual(language, Loc.Language);
                TurnAround(Loc.Tr("settings.title"));
            }

            yield return Click(Loc.Tr("settings.sound"));
            yield return Click(Loc.Tr("settings.music"));
            yield return Click(Loc.Tr("settings.vibration"));
            yield return Click(Loc.Tr("settings.shake"));
            Juice.ShakeAmount = 0f;
            Juice.Shake(10f);
            Assert.AreEqual(0f, Juice.ShakeAmount);
            Assert.IsFalse(Sfx.SoundOn || Sfx.MusicOn || Haptics.On || Juice.On);

            yield return Click(Loc.Tr("settings.sound"));
            yield return Click(Loc.Tr("settings.music"));
            yield return Click(Loc.Tr("settings.vibration"));
            yield return Click(Loc.Tr("settings.shake"));
            Assert.IsTrue(Sfx.SoundOn && Sfx.MusicOn && Haptics.On && Juice.On);
            Assert.Greater(Juice.ShakeAmount, 0f, "The shake shows itself when switched on");

            yield return Click(Loc.Tr("settings.saver"));
            Assert.AreEqual(30, Application.targetFrameRate);
            yield return Click(Loc.Tr("settings.saver"));
            Assert.AreEqual(60, Application.targetFrameRate);

            yield return Click(Loc.Tr("common.back"));
            Assert.IsTrue(Shows(Loc.Tr("hangar.title")));
            yield return ClickSettings();
            yield return Click(Loc.Tr("settings.tips"));
            yield return DismissTip("tut.hangar.title");
        }

        [UnityTest]
        public IEnumerator ABattleWaitsWhileTheSettingsAreOpen([Values] ScreenLayout layout)
        {
            Turn(layout);
            yield return DismissTip("tut.hangar.title");
            profiles.Profile.tutorialSeen = 15;
            yield return StartDuel();
            yield return Draft();
            yield return null;
            var battle = root.GetComponentInChildren<BattleView>().Battle;
            int ticks = battle.Ticks;
            Assert.Greater(ticks, 0);

            yield return ClickSettings();
            Assert.IsFalse(Shows(Loc.Tr("settings.tips")), "The tips would lead out of the match");
            yield return Click(Loc.Tr("settings.cartoon"));
            for (int frame = 0; frame < 20; frame++) yield return null; // two seconds of battle
            TurnAround(Loc.Tr("settings.title"));
            yield return Click(Loc.Tr("common.back"));
            Assert.AreSame(battle, root.GetComponentInChildren<BattleView>().Battle, "Back leads to the same battle");
            var ships = root.GetComponentInChildren<BattleView>().GetComponentsInChildren<Image>().Where(i => i.name == "Ship").ToArray();
            Assert.IsNotEmpty(ships);
            foreach (var image in ships)
                Assert.AreSame(Resources.Load<Sprite>("ShipArt/Cartoon/" + image.sprite.name), image.sprite);
            Assert.LessOrEqual(battle.Ticks, ticks + 10, "The battle went on without the player");
            yield return WaitForBattleToEnd();
        }

        [UnityTest]
        public IEnumerator ADuelIsSurrenderedOnlyAfterAYes([Values] ScreenLayout layout)
        {
            Turn(layout);
            yield return DismissTip("tut.hangar.title");
            profiles.Profile.tutorialSeen = 15;
            profiles.Profile.trophies = 100;
            yield return StartDuel();
            yield return Draft();
            var battle = root.GetComponentInChildren<BattleView>().Battle;

            yield return Click(Loc.Tr("battle.surrender"));
            int ticks = battle.Ticks;
            TurnAround(Loc.Tr("surrender.ask"));
            for (int frame = 0; frame < 20; frame++) yield return null;
            Assert.AreEqual(ticks, battle.Ticks, "The battle waits for the answer");
            yield return Click(Loc.Tr("surrender.no"));
            for (int frame = 0; frame < 3; frame++) yield return null;
            Assert.Greater(battle.Ticks, ticks, "The battle goes on");

            yield return Click(Loc.Tr("battle.surrender"));
            yield return PressBack();
            Assert.IsFalse(Shows(Loc.Tr("surrender.ask")));
            Assert.IsTrue(Shows(Loc.Tr("hangar.your_fleet")), "Back means no");

            yield return Click(Loc.Tr("battle.surrender"));
            SaysYesToSurrender();
            yield return WaitForBattleToEnd();
            Assert.IsTrue(Shows(Loc.Tr("result.match_over")));
            Assert.IsTrue(Shows(Loc.Tr("result.lose")));
            Assert.IsTrue(Shows(Loc.Tr("result.surrendered", 1)));
            Assert.IsTrue(Shows(Loc.Tr("result.surrender_rewards")));
            Assert.IsFalse(Shows("+" + content.Balance.lossCredits), "A surrender pays nothing");
            Assert.AreEqual(0, profiles.Profile.credits);
            Assert.IsTrue(Shows("-" + content.Balance.lossTrophies));
            Assert.IsTrue(Shows((100 - content.Balance.lossTrophies).ToString()));
            Assert.IsTrue(Shows(Loc.Tr("result.points")));
            TurnAround(Loc.Tr("result.surrendered", 1));
            Assert.AreEqual(100 - content.Balance.lossTrophies, profiles.Profile.trophies);
        }

        /// <summary>The button that opened the question has the same text.</summary>
        void SaysYesToSurrender() => root.GetComponentsInChildren<RectTransform>().First(t => t.name == "Coach")
            .GetComponentsInChildren<Button>().First(b => b.GetComponentInChildren<Text>().text == Loc.Tr("surrender.yes")).onClick.Invoke();

        [UnityTest]
        public IEnumerator ADuelIsSurrenderedFromTheDraftToo([Values] ScreenLayout layout)
        {
            Turn(layout);
            yield return DismissTip("tut.hangar.title");
            profiles.Profile.tutorialSeen = 15;
            profiles.Profile.trophies = 100;
            yield return StartDuel();

            // The rival's turn waits for the answer too.
            Assert.IsFalse(MyTurn);
            yield return Click(Loc.Tr("battle.surrender"));
            TurnAround(Loc.Tr("surrender.ask"));
            for (int frame = 0; frame < 40; frame++) yield return null;
            Assert.IsFalse(MyTurn, "The draft waits for the answer");
            yield return PressBack();
            Assert.IsFalse(Shows(Loc.Tr("surrender.ask")));
            yield return WaitForMyTurn();
            Assert.AreEqual(100, profiles.Profile.trophies);

            var offers = Offers();
            yield return Click(Loc.Tr("battle.surrender"));
            yield return Click(Loc.Tr("surrender.no"));
            CollectionAssert.AreEqual(offers, Offers(), "The same hand is waiting");

            // In the draft of a later round, after a pick.
            yield return Draft();
            yield return WaitForBattleToEnd();
            yield return Click(Loc.Tr("result.next_round"));
            yield return WaitForMyTurn();
            OfferButtons()[0].onClick.Invoke();
            yield return null;
            yield return Click(Loc.Tr("battle.surrender"));
            SaysYesToSurrender();
            yield return null;
            Assert.IsTrue(Shows(Loc.Tr("result.match_over")));
            Assert.IsTrue(Shows(Loc.Tr("result.surrendered", 2)));
            Assert.AreEqual(100 - content.Balance.lossTrophies, profiles.Profile.trophies);
            Assert.AreEqual(0, profiles.Profile.credits);
            TurnAround(Loc.Tr("result.surrendered", 2));
        }

        [UnityTest]
        public IEnumerator SystemBackLeadsThroughTheMenuLikeTheButtons()
        {
            TurnAround(Loc.Tr("tut.hangar.title"));
            yield return PressBack();
            Assert.IsFalse(Shows(Loc.Tr("tut.tag")), "Back closes the tip first");
            Assert.IsTrue(profiles.HasSeenTip(0));
            Assert.AreEqual(0, timesLeft);

            foreach (string button in new[] { Loc.Tr("hangar.commander"), Loc.Tr("hangar.achievements"), Loc.Tr("hangar.daily"), Loc.Tr("hangar.season", 1, 0) })
            {
                yield return Click(button);
                Assert.IsFalse(Shows(Loc.Tr("hangar.title")), $"'{button}' should open a screen");
                yield return PressBack();
                Assert.IsTrue(Shows(Loc.Tr("hangar.title")), $"Back from '{button}'");
            }
            yield return ClickSettings();
            yield return PressBack();
            Assert.IsTrue(Shows(Loc.Tr("hangar.title")));

            yield return Click(Loc.Tr("ship.4.name"));
            foreach (string button in new[] { "stats.open", "style.open", "detail.add_to_deck" })
            {
                yield return Click(Loc.Tr(button));
                Assert.IsFalse(Shows(Loc.Tr("stats.open")), $"'{button}' should open a screen");
                yield return PressBack();
                Assert.IsTrue(Shows(Loc.Tr("stats.open")), $"Back from '{button}' returns to the ship");
            }
            yield return PressBack();
            Assert.IsTrue(Shows(Loc.Tr("hangar.title")));

            Assert.AreEqual(0, timesLeft);
            yield return PressBack();
            Assert.AreEqual(1, timesLeft, "Back in the hangar leaves the app");
            Assert.IsTrue(Shows(Loc.Tr("hangar.title")), "The player returns to the same place");
        }

        [UnityTest]
        public IEnumerator SystemBackNeverDropsADuel()
        {
            yield return PressBack();
            profiles.Profile.tutorialSeen = 15;
            profiles.Profile.daily.activeDays = content.Balance.reminderActiveDays;
            yield return StartDuel();

            var offers = Offers();
            yield return PressBack();
            Assert.IsTrue(Shows(Loc.Tr("settings.title")));
            yield return PressBack();
            CollectionAssert.AreEqual(offers, Offers(), "The same hand is waiting");

            yield return Draft();
            var battle = root.GetComponentInChildren<BattleView>().Battle;
            yield return PressBack();
            Assert.IsTrue(Shows(Loc.Tr("settings.title")));
            int ticks = battle.Ticks;
            for (int frame = 0; frame < 10; frame++) yield return null;
            Assert.AreEqual(ticks, battle.Ticks, "The battle waits");
            yield return PressBack();
            Assert.AreSame(battle, root.GetComponentInChildren<BattleView>().Battle);

            yield return WaitForBattleToEnd();
            Assert.IsTrue(Shows(Loc.Tr("result.round_over")));
            yield return PressBack();
            Assert.IsTrue(Shows(Loc.Tr("settings.title")));
            yield return PressBack();
            Assert.IsTrue(Shows(Loc.Tr("result.round_over")));

            yield return Click(Loc.Tr("result.next_round"));
            yield return PlayToTheEnd();
            yield return PressBack();
            Assert.IsTrue(Shows(Loc.Tr("reminder.ask")), "A finished duel leads to the hangar, as its button does");
            yield return PressBack();
            Assert.IsFalse(Shows(Loc.Tr("reminder.ask")));
            Assert.IsFalse(profiles.Reminders.On, "Back means no");
            Assert.AreEqual(0, timesLeft);
        }
    }
}
