using System;
using UnityEngine;
using SpaceBattle.Core.Match;

namespace SpaceBattle.Data
{
    /// <summary>What is different in the duels of one weekend event. A number of 0 keeps the usual rule.</summary>
    [Serializable]
    public sealed class WeekendRule
    {
        [Tooltip("Its texts are the strings weekend.<key> and weekend.<key>.desc.")] public string key;
        public int counterBonusPercent;
        public int startingLives;
        public int upgradeRollPercent;
        public int squadLimit;
        [Tooltip("Both sides get equal random fleets of ships that fly in squads; own ships and upgrades do not count.")] public bool lightFleets;

        public WeekendRule(string key) { this.key = key; }

        public void ApplyTo(MatchConfig config)
        {
            if (counterBonusPercent > 0) config.CounterBonusPercent = counterBonusPercent;
            if (startingLives > 0) config.StartingLives = startingLives;
            if (upgradeRollPercent > 0) config.UpgradeRollPercent = upgradeRollPercent;
            if (squadLimit > 0) config.SquadLimit = squadLimit;
        }
    }
}
