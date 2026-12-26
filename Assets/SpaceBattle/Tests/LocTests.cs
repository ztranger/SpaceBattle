using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using SpaceBattle.Data;
using SpaceBattle.Meta;

namespace SpaceBattle.Tests
{
    public class LocTests
    {
        string languageBefore;

        [SetUp]
        public void SetUp() => languageBefore = Loc.Language;

        [TearDown]
        public void TearDown() => Loc.SetLanguage(languageBefore);

        [Test]
        public void LanguagesHaveTheSameKeys()
            => CollectionAssert.AreEquivalent(Loc.Keys("en"), Loc.Keys("ru"));

        [Test]
        public void LanguagesUseTheSamePlaceholders()
        {
            foreach (string key in Loc.Keys("en").Intersect(Loc.Keys("ru")))
                Assert.AreEqual(Placeholders("en", key), Placeholders("ru", key), key);
        }

        [Test]
        public void EveryShippedShipIsLocalized([Values("en", "ru")] string language)
        {
            var db = Resources.Load<ShipDatabase>("ShipDatabase");
            Assert.IsNotNull(db);
            Assert.Greater(db.Count, 0);
            var keys = Loc.Keys(language);
            foreach (var ship in db.Ships)
            {
                CollectionAssert.Contains(keys, $"ship.{ship.Id}.name");
                CollectionAssert.Contains(keys, $"ship.{ship.Id}.desc");
            }
        }

        /// <summary>The distinct argument numbers a string uses, e.g. "0,1" for "{1:+0} of {0}".</summary>
        static string Placeholders(string language, string key)
        {
            Loc.SetLanguage(language);
            return string.Join(",", Regex.Matches(Loc.Tr(key), @"\{(\d+)[^}]*\}").Cast<Match>()
                .Select(m => m.Groups[1].Value).Distinct().OrderBy(n => n));
        }
    }
}
