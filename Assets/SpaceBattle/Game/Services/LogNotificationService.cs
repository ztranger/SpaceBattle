using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SpaceBattle.Game.Services
{
    /// <summary>For the editor: permits everything and writes a changed plan to the log.</summary>
    public sealed class LogNotificationService : INotificationService
    {
        string last = "";

        public void RequestPermission(Action<bool> done) => done(true);

        public void OpenSettings() => Debug.Log("[Reminders] The system settings would open here");

        public void Replace(IReadOnlyList<(DateTime time, string title, string body)> notifications)
        {
            string plan = string.Join("\n", notifications.Select(n => $"{n.time:ddd dd.MM HH:mm}  {n.title} — {n.body}"));
            if (plan == last) return;
            last = plan;
            Debug.Log("[Reminders] " + (plan.Length > 0 ? plan : "none"));
        }
    }
}
