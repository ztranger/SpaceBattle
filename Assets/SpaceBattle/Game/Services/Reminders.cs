using System;
using System.Linq;
using SpaceBattle.Game.UI;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.Services
{
    /// <summary>Keeps the device's notifications in step with the plan of ReminderService.</summary>
    public sealed class Reminders
    {
        readonly ProfileService profiles;
        readonly INotificationService device;

        public Reminders(ProfileService profiles, INotificationService device)
        {
            this.profiles = profiles;
            this.device = device;
        }

        public bool On => profiles.Reminders.On;
        public bool ShouldAsk => profiles.Reminders.ShouldAsk;

        /// <summary>Call whenever the app opens or hides: a visit moves the whole plan to the days after it.</summary>
        public void Update()
            => device.Replace(profiles.Reminders.Plan().Select(r => (r.Time, ReminderText.Title(r), ReminderText.Body(r, profiles.Season))).ToList());

        /// <param name="done">Gets false if the system does not permit notifications.</param>
        public void TurnOn(Action<bool> done) => device.RequestPermission(granted =>
        {
            Choose(granted);
            done(granted);
        });

        public void TurnOff() => Choose(false);

        void Choose(bool on)
        {
            profiles.Reminders.Choose(on);
            Update();
        }

        public void OpenSettings() => device.OpenSettings();
    }
}
