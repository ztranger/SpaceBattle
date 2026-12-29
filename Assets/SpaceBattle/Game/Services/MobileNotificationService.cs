#if UNITY_ANDROID || UNITY_IOS
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Notifications;
#if UNITY_ANDROID
using Unity.Notifications.Android;
#endif
using SpaceBattle.Meta;

namespace SpaceBattle.Game.Services
{
    /// <summary>Android and iOS notifications through Unity's Mobile Notifications package.</summary>
    public sealed class MobileNotificationService : INotificationService
    {
        const string ChannelId = "reminders";
        const string SmallIcon = "reminder"; // set in Project Settings > Mobile Notifications
        const string LargeIcon = "spark";

        readonly MonoBehaviour host; // runs the wait for the player's answer

        public MobileNotificationService(MonoBehaviour host)
        {
            this.host = host;
            var args = NotificationCenterArgs.Default;
            args.AndroidChannelId = ChannelId;
            args.AndroidChannelName = Loc.Tr("reminder.channel");
            args.AndroidChannelDescription = Loc.Tr("reminder.channel_desc");
#if UNITY_IOS
            args.PresentationOptions = NotificationPresentation.Alert | NotificationPresentation.Sound; // without Alert iOS shows no banner
#endif
            NotificationCenter.Initialize(args);
        }

        public void RequestPermission(Action<bool> done) => host.StartCoroutine(WaitForAnswer(done));

        static IEnumerator WaitForAnswer(Action<bool> done)
        {
            var request = NotificationCenter.RequestPermission();
            yield return request;
            done(request.Status == NotificationsPermissionStatus.Granted);
        }

        public void OpenSettings() => NotificationCenter.OpenNotificationSettings();

        public void Replace(IReadOnlyList<(DateTime time, string title, string body)> notifications)
        {
            NotificationCenter.CancelAllScheduledNotifications();
            NotificationCenter.CancelAllDeliveredNotifications();
            foreach (var (time, title, body) in notifications)
            {
                var notification = new Notification { Title = title, Text = body };
#if UNITY_ANDROID
                // The unified scheduler only exposes the small status-bar icon.
                var android = (AndroidNotification)notification;
                android.FireTime = time;
                android.SmallIcon = SmallIcon;
                android.LargeIcon = LargeIcon;
                AndroidNotificationCenter.SendNotification(android, ChannelId);
#else
                NotificationCenter.ScheduleNotification(notification, new NotificationDateTimeSchedule(time));
#endif
            }
        }
    }
}
#endif
