using System.Linq;
using UnityEngine;

namespace SpaceBattle.Game.Services
{
    /// <summary>Stand-in until an SDK is chosen: writes events to the log of the editor and development builds.</summary>
    public sealed class LogAnalyticsService : IAnalyticsService
    {
        public void Track(string name, params (string key, object value)[] details)
        {
            if (!Debug.isDebugBuild) return;
            Debug.Log($"[Analytics] {name} " + string.Join(", ", details.Select(d => $"{d.key}={d.value}")));
        }
    }
}
