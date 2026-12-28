using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using SpaceBattle.Data;
using SpaceBattle.Game;
using SpaceBattle.Game.UI;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.PlayTests
{
    /// <summary>Plays the app through its real buttons, on an in-memory save.</summary>
    public class AppFlowTests
    {
        GameObject root;
        UiRoot ui;
        GameContent content;
        ProfileService profiles;
        string languageBefore;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // The app boots itself in Play Mode on the real save; these tests use their own.
            foreach (var app in Object.FindObjectsByType<AppRoot>(FindObjectsSortMode.None)) Object.Destroy(app.gameObject);
            yield return null;

            languageBefore = Loc.Language;
            Time.captureDeltaTime = 0.1f; // run battles faster than real time
            content = GameContent.Load();
            profiles = new ProfileService(new InMemorySaveStore(), content.Db, content.Balance);
            root = new GameObject("Test App");
            ui = UiRoot.Create(root.transform);
            ui.enabled = false; // the tests play the role of the screen
            Turn(ScreenLayout.Portrait);
            new ScreenRouter(ui, content, profiles).ShowHangar();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = 0f;
            Loc.SetLanguage(languageBefore);
            Object.Destroy(root);
            yield return null;
        }

        void Turn(ScreenLayout layout)
        {
            var size = layout.DesignSize();
            ui.ApplySafeArea(new Rect(Vector2.zero, size), size.x, size.y);
            Assert.AreEqual(layout, ui.Layout);
        }

        /// <summary>Turns the screen both ways and checks that it still shows the text and fits.</summary>
        void TurnAround(string text)
        {
            var before = ui.Layout;
            foreach (var layout in new[] { ScreenLayout.Landscape, ScreenLayout.Portrait, before })
            {
                Turn(layout);
                Assert.IsTrue(Shows(text), $"'{text}' is lost in {layout}");
                EverythingFits();
            }
        }

        void EverythingFits()
        {
            var corners = new Vector3[4];
            foreach (var graphic in ui.Host.GetComponentsInChildren<Graphic>())
            {
                if (graphic.GetComponentInParent<ScrollRect>() != null || graphic.GetComponentInParent<BattleView>() != null) continue;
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

        IEnumerator Click(string text)
        {
            var button = root.GetComponentsInChildren<Button>().FirstOrDefault(b => b.interactable && b.GetComponentsInChildren<Text>().Any(t => t.text == text));
            Assert.IsNotNull(button, $"No active button '{text}' on screen");
            button.onClick.Invoke();
            yield return null;
        }

        IEnumerator DismissTip(string titleKey)
        {
            Assert.IsTrue(Shows(Loc.Tr(titleKey)), $"Expected the tip '{titleKey}'");
            yield return Click(Loc.Tr("common.ok"));
            Assert.IsFalse(Shows(Loc.Tr("tut.tag")), "The tip should close");
        }

        IEnumerator WaitForBattleToEnd()
        {
            for (int frame = 0; frame < 400; frame++)
            {
                if (!Shows(Loc.Tr("battle.enemy"))) yield break;
                yield return null;
            }
            Assert.Fail("The battle never reached the result screen");
        }

        [UnityTest]
        public IEnumerator FirstMatchFromHangarToRewards([Values] ScreenLayout layout)
        {
            Turn(layout);
            yield return DismissTip("tut.hangar.title");
            yield return Click(Loc.Tr("hangar.start_duel"));
            yield return DismissTip("tut.draft.title");

            for (int round = 1; round <= 8; round++)
            {
                Assert.IsTrue(Shows(Loc.Tr("draft.tag", round)), $"Expected the draft of round {round}");
                for (int pick = 0; pick < 4 && !Shows(Loc.Tr("battle.enemy")); pick++)
                {
                    root.GetComponentsInChildren<Button>()[0].onClick.Invoke();
                    yield return null;
                }
                Assert.IsTrue(Shows(Loc.Tr("battle.tag", round)), "Drafting should lead to the battle");

                if (round == 1)
                {
                    var battle = root.GetComponentInChildren<BattleView>().Battle;
                    for (int i = 0; i < 10; i++) yield return null;
                    Assert.AreEqual(0, battle.Ticks, "The battle must wait for the tip");
                    yield return DismissTip("tut.battle.title");
                    yield return null;
                    Assert.Greater(battle.Ticks, 0);
                }

                yield return WaitForBattleToEnd();
                if (round == 1) yield return DismissTip("tut.result.title");
                if (Shows(Loc.Tr("result.match_over"))) break;

                Assert.AreEqual(0, profiles.Profile.credits, "No rewards before the match is over");
                yield return Click(Loc.Tr("result.next_round"));
            }

            Assert.IsTrue(Shows(Loc.Tr("result.match_over")));
            var p = profiles.Profile;
            int match = p.trophies > 0 ? content.Balance.winCredits : content.Balance.lossCredits;
            Assert.AreEqual(match + profiles.Daily.QuestsDone * content.Balance.questCredits, p.credits);
            Assert.IsTrue(Shows(Loc.Tr("result.reward", match, p.trophies)), "The result shows what was granted");
            TurnAround(Loc.Tr("result.match_over"));
            Assert.AreEqual(15, p.tutorialSeen);

            yield return Click(Loc.Tr("common.to_hangar"));
            Assert.IsTrue(Shows(Loc.Tr("hangar.title")));
            Assert.IsFalse(Shows(Loc.Tr("tut.tag")), "Tips are shown once");
        }

        IEnumerator PlayToTheEnd()
        {
            for (int round = 1; round <= 8; round++)
            {
                for (int pick = 0; pick < 4 && !Shows(Loc.Tr("battle.enemy")); pick++)
                {
                    root.GetComponentsInChildren<Button>()[0].onClick.Invoke();
                    yield return null;
                }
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
            yield return Click(Loc.Tr("hangar.start_duel"));
            yield return PlayToTheEnd();
            yield return Click(Loc.Tr("result.again"));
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
            yield return Click(Loc.Tr("daily.claim", Loc.Tr("reward.credits", gift)));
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
        public IEnumerator ALookIsTriedOnBoughtAndFliesInBattle()
        {
            yield return DismissTip("tut.hangar.title");
            profiles.Profile.tutorialSeen = 15;
            var paint = content.Balance.cosmetics.First(c => c.slot == CosmeticSlot.Paint && c.cores > 0);
            string name = Loc.Tr("cosmetic." + paint.key), buy = Loc.Tr("style.buy", paint.cores, paint.cores);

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
            yield return Click(Loc.Tr("hangar.start_duel"));
            for (int pick = 0; pick < 4 && !Shows(Loc.Tr("battle.enemy")); pick++)
            {
                root.GetComponentsInChildren<Button>()[0].onClick.Invoke();
                yield return null;
            }
            var view = root.GetComponentInChildren<BattleView>();
            var hulls = view.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < hulls.Length; i++)
                Assert.AreEqual(view.Battle.Ships[i].Ally ? 1f : 0f, hulls[i].material.GetVector("_Paint").w, "Only the player's ships are painted");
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
            yield return Click(Loc.Tr("hangar.start_duel"));

            // The first button is the first offer: turning must not deal a new hand.
            var offers = Offers();
            TurnAround(Loc.Tr("draft.tag", 1));
            CollectionAssert.AreEqual(offers, Offers());
            for (int pick = 0; pick < 4 && !Shows(Loc.Tr("battle.enemy")); pick++)
            {
                root.GetComponentsInChildren<Button>()[0].onClick.Invoke();
                yield return null;
            }

            var battle = root.GetComponentInChildren<BattleView>().Battle;
            for (int i = 0; i < 20; i++) yield return null;
            int ticks = battle.Ticks;
            Assert.Greater(ticks, 0);
            TurnAround(Loc.Tr("battle.enemy"));
            Assert.AreSame(battle, root.GetComponentInChildren<BattleView>().Battle);
            Assert.AreEqual(ticks, battle.Ticks);
            float perFrame = 0.1f * content.Balance.ticksPerSecond;
            for (int i = 0; i < 5; i++) yield return null;
            Assert.That(battle.Ticks - ticks, Is.InRange((int)(perFrame * 4f), (int)(perFrame * 5f) + 1), "Only one screen drives the battle");

            for (int frame = 0; Shows(Loc.Tr("battle.enemy")); frame++)
            {
                Assert.Less(frame, 400, "The battle never reached the result screen");
                Turn(frame % 2 == 0 ? ScreenLayout.Landscape : ScreenLayout.Portrait);
                yield return null;
            }
            TurnAround(Loc.Tr("result.round_over"));
            yield return Click(Loc.Tr("result.next_round"));
            Assert.IsTrue(Shows(Loc.Tr("draft.tag", 2)));
        }

        string[] Offers() => root.GetComponentsInChildren<Button>().Select(b => b.GetComponentInChildren<Text>().text).ToArray();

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
        public IEnumerator CollectionScreensLeadWhereTheySay()
        {
            yield return DismissTip("tut.hangar.title");
            profiles.Profile.credits = content.Balance.upgradeCostPerLevel;

            string ship = Loc.Tr("ship.4.name");
            yield return Click(ship);
            TurnAround(ship);
            yield return Click(Loc.Tr("detail.upgrade", content.Balance.upgradeCostPerLevel, content.Balance.upgradeCostPerLevel));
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

            string before = Loc.Language;
            yield return Click(before.ToUpper());
            Assert.AreNotEqual(before, Loc.Language);
            Assert.IsTrue(Shows(Loc.Tr("hangar.title")), "The hangar is redrawn in the new language");
        }
    }
}
