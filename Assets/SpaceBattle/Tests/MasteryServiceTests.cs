using System.Linq;
using NUnit.Framework;
using UnityEngine;
using SpaceBattle.Data;
using SpaceBattle.Game;
using SpaceBattle.Meta;

namespace SpaceBattle.Tests
{
    public class MasteryServiceTests
    {
        InMemorySaveStore store;
        GameContent content;
        BalanceConfig balance;
        ProfileService profiles;
        MasteryService mastery;
        string languageBefore;

        [SetUp]
        public void SetUp()
        {
            languageBefore = Loc.Language;
            store = new InMemorySaveStore();
            content = GameContent.Load();
            balance = content.Balance;
            Open();
        }

        [TearDown]
        public void TearDown() => Loc.SetLanguage(languageBefore);

        void Open()
        {
            profiles = new ProfileService(store, content.Db, balance);
            mastery = profiles.Mastery;
        }

        int Id(string key) => System.Array.FindIndex(balance.cosmetics, c => c.key == key) + 1;

        [Test]
        public void OnlyTheDeckGainsMastery()
        {
            profiles.GrantMatchRewards(1);
            profiles.GrantMatchRewards(-1);
            int xp = 2 * balance.masteryXpPerMatch + balance.masteryXpWinBonus;
            for (int ship = 0; ship < content.Db.Count; ship++)
                Assert.AreEqual(profiles.Profile.deck.Contains(ship) ? xp : 0, profiles.Profile.ships[ship].xp);
        }

        [Test]
        public void EachLevelTakesMoreThanTheOneBeforeAndTheLastIsFull()
        {
            int step = balance.masteryXpStep;
            var ship = profiles.Profile.ships[0];
            ship.xp = step - 1;
            Assert.AreEqual(1, mastery.Level(0));
            ship.xp = step;
            Assert.AreEqual(2, mastery.Level(0));
            Assert.AreEqual(0f, mastery.Ratio(0));
            ship.xp = step + step * 2 / 2;
            Assert.AreEqual(2, mastery.Level(0));
            Assert.AreEqual(0.5f, mastery.Ratio(0), 0.001f);
            ship.xp = step * 3;
            Assert.AreEqual(3, mastery.Level(0));
            ship.xp = int.MaxValue;
            Assert.AreEqual(balance.maxMasteryLevel, mastery.Level(0));
            Assert.AreEqual(1f, mastery.Ratio(0));
        }

        [Test]
        public void NewLevelsAreReportedAndPaidOnce()
        {
            foreach (int id in profiles.Profile.deck) profiles.Profile.ships[id].xp = 3 * balance.masteryXpStep - 1; // one short of level 3
            var rewards = profiles.GrantMatchRewards(-1);
            CollectionAssert.AreEqual(profiles.Profile.deck, rewards.MasteredShips);
            Assert.AreEqual(4 * mastery.CoresAt(3), rewards.MasteryCores);
            Assert.Greater(rewards.MasteryCores, 0);
            Assert.AreEqual(rewards.MasteryCores, profiles.Profile.cores);

            var next = profiles.GrantMatchRewards(-1);
            CollectionAssert.IsEmpty(next.MasteredShips);
            Assert.AreEqual(rewards.MasteryCores, profiles.Profile.cores);
        }

        [Test]
        public void BuyingTakesCoresOnceForOneShipAndPutsTheLookOn()
        {
            int id = Id("cobalt"), price = mastery.Get(id).cores;
            Assert.IsFalse(mastery.TryBuy(0, id), "Not enough cores");
            Assert.IsFalse(mastery.TryEquip(0, CosmeticSlot.Paint, id), "Not owned");

            profiles.Profile.cores = price * 2;
            Assert.IsTrue(mastery.TryBuy(0, id));
            Assert.AreEqual(price, profiles.Profile.cores);
            Assert.IsFalse(mastery.TryBuy(0, id), "Already owned");
            Assert.AreEqual(price, profiles.Profile.cores);
            Assert.AreEqual("cobalt", mastery.Equipped(0, CosmeticSlot.Paint).key);
            Assert.IsNull(mastery.Equipped(0, CosmeticSlot.Trail));
            Assert.IsFalse(mastery.Owns(1, id));

            Open();
            Assert.AreEqual(id, mastery.EquippedId(0, CosmeticSlot.Paint), "The look survives a restart");
            Assert.IsTrue(mastery.TryEquip(0, CosmeticSlot.Paint, 0));
            Assert.IsNull(mastery.Equipped(0, CosmeticSlot.Paint));
            Assert.IsTrue(mastery.Owns(0, id), "Taking a look off does not lose it");
        }

        [Test]
        public void MasteryGivesItsLooksForFreeAndGoldOnlyThatWay()
        {
            int gold = Id("gold");
            profiles.Profile.cores = 10000;
            Assert.IsFalse(mastery.TryBuy(0, gold));
            profiles.Profile.ships[0].xp = 1000000;
            Assert.IsTrue(mastery.TryEquip(0, CosmeticSlot.Paint, gold));
            Assert.AreEqual(10000, profiles.Profile.cores);
        }

        [Test]
        public void ALookFitsOnlyItsOwnSlotAndLockedShipsBuyNothing()
        {
            int trail = Id("emerald"), locked = content.Db.Ships.Last().Id;
            profiles.Profile.cores = 1000;
            Assert.IsTrue(mastery.TryBuy(0, trail));
            Assert.IsFalse(mastery.TryEquip(0, CosmeticSlot.Paint, trail));
            Assert.IsFalse(mastery.TryBuy(locked, trail));
            Assert.IsFalse(mastery.TryBuy(0, 0));
            Assert.IsFalse(mastery.TryBuy(0, 99));
        }

        [Test]
        public void ADamagedOrOldSaveGetsSafeLooks()
        {
            int trail = Id("emerald");
            store.SetString(ProfileService.SaveKey,
                "{\"version\":2,\"credits\":7,\"ships\":[{\"xp\":-5,\"paint\":3},{\"xp\":9999999,\"paint\":" + trail + ",\"trail\":77}]}");
            Open();
            Assert.AreEqual(7, profiles.Profile.credits);
            Assert.AreEqual(content.Db.Count, profiles.Profile.ships.Length);
            Assert.AreEqual(0, profiles.Profile.ships[0].xp);
            for (int ship = 0; ship < 2; ship++)
            {
                Assert.AreEqual(0, mastery.EquippedId(ship, CosmeticSlot.Paint));
                Assert.AreEqual(0, mastery.EquippedId(ship, CosmeticSlot.Trail));
            }
        }

        [Test]
        public void TheCatalogIsComplete()
        {
            Assert.LessOrEqual(balance.cosmetics.Length, 31, "Bought cosmetics are saved as bits of an int");
            Assert.AreEqual(balance.cosmetics.Length, balance.cosmetics.Select(c => c.key).Distinct().Count());
            foreach (var item in balance.cosmetics)
            {
                CollectionAssert.Contains(Loc.Keys("en"), "cosmetic." + item.key);
                Assert.IsTrue(item.cores > 0 || item.masteryLevel > 0 || item.commanderLevel > 0 || item.season > 0, $"There is no way to get {item.key}");
                Assert.LessOrEqual(item.masteryLevel, balance.maxMasteryLevel, item.key);
                Assert.LessOrEqual(item.commanderLevel, balance.maxCommanderLevel, item.key);
            }
            for (int level = 2; level <= balance.maxMasteryLevel; level++)
                Assert.IsTrue(mastery.CoresAt(level) > 0 || balance.cosmetics.Any(c => c.masteryLevel == level), $"Mastery {level} gives nothing");
        }

        [Test]
        public void TheCommanderPathPaysEachLevelOnce()
        {
            var p = profiles.Profile;
            p.commanderXp = 2 * balance.commanderXpPerLevel - 1; // a win short of level 3
            p.commanderPaid = 2;
            var rewards = profiles.GrantMatchRewards(1);
            var expected = CommanderPath.RewardAt(3, balance);
            Assert.AreEqual(3, rewards.NewCommanderLevel);
            Assert.AreEqual(expected.Credits, rewards.CommanderReward.Credits);
            Assert.AreEqual(expected.Cores, rewards.CommanderReward.Cores);
            Assert.Greater(expected.Credits + expected.Cores, 0);
            Assert.AreEqual(balance.winCredits, rewards.Credits, "The Path is paid on top of the match");
            Assert.AreEqual(rewards.Credits + expected.Credits, p.credits);
            Assert.AreEqual(expected.Cores, p.cores);

            Open();
            var next = profiles.GrantMatchRewards(1);
            Assert.AreEqual(0, next.CommanderReward.Credits + next.CommanderReward.Cores);
            Assert.AreEqual(expected.Cores, profiles.Profile.cores);
        }

        [Test]
        public void LevelsReachedBeforeTheRewardsExistedArePaidAfterTheNextMatch()
        {
            int xp = balance.commanderXpPerLevel * balance.maxCommanderLevel;
            store.SetString(ProfileService.SaveKey, "{\"version\":1,\"commanderXp\":" + xp + "}");
            Open();
            Assert.AreEqual(1, profiles.Profile.commanderPaid);
            var rewards = profiles.GrantMatchRewards(-1);
            Assert.AreEqual(balance.commanderCredits.Sum(), rewards.CommanderReward.Credits);
            Assert.AreEqual(balance.commanderCores.Sum(), rewards.CommanderReward.Cores);
            CollectionAssert.AreEquivalent(balance.cosmetics.Where(c => c.commanderLevel > 0), rewards.CommanderCosmetics);
            Assert.AreEqual(0, rewards.NewCommanderLevel);
        }

        [Test]
        public void TheCommanderPathGivesItsLooksToEveryShip()
        {
            int id = Id("flagship"), last = content.Db.Ships.Last().Id;
            profiles.Profile.cores = 10000;
            Assert.IsFalse(mastery.Owns(0, id));
            Assert.IsFalse(mastery.TryBuy(0, id), "Not for sale");
            profiles.Profile.commanderXp = balance.commanderXpPerLevel * balance.maxCommanderLevel;
            Assert.IsTrue(mastery.TryEquip(0, CosmeticSlot.Paint, id));
            Assert.IsTrue(mastery.Owns(last, id));
            Open();
            Assert.AreEqual(0, mastery.EquippedId(1, CosmeticSlot.Paint));
        }

        [Test]
        public void EveryCommanderLevelGivesSomethingAndNoneIsPastTheLast()
        {
            for (int level = 2; level <= balance.maxCommanderLevel; level++)
            {
                var reward = CommanderPath.RewardAt(level, balance);
                Assert.IsTrue(reward.Credits + reward.Cores > 0 || mastery.CommanderLooks(level).Any(), $"Commander level {level} gives nothing");
            }
            Assert.LessOrEqual(balance.commanderCredits.Length, balance.maxCommanderLevel);
            Assert.LessOrEqual(balance.commanderCores.Length, balance.maxCommanderLevel);
        }

        [Test]
        public void NoLookCanBeMistakenForTheEnemy()
        {
            foreach (var item in balance.cosmetics)
            {
                Color.RGBToHSV(item.color, out float hue, out float saturation, out _);
                Assert.IsTrue(saturation < 0.3f || hue > 0.1f && hue < 0.9f, $"{item.key} is too close to the enemy's red");
            }
        }
    }
}
