using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpaceBattle.Core.Rng;
using SpaceBattle.Data;
using SpaceBattle.Game;
using SpaceBattle.Game.Services;
using SpaceBattle.Meta;

namespace SpaceBattle.Tests
{
    public class ReminderServiceTests
    {
        static readonly DateTime Monday = new DateTime(2026, 12, 28, 15, 30, 0); // the first day of season 1

        /// <summary>A phone that keeps the plan it was given last.</summary>
        sealed class FakeDevice : INotificationService
        {
            public bool Permits = true;
            public IReadOnlyList<(DateTime time, string title, string body)> Planned = new (DateTime, string, string)[0];

            public void RequestPermission(Action<bool> done) => done(Permits);
            public void OpenSettings() { }
            public void Replace(IReadOnlyList<(DateTime time, string title, string body)> notifications) => Planned = notifications;
        }

        GameContent content;
        ProfileService profiles;
        FakeDevice device;
        Reminders reminders;
        DateTime now;
        string languageBefore;

        [SetUp]
        public void SetUp()
        {
            languageBefore = Loc.Language;
            content = GameContent.Load();
            profiles = new ProfileService(new InMemorySaveStore(), content.Db, content.Balance, () => now);
            device = new FakeDevice();
            reminders = new Reminders(profiles, device);
            Visit(Monday);
        }

        [TearDown]
        public void TearDown() => Loc.SetLanguage(languageBefore);

        void Visit(DateTime time)
        {
            now = time;
            profiles.Refresh(out _, out _);
            reminders.Update();
        }

        BalanceConfig B => content.Balance;

        List<Reminder> PlanFrom(DateTime time)
        {
            Visit(time);
            return profiles.Reminders.Plan().ToList();
        }

        [Test]
        public void AsksOnceAndOnlyWhoKeepsComingBack()
        {
            for (int day = 1; day < B.reminderActiveDays; day++)
            {
                Assert.IsFalse(reminders.ShouldAsk, $"Asked on day {day}");
                Visit(now.AddDays(2)); // days in between do not matter
            }
            Assert.IsTrue(reminders.ShouldAsk);
            reminders.TurnOff();
            Visit(now.AddDays(1));
            Assert.IsFalse(reminders.ShouldAsk);
        }

        [Test]
        public void NothingIsSentWithoutConsent()
        {
            Assert.IsEmpty(device.Planned);
            device.Permits = false;
            reminders.TurnOn(on => Assert.IsFalse(on));
            Assert.IsFalse(reminders.On, "The switch must not say 'on' when the phone sends nothing");
            Assert.IsEmpty(device.Planned);

            device.Permits = true;
            reminders.TurnOn(on => Assert.IsTrue(on));
            Assert.AreEqual(B.reminderDays.Length, device.Planned.Count);
            reminders.TurnOff();
            Assert.IsEmpty(device.Planned);
        }

        [Test]
        public void SendsAtMostOneADayAndNoneOnTheDayOfAVisit()
        {
            profiles.Reminders.Choose(true);
            var rng = new DeterministicRandom(7);
            var sent = new List<DateTime>();
            var visits = new HashSet<DateTime>();
            Visit(Monday);
            for (int i = 0; i < 500; i++)
            {
                visits.Add(now.Date);
                var planned = device.Planned;
                var next = now.AddMinutes(1 + rng.NextInt(rng.NextInt(3) == 0 ? 20 * 1440 : 1440));
                foreach (var (time, _, _) in planned)
                {
                    if (time > next) continue;
                    sent.Add(time);
                    Assert.IsFalse(visits.Contains(time.Date), $"The player had already come on {time:d}");
                }
                Visit(next);
            }
            Assert.Greater(sent.Count, 100);
            Assert.AreEqual(sent.Count, sent.Select(t => t.Date).Distinct().Count(), "Two on one day");
        }

        [TestCase(3, 10, 0)]
        [TestCase(15, 15, 30)]
        [TestCase(23, 20, 0)]
        public void ComesAtTheHourOfTheVisitButNeverAtNight(int visitHour, int hour, int minute)
        {
            profiles.Reminders.Choose(true);
            foreach (var reminder in PlanFrom(Monday.Date.AddHours(visitHour).AddMinutes(30)))
                Assert.AreEqual(new TimeSpan(hour, minute, 0), reminder.Time.TimeOfDay);
        }

        [Test]
        public void TellsWhatIsReallyOnThatDay()
        {
            profiles.Reminders.Choose(true);
            profiles.Profile.season.points = 100;
            for (int i = 0; i < 60; i++)
            {
                var start = Monday.AddDays(i);
                profiles.Profile.season.points = Math.Max(100, profiles.Profile.season.points);
                var plan = PlanFrom(start);
                for (int k = 0; k + 1 < plan.Count; k++)
                    CollectionAssert.DoesNotContain(plan.Skip(k + 1).Take(2).Select(r => r.Kind), plan[k].Kind, "The same words again too soon");

                // Another player on the same save comes on the day of the reminder and looks around.
                foreach (var reminder in plan)
                {
                    var store = new InMemorySaveStore();
                    store.SetString(ProfileService.SaveKey, UnityEngine.JsonUtility.ToJson(profiles.Profile));
                    var then = new ProfileService(store, content.Db, content.Balance, () => reminder.Time);
                    int season = then.Season.State.number;
                    then.Refresh(out _, out bool newSeason);
                    string when = $"{reminder.Kind} on {reminder.Time:d}, last visit {start:d}";
                    switch (reminder.Kind)
                    {
                        case ReminderKind.Gift:
                            Assert.IsTrue(then.Daily.GiftReady, when);
                            Assert.AreEqual(then.Daily.Gift(then.Daily.GiftDay).Credits, reminder.Reward.Credits, when);
                            break;
                        case ReminderKind.Weekend:
                            Assert.IsTrue(then.Weekend.Active, when);
                            Assert.AreEqual(then.Weekend.Rule.key, reminder.Rule.key, when);
                            break;
                        case ReminderKind.SeasonEnds:
                            Assert.IsFalse(newSeason, when);
                            Assert.AreEqual(then.Season.DaysLeft, reminder.DaysLeft, when);
                            break;
                        case ReminderKind.SeasonStarts:
                            Assert.IsTrue(newSeason, when);
                            Assert.AreEqual(then.Season.State.number, reminder.Season, when);
                            Assert.Greater(reminder.Season, season, when);
                            break;
                    }
                }
                if (i % 3 == 0) profiles.Daily.TryClaimGift();
            }
        }

        [Test]
        public void EveryKindHasItsMoment()
        {
            profiles.Reminders.Choose(true);
            var seen = new HashSet<ReminderKind>();
            for (int i = 0; i < B.seasonDays; i++)
            {
                Visit(Monday.AddDays(i));
                profiles.Profile.season.points = 100;
                seen.UnionWith(profiles.Reminders.Plan().Select(r => r.Kind));
            }
            CollectionAssert.AreEquivalent(Enum.GetValues(typeof(ReminderKind)), seen);
        }

        [Test]
        public void EveryReminderHasItsText([Values("en", "ru")] string language)
        {
            Loc.SetLanguage(language);
            profiles.Reminders.Choose(true);
            for (int i = 0; i < B.seasonDays; i++)
            {
                Visit(Monday.AddDays(i));
                profiles.Profile.season.points = 100;
                reminders.Update();
                foreach (var (_, title, body) in device.Planned)
                {
                    StringAssert.DoesNotContain("reminder.", title + body);
                    Assert.LessOrEqual(title.Length, 45, title); // phones cut longer ones
                    Assert.LessOrEqual(body.Length, 110, body);
                }
            }
        }

        [Test]
        public void TheAnswerIsSaved()
        {
            var store = new InMemorySaveStore();
            new ProfileService(store, content.Db, content.Balance, () => now).Reminders.Choose(true);
            Assert.IsTrue(new ProfileService(store, content.Db, content.Balance, () => now).Reminders.On);
        }
    }
}
