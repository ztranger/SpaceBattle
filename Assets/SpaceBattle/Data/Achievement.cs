using System;
using UnityEngine;

namespace SpaceBattle.Data
{
    /// <summary>What an achievement counts. A ship's own achievements can use only the first three.</summary>
    public enum AchievementMetric { Wins, Kills, Drafted, Trophies, WinStreak, FlawlessWins, DailyDuelWins, ShipsWithWins, ActiveDays }

    /// <summary>A long-term goal with several tiers, each paid once. Gives cores and never strength.</summary>
    [Serializable]
    public sealed class Achievement
    {
        [Tooltip("Its texts are the strings achievement.<key> and achievement.<key>.goal.")] public string key;
        public AchievementMetric metric;
        [Tooltip("What each tier asks for, ascending.")] public int[] targets;
        [Tooltip("Cores for each tier.")] public int[] cores;

        public Achievement(string key, AchievementMetric metric, int[] targets, int[] cores)
        {
            this.key = key;
            this.metric = metric;
            this.targets = targets;
            this.cores = cores;
        }

        public int Tiers => Math.Min(targets.Length, cores.Length);
    }
}
