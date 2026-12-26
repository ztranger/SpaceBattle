using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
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
            var ui = UiRoot.Create(root.transform);
            new ScreenRouter(ui.Host, content, profiles).ShowHangar();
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
        public IEnumerator FirstMatchFromHangarToRewards()
        {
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
            Assert.That(p.credits, Is.EqualTo(content.Balance.winCredits).Or.EqualTo(content.Balance.lossCredits));
            Assert.IsTrue(Shows(Loc.Tr("result.reward", p.credits, p.trophies)), "The result shows what was granted");
            Assert.AreEqual(15, p.tutorialSeen);

            yield return Click(Loc.Tr("common.to_hangar"));
            Assert.IsTrue(Shows(Loc.Tr("hangar.title")));
            Assert.IsFalse(Shows(Loc.Tr("tut.tag")), "Tips are shown once");
        }

        [UnityTest]
        public IEnumerator CollectionScreensLeadWhereTheySay()
        {
            yield return DismissTip("tut.hangar.title");
            profiles.Profile.credits = content.Balance.upgradeCostPerLevel;

            string ship = Loc.Tr("ship.4.name");
            yield return Click(ship);
            yield return Click(Loc.Tr("detail.upgrade", content.Balance.upgradeCostPerLevel, content.Balance.upgradeCostPerLevel));
            Assert.AreEqual(2, profiles.Profile.levels[4]);
            Assert.AreEqual(0, profiles.Profile.credits);

            yield return Click(Loc.Tr("detail.add_to_deck"));
            yield return Click(Loc.Tr("common.back"));
            Assert.IsTrue(Shows(Loc.Tr("detail.add_to_deck")), "Back returns to the same ship");
            yield return Click(Loc.Tr("detail.add_to_deck"));
            yield return Click(Loc.Tr("ship.0.name"));
            CollectionAssert.AreEqual(new[] { 4, 1, 2, 3 }, profiles.Profile.deck);
            Assert.IsTrue(Shows(Loc.Tr("hangar.title")));

            yield return Click(Loc.Tr("hangar.commander_strip", 1));
            Assert.IsTrue(Shows(Loc.Tr("cmd.title")));
            yield return Click(Loc.Tr("common.back"));

            string before = Loc.Language;
            yield return Click(before.ToUpper());
            Assert.AreNotEqual(before, Loc.Language);
            Assert.IsTrue(Shows(Loc.Tr("hangar.title")), "The hangar is redrawn in the new language");
        }
    }
}
