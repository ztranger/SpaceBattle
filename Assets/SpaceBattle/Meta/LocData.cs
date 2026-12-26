using System.Collections.Generic;

namespace SpaceBattle.Meta
{
    /// <summary>Localized string tables. Add a language by adding a dictionary.</summary>
    internal static class LocData
    {
        public static readonly Dictionary<string, string> Ru = new Dictionary<string, string>
        {
            { "common.back", "‹ Назад" },
            { "common.ok", "ПОНЯТНО" },
            { "common.to_hangar", "В АНГАР" },

            { "hangar.bridge", "КОМАНДНЫЙ МОСТИК" },
            { "hangar.title", "Ангар" },
            { "hangar.currencies", "Лига {0}   ·   {1} трофеев   ·   {2} кр." },
            { "hangar.commander_strip", "ПУТЬ КОМАНДОРА · ур. {0}" },
            { "hangar.your_fleet", "ВАШ ФЛОТ" },
            { "hangar.collection", "Коллекция" },
            { "hangar.unlocked", "{0} / {1} открыто" },
            { "hangar.collection_hint", "Нажмите на корабль — улучшить или сменить колоду." },
            { "hangar.start_duel", "НАЧАТЬ ДУЭЛЬ" },

            { "ship.locked", "закрыт · {0} трофеев" },
            { "ship.in_deck", "в колоде · ур. {0}" },
            { "ship.reserve", "резерв · ур. {0}" },
            { "ship.beats", "бьёт: {0}" },

            { "role.swarm", "Рой дронов" },
            { "role.interceptor", "Перехватчик" },
            { "role.bulwark", "Броненосец" },
            { "role.lance", "Дальний залп" },
            { "role.escort", "Эскорт" },
            { "role.dreadnought", "Дредноут" },

            { "league.bronze", "Бронза" },
            { "league.silver", "Серебро" },
            { "league.gold", "Золото" },
            { "league.platinum", "Платина" },
            { "league.diamond", "Алмаз" },
            { "league.legend", "Легенда" },

            { "cmd.tag", "АККАУНТНЫЙ ПРОГРЕСС" },
            { "cmd.title", "Путь Командора" },
            { "cmd.level", "Уровень {0} / {1}" },
            { "cmd.bonus", "+{0}% к корпусу и урону всего флота" },
            { "cmd.max", "Максимальный уровень" },
            { "cmd.xp_to_next", "Опыт {0} / {1} до следующего уровня" },
            { "cmd.desc", "Путь Командора растёт за каждый матч: +{0} опыта за бой и ещё +{1} за победу. Каждый уровень даёт +{2}% к прочности и урону всех ваших кораблей в бою." },
            { "cmd.total_xp", "Всего опыта: {0}" },

            { "draft.tag", "ОРБИТАЛЬНАЯ ДУЭЛЬ · РАУНД {0}" },
            { "draft.title", "Сбор флота" },
            { "lives", "Ваши жизни {0} / {1}      ·      Бот {2} / {3}" },
            { "draft.enemy_fleet", "Флот врага:  {0}" },
            { "draft.your_formation", "ВАША ФОРМАЦИЯ" },
            { "draft.pick_n", "Выбор {0} из {1}" },
            { "draft.comeback", "Дополнительный выбор за отставание" },
            { "draft.one_order", "Один приказ вступит в силу сразу" },
            { "offer.upgrade", "Улучшение · уровень звена +1" },
            { "offer.double", "Удвоение · +{0} в строй" },
            { "offer.reinforce", "Подкрепление · +{0} в строй" },

            { "battle.tag", "КОНТАКТ · РАУНД {0}" },
            { "battle.enemy", "ВРАГ" },
            { "battle.autobattle", "Автобой" },
            { "battle.timer", "Автобой · {0} с" },
            { "battle.arena", "Арена: {0}" },

            { "result.match_over", "ДУЭЛЬ ЗАВЕРШЕНА" },
            { "result.round_over", "ИТОГИ РАУНДА" },
            { "result.win", "Победа" },
            { "result.lose", "Поражение" },
            { "result.draw", "Ничья" },
            { "result.strength", "Прочность после боя\nВаш флот {0}      ·      Бот {1}" },
            { "result.final_note", "Жизни {0} : {1}      ·      {2} кр., {3} трофеев" },
            { "result.draw_note", "Оба флота потеряли по жизни." },
            { "result.rival_comeback", "У бота будет дополнительный выбор в драфте." },
            { "result.player_comeback", "У вас будет дополнительный выбор в драфте." },
            { "result.next_round", "СЛЕДУЮЩИЙ РАУНД" },
            { "result.reward", "Награда: +{0} кр   ·   {1:+0;-0;0} трофеев" },

            { "detail.level_squad", "Уровень {0} / {1}      ·      В звене {2}" },
            { "detail.stats", "Корпус {0}      Урон {1}      Дальность {2}" },
            { "detail.counters", "Силён против: {0}   ·   уязвим к: {1}" },
            { "detail.locked", "Корабль закрыт.\nОткроется за {0} трофеев (ваш пик: {1})." },
            { "detail.upgrade", "Улучшить · {0} кр.   (есть {1})" },
            { "detail.in_deck", "В вашей колоде" },
            { "detail.add_to_deck", "Добавить в колоду" },

            { "replace.title", "Кого заменить?" },
            { "replace.subtitle", "в колоду войдёт: {0}" },
            { "replace.slot", "слот {0}  ·  ур. {1}" },

            { "tut.tag", "ОБУЧЕНИЕ" },
            { "tut.hangar.title", "Добро пожаловать, Командор!" },
            { "tut.hangar.body", "Это ваш ангар. Здесь живёт флот: улучшайте корабли, меняйте колоду из 4 классов и растите Путь Командора. Когда будете готовы — жмите «НАЧАТЬ ДУЭЛЬ»." },
            { "tut.draft.title", "Сбор флота" },
            { "tut.draft.body", "Перед боем вы драфтите подкрепления: 3 выбора за раунд. Сверху — разведка флота врага. У каждого класса своя контра (×1.5 урона): смотрите подсказку «бьёт: …» и берите корабли против врага." },
            { "tut.battle.title", "Автобой" },
            { "tut.battle.body", "Дальше корабли сражаются сами. Исход решает ваш драфт: верные контры и численность. Смотрите, как это работает!" },
            { "tut.result.title", "Жизни и победа" },
            { "tut.result.body", "Проигравший раунд теряет жизнь — их по 4. Матч идёт, пока кто-то не потеряет все. Отстаёте по жизням — получите дополнительный выбор в драфте." },

            { "error.title", "Контент не найден" },
            { "error.body", "Выполните в редакторе меню:\n\nStar Draft → Generate Default Content\n\nЗатем снова нажмите Play." },

            { "ship.0.name", "Искра" }, { "ship.1.name", "Стриж" }, { "ship.2.name", "Бастион" },
            { "ship.3.name", "Копьё" }, { "ship.4.name", "Вектор" }, { "ship.5.name", "Пульсар" },
            { "ship.6.name", "Оса" }, { "ship.7.name", "Фантом" }, { "ship.8.name", "Цитадель" },
            { "ship.9.name", "Разлом" }, { "ship.10.name", "Эгида" }, { "ship.11.name", "Левиафан" }
        };

        public static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            { "common.back", "‹ Back" },
            { "common.ok", "GOT IT" },
            { "common.to_hangar", "TO HANGAR" },

            { "hangar.bridge", "COMMAND BRIDGE" },
            { "hangar.title", "Hangar" },
            { "hangar.currencies", "{0} League   ·   {1} trophies   ·   {2} cr." },
            { "hangar.commander_strip", "COMMANDER PATH · lvl {0}" },
            { "hangar.your_fleet", "YOUR FLEET" },
            { "hangar.collection", "Collection" },
            { "hangar.unlocked", "{0} / {1} unlocked" },
            { "hangar.collection_hint", "Tap a ship to upgrade it or change your deck." },
            { "hangar.start_duel", "START DUEL" },

            { "ship.locked", "locked · {0} trophies" },
            { "ship.in_deck", "in deck · lvl {0}" },
            { "ship.reserve", "reserve · lvl {0}" },
            { "ship.beats", "beats: {0}" },

            { "role.swarm", "Drone Swarm" },
            { "role.interceptor", "Interceptor" },
            { "role.bulwark", "Bulwark" },
            { "role.lance", "Lance" },
            { "role.escort", "Escort" },
            { "role.dreadnought", "Dreadnought" },

            { "league.bronze", "Bronze" },
            { "league.silver", "Silver" },
            { "league.gold", "Gold" },
            { "league.platinum", "Platinum" },
            { "league.diamond", "Diamond" },
            { "league.legend", "Legend" },

            { "cmd.tag", "ACCOUNT PROGRESS" },
            { "cmd.title", "Commander Path" },
            { "cmd.level", "Level {0} / {1}" },
            { "cmd.bonus", "+{0}% hull and damage to your whole fleet" },
            { "cmd.max", "Max level" },
            { "cmd.xp_to_next", "XP {0} / {1} to next level" },
            { "cmd.desc", "The Commander Path grows every match: +{0} XP per battle and +{1} more for a win. Each level grants +{2}% hull and damage to all your ships in battle." },
            { "cmd.total_xp", "Total XP: {0}" },

            { "draft.tag", "ORBITAL DUEL · ROUND {0}" },
            { "draft.title", "Fleet Draft" },
            { "lives", "Your lives {0} / {1}      ·      Bot {2} / {3}" },
            { "draft.enemy_fleet", "Enemy fleet:  {0}" },
            { "draft.your_formation", "YOUR FORMATION" },
            { "draft.pick_n", "Pick {0} of {1}" },
            { "draft.comeback", "Extra pick for falling behind" },
            { "draft.one_order", "One order takes effect at once" },
            { "offer.upgrade", "Upgrade · squad level +1" },
            { "offer.double", "Double · +{0} to the line" },
            { "offer.reinforce", "Reinforce · +{0} to the line" },

            { "battle.tag", "CONTACT · ROUND {0}" },
            { "battle.enemy", "ENEMY" },
            { "battle.autobattle", "Auto-battle" },
            { "battle.timer", "Auto-battle · {0}s" },
            { "battle.arena", "Arena: {0}" },

            { "result.match_over", "DUEL OVER" },
            { "result.round_over", "ROUND RESULT" },
            { "result.win", "Victory" },
            { "result.lose", "Defeat" },
            { "result.draw", "Draw" },
            { "result.strength", "Fleet strength after battle\nYou {0}      ·      Bot {1}" },
            { "result.final_note", "Lives {0} : {1}      ·      {2} cr., {3} trophies" },
            { "result.draw_note", "Both fleets lost a life." },
            { "result.rival_comeback", "The bot gets an extra pick next draft." },
            { "result.player_comeback", "You get an extra pick next draft." },
            { "result.next_round", "NEXT ROUND" },
            { "result.reward", "Reward: +{0} cr   ·   {1:+0;-0;0} trophies" },

            { "detail.level_squad", "Level {0} / {1}      ·      Squad {2}" },
            { "detail.stats", "Hull {0}      Damage {1}      Range {2}" },
            { "detail.counters", "Strong vs: {0}   ·   weak to: {1}" },
            { "detail.locked", "Ship locked.\nUnlocks at {0} trophies (your peak: {1})." },
            { "detail.upgrade", "Upgrade · {0} cr.   (you have {1})" },
            { "detail.in_deck", "In your deck" },
            { "detail.add_to_deck", "Add to deck" },

            { "replace.title", "Replace which ship?" },
            { "replace.subtitle", "joining the deck: {0}" },
            { "replace.slot", "slot {0}  ·  lvl {1}" },

            { "tut.tag", "TUTORIAL" },
            { "tut.hangar.title", "Welcome, Commander!" },
            { "tut.hangar.body", "This is your hangar. Your fleet lives here: upgrade ships, swap your 4-class deck, and grow the Commander Path. When ready, hit START DUEL." },
            { "tut.draft.title", "Fleet Draft" },
            { "tut.draft.body", "Before battle you draft reinforcements: 3 picks per round. Up top is enemy fleet intel. Each class has a counter (×1.5 damage): watch the 'beats: …' hint and pick ships that counter the enemy." },
            { "tut.battle.title", "Auto-battle" },
            { "tut.battle.body", "Now the ships fight on their own. Your draft decides it: the right counters and numbers. Watch how it plays out!" },
            { "tut.result.title", "Lives & victory" },
            { "tut.result.body", "The round loser loses a life — 4 each. The match runs until someone loses them all. Behind on lives? You get an extra draft pick." },

            { "error.title", "Content not found" },
            { "error.body", "Run the editor menu:\n\nStar Draft → Generate Default Content\n\nThen press Play again." },

            { "ship.0.name", "Spark" }, { "ship.1.name", "Swift" }, { "ship.2.name", "Bastion" },
            { "ship.3.name", "Lance" }, { "ship.4.name", "Vector" }, { "ship.5.name", "Pulsar" },
            { "ship.6.name", "Wasp" }, { "ship.7.name", "Phantom" }, { "ship.8.name", "Citadel" },
            { "ship.9.name", "Rift" }, { "ship.10.name", "Aegis" }, { "ship.11.name", "Leviathan" }
        };
    }
}
