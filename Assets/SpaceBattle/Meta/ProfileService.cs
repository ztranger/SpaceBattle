using System;
using System.Collections.Generic;
using UnityEngine;
using SpaceBattle.Core.Model;
using SpaceBattle.Data;

namespace SpaceBattle.Meta
{
    /// <summary>
    /// Owns the player's profile: load/normalize/save, unlocks, upgrades, deck
    /// edits, match rewards, and building a Core Loadout for a match. All profile
    /// mutations go through here, or through Daily for what starts anew each day, Mastery for
    /// the ships' own progress and looks, Achievements for statistics, Season and Weekend for
    /// what follows the calendar and Reminders for the player's answer about them, so persistence
    /// and validation stay consistent.
    /// </summary>
    public sealed class ProfileService
    {
        /// <summary>The live save. The key name is historical; the format version is PlayerProfile.version.</summary>
        public const string SaveKey = "stardraft.profile.v1";
        /// <summary>The previous good save, used when the live one is missing or unreadable.</summary>
        public const string BackupKey = SaveKey + ".bak";
        /// <summary>Raw text of a save this build could not fully read (corrupt or from a newer build).</summary>
        public const string RescueKey = SaveKey + ".rescue";

        readonly ISaveStore store;
        readonly ShipDatabase db;
        readonly BalanceConfig balance;

        string lastGoodJson; // becomes the backup on the next Save

        public PlayerProfile Profile { get; private set; }
        public DailyService Daily { get; }
        public MasteryService Mastery { get; }
        public AchievementService Achievements { get; }
        public SeasonService Season { get; }
        public WeekendService Weekend { get; }
        public ReminderService Reminders { get; }

        /// <param name="now">Local time, the device clock by default.</param>
        public ProfileService(ISaveStore store, ShipDatabase db, BalanceConfig balance, Func<DateTime> now = null)
        {
            this.store = store;
            this.db = db;
            this.balance = balance;
            now = now ?? (() => DateTime.Now);
            Daily = new DailyService(this, db, balance, now);
            Mastery = new MasteryService(this, balance);
            Achievements = new AchievementService(this, balance);
            Season = new SeasonService(this, balance);
            Weekend = new WeekendService(this, db, balance);
            Reminders = new ReminderService(this, balance, now);
            Load();
        }

        public void Load()
        {
            var profile = Read(SaveKey) ?? Read(BackupKey)
                ?? new PlayerProfile { version = ProfileMigrations.CurrentVersion };
            Normalize(profile);
            Profile = profile;
            Season.Normalize();
            Mastery.Normalize(db.Count);
            Achievements.Normalize();
            ResolveLanguage();
            if (PlayerName.IsValid(profile.name)) return;
            profile.name = PlayerName.Default();
            Save(); // or the next launch would give another one
        }

        /// <summary>Reads and migrates one stored save; null if it is missing or unreadable.</summary>
        PlayerProfile Read(string key)
        {
            if (!store.Has(key)) return null;
            string json = store.GetString(key);
            if (!TryParse(json, out var profile))
            {
                Rescue(key, json, "is unreadable");
                return null;
            }

            if (profile.version > ProfileMigrations.CurrentVersion)
            {
                // Older build opened a newer save: fields it does not know will be
                // dropped on the next Save, so keep the original text.
                Rescue(key, json, $"has newer version {profile.version}");
                profile.version = ProfileMigrations.CurrentVersion;
            }
            else
            {
                ProfileMigrations.Upgrade(profile);
            }

            lastGoodJson = json;
            return profile;
        }

        static bool TryParse(string json, out PlayerProfile profile)
        {
            // Every real save carries a version, so 0 after parsing means "not a save".
            profile = new PlayerProfile { version = 0 };
            if (string.IsNullOrWhiteSpace(json)) return false;
            try { JsonUtility.FromJsonOverwrite(json, profile); }
            catch (ArgumentException) { return false; }
            return profile.version >= 1;
        }

        void Rescue(string key, string json, string reason)
        {
            Debug.LogWarning($"[Star Draft] Save '{key}' {reason}; original text kept under '{RescueKey}'.");
            if (key != SaveKey && store.Has(RescueKey)) return; // the live save matters more than its backup
            store.SetString(RescueKey, json);
            store.Flush();
        }

        void ResolveLanguage()
        {
            string lang = string.IsNullOrEmpty(Profile.lang)
                ? (Application.systemLanguage == SystemLanguage.Russian ? "ru" : "en")
                : Profile.lang;
            Loc.SetLanguage(lang);
        }

        public string Language => Loc.Language;

        public void SetLanguage(string lang)
        {
            Profile.lang = lang;
            Loc.SetLanguage(lang);
            Save();
        }

        public void SetShipArtStyle(ShipArtStyle style)
        {
            if (!Enum.IsDefined(typeof(ShipArtStyle), style) || Profile.shipArtStyle == style) return;
            Profile.shipArtStyle = style;
            Save();
        }

        void Normalize(PlayerProfile p)
        {
            if (!Enum.IsDefined(typeof(ShipArtStyle), p.shipArtStyle)) p.shipArtStyle = ShipArtStyle.Classic;
            p.renames = Math.Max(0, p.renames);
            p.credits = Math.Max(0, p.credits);
            p.trophies = Math.Max(0, p.trophies);
            p.peakTrophies = Math.Max(p.peakTrophies, p.trophies);
            p.commanderXp = Math.Max(0, p.commanderXp);
            p.commanderPaid = Mathf.Clamp(p.commanderPaid, 1, Math.Max(1, balance.maxCommanderLevel));
            p.tutorialSeen = Math.Max(0, p.tutorialSeen);
            p.cores = Math.Max(0, p.cores);
            p.daily = p.daily ?? new DailyState();
            p.daily.quests = p.daily.quests ?? new DailyQuest[0];
            p.daily.giftCount = Math.Max(0, p.daily.giftCount);

            int n = db.Count;
            var levels = new int[n];
            for (int i = 0; i < n; i++)
            {
                int src = (p.levels != null && i < p.levels.Length) ? p.levels[i] : 1;
                levels[i] = Mathf.Clamp(src, 1, balance.maxShipLevel);
            }
            p.levels = levels;

            if (!ValidDeck(p)) p.deck = DefaultDeck(n);
        }

        static int[] DefaultDeck(int n)
        {
            int size = Math.Min(4, n);
            var deck = new int[size];
            for (int i = 0; i < size; i++) deck[i] = i;
            return deck;
        }

        bool ValidDeck(PlayerProfile p)
        {
            if (p.deck == null || p.deck.Length == 0) return false;
            for (int i = 0; i < p.deck.Length; i++)
            {
                int id = p.deck[i];
                if (id < 0 || id >= db.Count || !IsUnlocked(p, id)) return false;
                if (Array.IndexOf(p.deck, id) != i) return false; // reject duplicates
            }
            return true;
        }

        public bool IsUnlocked(int id) => IsUnlocked(Profile, id);

        bool IsUnlocked(PlayerProfile p, int id)
        {
            var def = db.GetById(id);
            return def != null && p.peakTrophies >= def.UnlockTrophies;
        }

        public int UpgradeCost(int id) => Economy.UpgradeCost(balance, Profile.levels[id]);

        public int CommanderLevel => CommanderPath.Level(Profile.commanderXp, balance);
        public int CommanderBonusPercent => CommanderPath.BonusPercent(CommanderLevel, balance);

        public int LeagueTier => League.Tier(Profile.trophies, balance);
        public string LeagueName => League.Name(Profile.trophies, balance);

        public bool HasSeenTip(int tip) => (Profile.tutorialSeen & (1 << tip)) != 0;

        public void MarkTipSeen(int tip)
        {
            Profile.tutorialSeen |= 1 << tip;
            Save();
        }

        /// <summary>Makes the first-time tips appear again.</summary>
        public void ForgetTips()
        {
            Profile.tutorialSeen = 0;
            Save();
        }

        public bool IsOn(GameOption option) => (Profile.optionsOff & 1 << (int)option) == 0;

        public void Toggle(GameOption option)
        {
            Profile.optionsOff ^= 1 << (int)option;
            Save();
        }

        public int FreeRenamesLeft => Math.Max(0, balance.freeRenames - Profile.renames);

        /// <summary>Cores for the next change of the name, 0 while it is free.</summary>
        public int RenameCost => FreeRenamesLeft > 0 ? 0 : balance.renameCores;

        /// <summary>Whether the text makes a new name the player can afford.</summary>
        public bool CanRename(string text)
        {
            string name = PlayerName.Clean(text);
            return PlayerName.IsValid(name) && name != Profile.name && Profile.cores >= RenameCost;
        }

        public bool TryRename(string text)
        {
            if (!CanRename(text)) return false;
            Profile.cores -= RenameCost;
            Profile.renames++;
            Profile.name = PlayerName.Clean(text);
            Save();
            return true;
        }

        public bool TryUpgrade(int id)
        {
            if (!IsUnlocked(id) || Profile.levels[id] >= balance.maxShipLevel) return false;
            int cost = UpgradeCost(id);
            if (Profile.credits < cost) return false;
            Profile.credits -= cost;
            Profile.levels[id]++;
            Save();
            return true;
        }

        public bool TrySetDeckSlot(int slot, int id)
        {
            if ((uint)slot >= (uint)Profile.deck.Length) return false;
            if (!IsUnlocked(id) || Array.IndexOf(Profile.deck, id) >= 0) return false;
            Profile.deck[slot] = id;
            Save();
            return true;
        }

        public Loadout BuildLoadout() => new Loadout(Profile.deck, Profile.levels);

        /// <summary>Moves the day, and with it the season and the week, to the current date.</summary>
        public void Refresh(out bool newDay, out bool newSeason)
        {
            newDay = Daily.Refresh();
            newSeason = Season.Refresh();
            Weekend.Refresh();
        }

        /// <param name="forTrophies">False for the weekend event.</param>
        /// <param name="ownFleet">False if the fleet was lent: the player's ships then learn nothing.</param>
        public MatchRewards GrantMatchRewards(int outcome, bool forTrophies = true, bool ownFleet = true)
        {
            int credits = Profile.credits, trophies = Profile.trophies, peak = Profile.peakTrophies, level = CommanderLevel;
            Economy.ApplyMatchResult(Profile, balance, outcome, forTrophies);
            Profile.season.peak = Math.Max(Profile.season.peak, Profile.trophies);
            Profile.commanderXp += balance.commanderXpPerMatch + (outcome > 0 ? balance.commanderXpWinBonus : 0);
            var rewards = new MatchRewards();
            rewards.Credits = Profile.credits - credits;
            if (ownFleet) Mastery.OnMatchFinished(outcome, rewards);
            PayCommanderPath(rewards);
            Save();

            var newShips = new List<int>();
            foreach (var ship in db.Ships)
                if (ship != null && ship.UnlockTrophies > peak && ship.UnlockTrophies <= Profile.peakTrophies) newShips.Add(ship.Id);
            rewards.Trophies = Profile.trophies - trophies;
            rewards.NewShips = newShips;
            rewards.NewLeague = League.Tier(Profile.peakTrophies, balance) > League.Tier(peak, balance);
            rewards.NewCommanderLevel = CommanderLevel > level ? CommanderLevel : 0;
            return rewards;
        }

        /// <summary>
        /// A duel the player gave up: a defeat that pays nothing and moves no quest, level or season forward.
        /// Otherwise starting duels only to surrender would be the fastest way to earn.
        /// </summary>
        public MatchRewards TakeSurrender(MatchStats match)
        {
            int trophies = Profile.trophies;
            if (match.Mode == MatchMode.Ranked)
            {
                Economy.TakeLossTrophies(Profile, balance);
                Achievements.OnSurrender(match);
            }
            Save();
            return new MatchRewards { Trophies = Profile.trophies - trophies };
        }

        /// <summary>Pays for every level of the Commander Path not paid for yet, each once.</summary>
        void PayCommanderPath(MatchRewards rewards)
        {
            int credits = 0, cores = 0;
            var looks = new List<Cosmetic>();
            for (int level = Profile.commanderPaid + 1; level <= CommanderLevel; level++)
            {
                var reward = CommanderPath.RewardAt(level, balance);
                credits += reward.Credits;
                cores += reward.Cores;
                looks.AddRange(Mastery.CommanderLooks(level));
                Profile.commanderPaid = level;
            }
            Profile.credits += credits;
            Profile.cores += cores;
            rewards.CommanderReward = new Reward(credits, cores);
            rewards.CommanderCosmetics = looks;
        }

        /// <summary>The nearest ship to unlock, then the next league; null when nothing is left.</summary>
        public TrophyGoal NextGoal()
        {
            ShipDefinition next = null;
            int from = 0;
            foreach (var ship in db.Ships)
            {
                if (ship == null) continue;
                if (IsUnlocked(ship.Id)) from = Math.Max(from, ship.UnlockTrophies);
                else if (next == null || ship.UnlockTrophies < next.UnlockTrophies) next = ship;
            }
            if (next != null) return Goal(next, from, next.UnlockTrophies);

            int tier = LeagueTier;
            var leagues = balance.leagueTrophies;
            return leagues != null && tier + 1 < Math.Min(leagues.Length, League.Count) ? Goal(null, leagues[tier], leagues[tier + 1]) : null;
        }

        TrophyGoal Goal(ShipDefinition ship, int from, int target) => new TrophyGoal
        {
            Ship = ship,
            Target = target,
            Left = target - Profile.trophies,
            Ratio = Mathf.InverseLerp(from, target, Profile.trophies)
        };

        public void Save()
        {
            string json = JsonUtility.ToJson(Profile);
            if (lastGoodJson != null) store.SetString(BackupKey, lastGoodJson);
            store.SetString(SaveKey, json);
            store.Flush();
            lastGoodJson = json;
        }

        /// <summary>Deletes the save together with its backup and rescue copies.</summary>
        public static void DeleteSave(ISaveStore store)
        {
            store.Delete(SaveKey);
            store.Delete(BackupKey);
            store.Delete(RescueKey);
            store.Flush();
        }
    }
}
