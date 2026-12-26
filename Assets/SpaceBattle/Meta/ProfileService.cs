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
        const string Key = "stardraft.profile.v1";

        readonly ISaveStore store;
        readonly ShipDatabase db;
        readonly BalanceConfig balance;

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
            var profile = new PlayerProfile();
            if (store.Has(Key))
            {
                try { JsonUtility.FromJsonOverwrite(store.GetString(Key), profile); }
                catch (ArgumentException) { profile = new PlayerProfile(); }
            }
            Normalize(profile);
            Profile = profile;
            ResolveLanguage();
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
            store.SetString(Key, JsonUtility.ToJson(Profile));
            store.Flush();
        }
    }
}
