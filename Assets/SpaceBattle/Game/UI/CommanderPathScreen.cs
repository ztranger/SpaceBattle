using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using SpaceBattle.Data;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Fleet bonus, XP and the next reward. The complete path opens separately.</summary>
    internal static class CommanderPathScreen
    {
        const TextAnchor Center = TextAnchor.MiddleCenter;

        public static void Build(RectTransform host, ScreenLayout layout, GameContent content, ProfileService profiles,
            UnityAction rewards, UnityAction back)
        {
            Header(host, "cmd.title", back);
            bool wide = layout == ScreenLayout.Landscape;
            bool max = CommanderPath.IsMax(profiles.CommanderLevel, content.Balance);
            float top = (wide ? 134 : 186) + layout.ExtraHeight(host) * (wide ? .5f : .32f);
            var hero = UiFactory.Node("Commander", host, wide ? 20 : 60, top, 960, 880);
            Rank(hero, profiles, content.Balance, max, wide);

            const float height = 570;
            float w = wide ? 842 : 944;
            float y = (host.rect.height + (wide ? 104 : top + 838) - height) / 2;
            var menu = UiFactory.Node("Details", host, wide ? 1004 : 68, y, w, height);
            Details(menu, content, profiles, max, rewards);
        }

        static void Rank(RectTransform hero, ProfileService profiles, BalanceConfig b, bool max, bool wide)
        {
            int level = profiles.CommanderLevel;
            MenuSkin.Glow(hero, 480, 252, 960, 580, new Color(.07f, .5f, 1f, .65f));
            var lights = UiFactory.Graphic<ResultLights>("Sparks", hero, 0, 76, 960, 350);
            lights.material = ShipMaterials.Glow;
            lights.color = Theme.Sand;
            float size = wide ? 424 : 464;
            UiFactory.Art(hero, 480 - size / 2, 242 - size / 2, size, size, MenuSprite.Commander);
            UiFactory.Label(hero, 0, 470, 960, 114, Loc.Tr("cmd.rank", level), 88, Theme.Sand, true, Center);
            string bonus = level == 1 && !max ? Loc.Tr("cmd.first_bonus", b.commanderBonusPerLevel)
                : Loc.Tr("cmd.bonus", profiles.CommanderBonusPercent);
            UiFactory.FitText(UiFactory.Label(hero, 28, 590, 904, 62, bonus, 38, Theme.Mint, true, Center), 26);

            int per = Mathf.Max(1, b.commanderXpPerLevel);
            int into = CommanderPath.XpIntoLevel(profiles.Profile.commanderXp, b);
            string xp = max ? Loc.Tr("cmd.total_xp", profiles.Profile.commanderXp) : Loc.Tr("mastery.xp", into, per);
            string goal = max ? Loc.Tr("cmd.max") : Loc.Tr("cmd.xp_to_next", per - into, level + 1);
            UiFactory.FitText(UiFactory.Label(hero, 68, 714, 392, 66, xp, 40, Color.white, true), 26);
            UiFactory.FitText(UiFactory.Label(hero, 468, 714, 424, 66, goal, 34, Theme.Muted, true, TextAnchor.MiddleRight), 23);
            UiFactory.Bar(hero, 68, 798, 824, 20, (float)into / per);
        }

        static void Details(RectTransform menu, GameContent content, ProfileService profiles, bool max, UnityAction rewards)
        {
            float w = menu.rect.width;
            var b = content.Balance;
            int target = max ? profiles.CommanderLevel : profiles.CommanderLevel + 1;
            var look = profiles.Mastery.CommanderLooks(target).FirstOrDefault();
            var reward = CommanderPath.RewardAt(target, b);
            UiFactory.Button(menu, 0, 0, w, 356, MenuSprite.Panel, rewards, out var card);
            MenuSkin.Glow(card, 142, 116, 280, 230, new Color(.14f, .58f, 1f, .36f));
            PrizeIcon(card, 142, 118, 170, reward, look, content, profiles.Profile.deck[0]);
            string title = Loc.Tr("cmd.reward", target);
            UiFactory.FitText(UiFactory.Label(card, 276, 42, w - 308, 62, title, 36, Theme.Muted, true), 24);
            string name = look != null ? CosmeticText.Full(look) : DailyText.Reward(reward);
            UiFactory.FitText(UiFactory.Label(card, 276, 108, w - 308, 80, name, 56, Theme.Sand, true), 30);
            UiFactory.Panel(card, 38, 232, w - 76, 2, Theme.Raised);
            UiFactory.Label(card, 48, 234, w - 150, 116, Loc.Tr("cmd.rewards"), 40, Color.white, true);
            UiFactory.Label(card, w - 100, 224, 80, 120, "›", 74, Theme.Ice, false, Center);

            var earn = UiFactory.Art(menu, 0, 382, w, 188, MenuSprite.Panel).rectTransform;
            UiFactory.Art(earn, 40, 26, 136, 136, max ? MenuSprite.Trophy : MenuSprite.Duel);
            UiFactory.Label(earn, 206, 26, w - 238, 66, Loc.Tr(max ? "cmd.complete" : "cmd.earn"), 42, Color.white, true);
            string note = max ? Loc.Tr("cmd.all_paid") : Loc.Tr("cmd.matches", b.commanderXpPerMatch, b.commanderXpWinBonus);
            UiFactory.FitText(UiFactory.Label(earn, 206, 94, w - 238, 58, note, 34, Theme.Muted), 24);
        }

        static void Header(RectTransform host, string key, UnityAction back)
        {
            UiFactory.TextButton(host, 40, 40, 230, 82, MenuSprite.Panel, Loc.Tr("common.back"), 30, Color.white, back);
            UiFactory.FitText(UiFactory.Label(host, 284, 32, host.rect.width - 568, 96, Loc.Tr(key), 54, Color.white, true, Center), 34);
        }

        static void PrizeIcon(RectTransform card, float cx, float cy, float size, Reward reward, Cosmetic look, GameContent content, int ship)
        {
            if (look == null)
                UiFactory.Art(card, cx - size / 2, cy - size / 2, size, size, reward.Cores > 0 ? MenuSprite.Cores : MenuSprite.Credits);
            else if (look.slot == CosmeticSlot.Paint)
                UiFactory.ShipIcon(card, cx - size / 2, cy - size / 2, size, size, content.Looks[ship], look);
            else
                ShipPreview.Create(card, new Vector2(cx, cy - size * .24f), size * .57f, ship, content.Looks[ship], new ShipSkin(null, look));
        }

        public static void Rewards(RectTransform host, ScreenLayout layout, GameContent content, ProfileService profiles, UnityAction back)
        {
            Header(host, "cmd.rewards", back);
            var b = content.Balance;
            bool wide = layout == ScreenLayout.Landscape;
            float top = 172 + layout.ExtraHeight(host) / 2;
            float w = host.rect.width - 96;
            UiFactory.Label(host, 48, top, w / 2, 64, Loc.Tr("cmd.level", profiles.CommanderLevel, b.maxCommanderLevel), 38, Theme.Mint, true);
            UiFactory.Label(host, 48 + w / 2, top, w / 2, 64, Loc.Tr("cmd.total_xp", profiles.Profile.commanderXp), 34, Theme.Muted, true, TextAnchor.MiddleRight);

            const float gap = 14;
            int columns = wide ? 7 : 2;
            int count = b.maxCommanderLevel - 1;
            float width = (w + gap) / columns - gap;
            float height = wide ? 302 : 200;
            float length = Mathf.CeilToInt((float)count / columns) * (height + gap) - gap;
            float visible = wide ? 618 : 1484;
            var grid = length > visible ? UiFactory.ScrollView("Rewards", host, 48, top + 84, w, visible, length)
                : UiFactory.Node("Rewards", host, 48, top + 84, w, visible);
            for (int i = 0; i < count; i++)
            {
                int level = i + 2;
                bool paid = level <= profiles.Profile.commanderPaid;
                bool next = level == profiles.Profile.commanderPaid + 1;
                var card = UiFactory.Art(grid, i % columns * (width + gap), i / columns * (height + gap), width, height,
                    next ? MenuSprite.Active : MenuSprite.Panel).rectTransform;
                var reward = CommanderPath.RewardAt(level, b);
                var look = profiles.Mastery.CommanderLooks(level).FirstOrDefault();
                PrizeIcon(card, wide ? width / 2 : 96, wide ? 131 : 100, 138, reward, look, content, profiles.Profile.deck[0]);
                float x = wide ? 12 : 186, inner = width - x - 12;
                var align = wide ? Center : TextAnchor.MiddleLeft;
                UiFactory.Label(card, x, wide ? 12 : 24, inner, 48, Loc.Tr("cmd.tile_level", level), 32, next ? Theme.Mint : Theme.Muted, true, align);
                string name = look != null ? CosmeticText.Name(look) : DailyText.Reward(reward);
                UiFactory.FitText(UiFactory.Label(card, x, wide ? 196 : 74, inner, 58, name, 38, paid ? Theme.Muted : Theme.Sand, true, align), 22);
                if (paid || next)
                    UiFactory.Label(card, x, wide ? 248 : 136, inner, 40, Loc.Tr(paid ? "cmd.paid" : "cmd.next"), 26, next ? Theme.Mint : Theme.Muted, false, align);
            }
            UiFactory.Label(host, 64, top + visible + 112, w - 32, 112, Loc.Tr("cmd.desc", b.commanderBonusPerLevel), 30, Theme.Muted, false, Center);
        }
    }
}
