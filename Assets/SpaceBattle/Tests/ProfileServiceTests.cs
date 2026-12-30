using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SpaceBattle.Core.Ships;
using SpaceBattle.Data;
using SpaceBattle.Meta;

namespace SpaceBattle.Tests
{
    public class ProfileServiceTests
    {
        readonly List<ScriptableObject> assets = new List<ScriptableObject>();
        InMemorySaveStore store;
        ShipDatabase db;
        BalanceConfig balance;
        string languageBefore;

        [SetUp]
        public void SetUp()
        {
            languageBefore = Loc.Language;
            store = new InMemorySaveStore();
            balance = Create<BalanceConfig>();
            db = Create<ShipDatabase>();
            var ships = new List<ShipDefinition>();
            for (int id = 0; id < 6; id++)
            {
                var ship = Create<ShipDefinition>();
                ship.EditorInit(id, "Ship", (ShipRole)id, 1, 50, 10, 15, 20f, 9f, id == 5 ? 20 : 0, "");
                ships.Add(ship);
            }
            db.EditorSetShips(ships);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var asset in assets) UnityEngine.Object.DestroyImmediate(asset);
            assets.Clear();
            Loc.SetLanguage(languageBefore);
        }

        T Create<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            assets.Add(asset);
            return asset;
        }

        ProfileService Open() => new ProfileService(store, db, balance);

        [Test]
        public void ShipArtStyleMigratesAndPersistsIndependentlyOfProgress()
        {
            store.SetString(ProfileService.SaveKey, "{\"version\":8,\"credits\":123,\"optionsOff\":2}");
            var service = Open();
            Assert.AreEqual(ShipArtStyle.Classic, service.Profile.shipArtStyle);
            foreach (var style in new[] { ShipArtStyle.Cartoon, ShipArtStyle.Realistic, ShipArtStyle.Classic })
            {
                service.SetShipArtStyle(style);
                service = Open();
                Assert.AreEqual(style, service.Profile.shipArtStyle);
                Assert.AreEqual(123, service.Profile.credits);
                Assert.AreEqual(2, service.Profile.optionsOff);
            }
            service.Profile.shipArtStyle = (ShipArtStyle)999;
            service.Save();
            Assert.AreEqual(ShipArtStyle.Classic, Open().Profile.shipArtStyle);
        }

        [Test]
        public void FirstLaunchStartsWithDefaults()
        {
            var p = Open().Profile;
            Assert.AreEqual(ProfileMigrations.CurrentVersion, p.version);
            Assert.AreEqual(0, p.credits);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, p.deck);
            Assert.AreEqual(db.Count, p.levels.Length);
        }

        [Test]
        public void ProgressSurvivesReload()
        {
            var service = Open();
            service.GrantMatchRewards(1);
            Assert.IsTrue(service.TryUpgrade(0));
            Assert.IsTrue(service.TrySetDeckSlot(0, 4));

            var p = Open().Profile;
            Assert.AreEqual(balance.winCredits - balance.upgradeCostPerLevel, p.credits);
            Assert.AreEqual(balance.winTrophies, p.trophies);
            Assert.AreEqual(2, p.levels[0]);
            CollectionAssert.AreEqual(new[] { 4, 1, 2, 3 }, p.deck);
        }

        [TestCase("{\"version\":1,\"credits\":3")] // cut off mid-write
        [TestCase("not json")]
        [TestCase("")]
        [TestCase("{}")]
        public void UnreadableSaveFallsBackToBackup(string broken)
        {
            var service = Open();
            service.GrantMatchRewards(1); // becomes the backup
            service.GrantMatchRewards(1);
            store.SetString(ProfileService.SaveKey, broken);

            var restored = Open();
            Assert.AreEqual(balance.winCredits, restored.Profile.credits);
            Assert.AreEqual(broken, store.GetString(ProfileService.RescueKey));

            // The next save must not replace the good backup with the broken text.
            restored.Save();
            store.SetString(ProfileService.SaveKey, broken);
            Assert.AreEqual(balance.winCredits, Open().Profile.credits);
        }

        [Test]
        public void MissingSaveFallsBackToBackup()
        {
            var service = Open();
            service.GrantMatchRewards(1);
            service.GrantMatchRewards(1);
            store.Delete(ProfileService.SaveKey);
            Assert.AreEqual(balance.winCredits, Open().Profile.credits);
        }

        [Test]
        public void UnreadableSaveWithoutBackupKeepsOriginalText()
        {
            store.SetString(ProfileService.SaveKey, "not json");
            var service = Open();
            service.Save();
            Assert.AreEqual(0, service.Profile.credits);
            Assert.AreEqual("not json", store.GetString(ProfileService.RescueKey));
        }

        [Test]
        public void BrokenBackupDoesNotReplaceRescuedLiveSave()
        {
            store.SetString(ProfileService.SaveKey, "broken live");
            store.SetString(ProfileService.BackupKey, "broken backup");
            Open();
            Assert.AreEqual("broken live", store.GetString(ProfileService.RescueKey));
        }

        [Test]
        public void SaveFromNewerBuildIsLoadedAndKept()
        {
            string json = "{\"version\":99,\"credits\":70,\"futureField\":5}";
            store.SetString(ProfileService.SaveKey, json);
            var service = Open();
            service.Save();
            Assert.AreEqual(70, service.Profile.credits);
            Assert.AreEqual(ProfileMigrations.CurrentVersion, Open().Profile.version);
            Assert.AreEqual(json, store.GetString(ProfileService.RescueKey));
        }

        [Test]
        public void MigrationsRunInOrderFromTheSavedVersion()
        {
            var log = new List<string>();
            var steps = new Action<PlayerProfile>[] { _ => log.Add("1to2"), _ => log.Add("2to3"), _ => log.Add("3to4") };
            var p = new PlayerProfile { version = 2 };
            ProfileMigrations.Upgrade(p, steps);
            CollectionAssert.AreEqual(new[] { "2to3", "3to4" }, log);
            Assert.AreEqual(4, p.version);
        }

        [Test]
        public void OldShortSaveIsNormalized()
        {
            store.SetString(ProfileService.SaveKey, "{\"version\":1,\"credits\":-5,\"deck\":[0,0,1,2],\"levels\":[99,2]}");
            var p = Open().Profile;
            Assert.AreEqual(0, p.credits);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, p.deck);
            CollectionAssert.AreEqual(new[] { balance.maxShipLevel, 2, 1, 1, 1, 1 }, p.levels);
        }

        [Test]
        public void DeleteSaveRemovesEveryCopy()
        {
            store.SetString(ProfileService.SaveKey, "not json");
            var service = Open();
            service.GrantMatchRewards(1);
            service.GrantMatchRewards(1);
            ProfileService.DeleteSave(store);
            Assert.IsFalse(store.Has(ProfileService.SaveKey) || store.Has(ProfileService.BackupKey) || store.Has(ProfileService.RescueKey));
            Assert.AreEqual(0, Open().Profile.credits);
        }

        [Test]
        public void LossNeverTakesTrophiesBelowZero()
        {
            var service = Open();
            service.GrantMatchRewards(-1);
            Assert.AreEqual(0, service.Profile.trophies);
            Assert.AreEqual(balance.lossCredits, service.Profile.credits);
        }

        [Test]
        public void LockedShipCannotBeUpgradedOrDecked()
        {
            var service = Open();
            service.Profile.credits = 1000;
            Assert.IsFalse(service.TryUpgrade(5));
            Assert.IsFalse(service.TrySetDeckSlot(0, 5));
            Assert.AreEqual(1000, service.Profile.credits);
        }

        [Test]
        public void RewardsTellWhatWasUnlockedOnce()
        {
            var service = Open();
            balance.leagueTrophies = new[] { 0, 20 };
            balance.commanderXpPerLevel = 2 * (balance.commanderXpPerMatch + balance.commanderXpWinBonus);
            Assert.AreEqual(5, service.NextGoal().Ship.Id);
            Assert.AreEqual(20, service.NextGoal().Left);

            var first = service.GrantMatchRewards(1);
            CollectionAssert.IsEmpty(first.NewShips);
            Assert.IsFalse(first.NewLeague);
            Assert.AreEqual(0, first.NewCommanderLevel);
            Assert.AreEqual(0.5f, service.NextGoal().Ratio, 0.001f);

            var second = service.GrantMatchRewards(1);
            CollectionAssert.AreEqual(new[] { 5 }, second.NewShips);
            Assert.IsTrue(second.NewLeague);
            Assert.AreEqual(2, second.NewCommanderLevel);
            Assert.IsNull(service.NextGoal(), "No ships and no leagues are left");

            service.GrantMatchRewards(-1);
            var again = service.GrantMatchRewards(1);
            CollectionAssert.IsEmpty(again.NewShips);
            Assert.IsFalse(again.NewLeague, "Winning a lost league back is not news");
        }

        [Test]
        public void AfterTheLastShipTheGoalIsTheNextLeague()
        {
            var service = Open();
            balance.leagueTrophies = new[] { 0, 100, 200 };
            service.Profile.trophies = service.Profile.peakTrophies = 125;
            var goal = service.NextGoal();
            Assert.IsNull(goal.Ship);
            Assert.AreEqual(200, goal.Target);
            Assert.AreEqual(0.25f, goal.Ratio, 0.001f);
        }

        [TestCase(null)] // first launch
        [TestCase("{\"version\":9,\"credits\":123}")] // a save from before the names
        [TestCase("{\"version\":10,\"credits\":123,\"name\":\"<b>?</b>\"}")]
        public void APlayerWithoutANameIsGivenOneForGood(string save)
        {
            if (save != null) store.SetString(ProfileService.SaveKey, save);
            var service = Open();
            string name = service.Profile.name;
            Assert.IsTrue(PlayerName.IsValid(name), name);
            Assert.AreEqual(name, Open().Profile.name, "The next launch keeps it");
            Assert.AreEqual(balance.freeRenames, service.FreeRenamesLeft, "It is not a change by the player");
            Assert.AreEqual(save == null ? 0 : 123, service.Profile.credits);
        }

        [Test]
        public void TheGivenNameIsValidInEveryLanguage([Values("en", "ru")] string language)
        {
            Loc.SetLanguage(language);
            Assert.IsTrue(PlayerName.IsValid(PlayerName.Default()), PlayerName.Default());
        }

        [Test]
        public void TheNameIsChangedTwiceForFreeAndThenForCores()
        {
            var service = Open();
            Assert.AreEqual(2, balance.freeRenames);
            Assert.IsTrue(service.TryRename("  Nova   Hunter "));
            Assert.AreEqual("Nova Hunter", service.Profile.name);
            Assert.IsFalse(service.TryRename("Nova Hunter "), "The same name must not take a change");
            Assert.IsTrue(service.TryRename("Ёжик_77"));
            Assert.AreEqual(0, service.FreeRenamesLeft);
            Assert.AreEqual(balance.renameCores, service.RenameCost);

            service = Open();
            service.Profile.cores = balance.renameCores - 1;
            Assert.IsFalse(service.TryRename("Vega"));
            Assert.AreEqual(balance.renameCores - 1, service.Profile.cores);
            service.Profile.cores = balance.renameCores + 5;
            Assert.IsTrue(service.TryRename("Vega"));
            Assert.AreEqual(5, service.Profile.cores);

            var p = Open().Profile;
            Assert.AreEqual("Vega", p.name);
            Assert.AreEqual(5, p.cores);
            Assert.AreEqual(3, p.renames);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("  ab  ")]
        [TestCase("12345678901234567")]
        [TestCase("<b>Nova</b>")]
        [TestCase("Nova\nHunter")]
        [TestCase("Nova★")]
        public void ABadNameIsRefusedAndTakesNothing(string name)
        {
            var service = Open();
            string before = service.Profile.name;
            Assert.IsFalse(service.TryRename(name));
            Assert.AreEqual(before, service.Profile.name);
            Assert.AreEqual(2, service.FreeRenamesLeft);
        }

        [Test]
        public void OptionsAreOnUntilSwitchedOffAndAreSaved()
        {
            var content = SpaceBattle.Game.GameContent.Load();
            var saved = new InMemorySaveStore();
            var profile = new ProfileService(saved, content.Db, content.Balance);
            foreach (GameOption option in System.Enum.GetValues(typeof(GameOption))) Assert.IsTrue(profile.IsOn(option), option.ToString());
            profile.Toggle(GameOption.Music);

            profile = new ProfileService(saved, content.Db, content.Balance);
            Assert.IsFalse(profile.IsOn(GameOption.Music));
            Assert.IsTrue(profile.IsOn(GameOption.Sound));
            profile.Toggle(GameOption.Music);
            Assert.IsTrue(profile.IsOn(GameOption.Music));
        }
    }
}
