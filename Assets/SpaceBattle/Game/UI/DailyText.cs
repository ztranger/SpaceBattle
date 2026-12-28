using SpaceBattle.Core.Ships;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Localized strings for daily quests and rewards.</summary>
    internal static class DailyText
    {
        public static string Quest(DailyQuest quest)
        {
            switch (quest.kind)
            {
                case DailyQuestKind.PlayMatches: return Loc.Tr("quest.play");
                case DailyQuestKind.WinMatches: return Loc.Tr("quest.win");
                case DailyQuestKind.WinRounds: return Loc.Tr("quest.rounds");
                case DailyQuestKind.WinWithRole: return Loc.Tr("quest.role", ShipText.RoleName((ShipRole)quest.role));
                case DailyQuestKind.ComebackRounds: return Loc.Tr("quest.comeback");
                case DailyQuestKind.TakeUpgrades: return Loc.Tr("quest.upgrades");
                case DailyQuestKind.PlayDailyDuel: return Loc.Tr("quest.duel");
                default: return quest.kind.ToString();
            }
        }

        public static string Reward(Reward reward)
            => reward.Credits == 0 && reward.Cores > 0 ? Loc.Tr("mastery.cores", reward.Cores)
                : reward.Cores > 0 ? Loc.Tr("reward.credits_cores", reward.Credits, reward.Cores) : Loc.Tr("reward.credits", reward.Credits);
    }
}
