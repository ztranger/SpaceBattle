using System;
using UnityEngine;
using SpaceBattle.Core.Model;
using SpaceBattle.Data;

namespace SpaceBattle.Meta
{
    /// <summary>
    /// Owns the player's profile: load/normalize/save, unlocks, upgrades, deck
    /// edits, match rewards, and building a Core Loadout for a match. All profile
    /// mutations go through here so persistence and validation stay consistent.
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

        public ProfileService(ISaveStore store, ShipDatabase db, BalanceConfig balance)
        {
            this.store = store;
            this.db = db;
            this.balance = balance;
            Load();
        }

        public void Load()
        {
            var profile = Read(SaveKey) ?? Read(BackupKey)
                ?? new PlayerProfile { version = ProfileMigrations.CurrentVersion };
            Normalize(profile);
            Profile = profile;
            ResolveLanguage();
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

        void Normalize(PlayerProfile p)
        {
            p.credits = Math.Max(0, p.credits);
            p.trophies = Math.Max(0, p.trophies);
            p.peakTrophies = Math.Max(p.peakTrophies, p.trophies);
            p.commanderXp = Math.Max(0, p.commanderXp);
            p.tutorialSeen = Math.Max(0, p.tutorialSeen);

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

        public void GrantMatchRewards(int outcome)
        {
            Economy.ApplyMatchResult(Profile, balance, outcome);
            Profile.commanderXp += balance.commanderXpPerMatch + (outcome > 0 ? balance.commanderXpWinBonus : 0);
            Save();
        }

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
