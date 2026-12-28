using System;
using System.Collections.Generic;
using SpaceBattle.Core.Rng;
using SpaceBattle.Core.Ships;

namespace SpaceBattle.Meta
{
    /// <summary>
    /// Picks the quests of a day and counts matches toward them. Three slots: simply play,
    /// try another ship, play smart. Every quest can be done with any set of ships.
    /// </summary>
    public static class DailyQuests
    {
        /// <param name="roles">Roles the player can field: the ones to nudge toward, never empty.</param>
        public static DailyQuest[] Roll(int day, IReadOnlyList<ShipRole> roles)
        {
            var rng = new DeterministicRandom(day);
            return new[]
            {
                Pick(rng, (DailyQuestKind.PlayMatches, 3), (DailyQuestKind.WinMatches, 2), (DailyQuestKind.WinRounds, 8)),
                new DailyQuest { kind = DailyQuestKind.WinWithRole, role = (int)roles[rng.NextInt(roles.Count)], target = 1 },
                Pick(rng, (DailyQuestKind.ComebackRounds, 1), (DailyQuestKind.TakeUpgrades, 4), (DailyQuestKind.PlayDailyDuel, 1))
            };
        }

        static DailyQuest Pick(DeterministicRandom rng, params (DailyQuestKind kind, int target)[] pool)
        {
            var (kind, target) = pool[rng.NextInt(pool.Length)];
            return new DailyQuest { kind = kind, target = target };
        }

        /// <summary>How much a finished match adds to a quest.</summary>
        public static int Progress(DailyQuest quest, MatchStats match, Func<int, ShipRole> roleOf)
        {
            bool win = match.Outcome > 0;
            switch (quest.kind)
            {
                case DailyQuestKind.PlayMatches: return 1;
                case DailyQuestKind.WinMatches: return win ? 1 : 0;
                case DailyQuestKind.WinRounds: return match.RoundsWon;
                case DailyQuestKind.WinWithRole:
                    return win && Array.Exists(match.Deck, id => (int)roleOf(id) == quest.role) ? 1 : 0;
                case DailyQuestKind.ComebackRounds: return match.ComebackRounds;
                case DailyQuestKind.TakeUpgrades: return match.UpgradesTaken;
                case DailyQuestKind.PlayDailyDuel: return match.Mode == MatchMode.DailyDuel ? 1 : 0;
                default: return 0;
            }
        }
    }
}
