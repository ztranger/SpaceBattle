using System;
using System.Collections.Generic;

namespace SpaceBattle.Game.Services
{
    /// <summary>Notifications the device shows by itself at a set time, without a server.</summary>
    public interface INotificationService
    {
        /// <summary>Asks the system for permission; it shows its own dialog if it still may.</summary>
        void RequestPermission(Action<bool> done);

        /// <summary>Opens the place where the player can change the system's permission.</summary>
        void OpenSettings();

        /// <summary>Removes everything planned or shown before and plans these instead.</summary>
        void Replace(IReadOnlyList<(DateTime time, string title, string body)> notifications);
    }
}
