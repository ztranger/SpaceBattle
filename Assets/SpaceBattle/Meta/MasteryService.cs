using System;
using System.Collections.Generic;
using SpaceBattle.Data;

namespace SpaceBattle.Meta
{
    /// <summary>
    /// Mastery of each ship and what it is spent on: looks. A ship gains XP for every match
    /// it is in the deck for. Each level takes more XP than the one before and gives a
    /// cosmetic or cores, but never strength.
    /// A cosmetic's id is its place in BalanceConfig.cosmetics plus one; 0 is the stock look.
    /// </summary>
    public sealed class MasteryService
    {
        readonly ProfileService profiles;
        readonly BalanceConfig balance;

        internal MasteryService(ProfileService profiles, BalanceConfig balance)
        {
            this.profiles = profiles;
            this.balance = balance;
        }

        ShipProgress Of(int ship) => profiles.Profile.ships[ship];

        // ---- Levels ----

        public int MaxLevel => Math.Max(1, balance.maxMasteryLevel);

        public int Level(int ship) => LevelFor(Of(ship).xp);

        public bool IsMax(int ship) => Level(ship) >= MaxLevel;

        /// <summary>XP gained within the current level, out of <see cref="XpForNext"/>.</summary>
        public int XpIntoLevel(int ship) => Of(ship).xp - XpAt(Level(ship));

        public int XpForNext(int ship) => Level(ship) * balance.masteryXpStep;

        /// <summary>Progress to the next level, 0..1; full at the last one.</summary>
        public float Ratio(int ship) => IsMax(ship) ? 1f : (float)XpIntoLevel(ship) / Math.Max(1, XpForNext(ship));

        /// <summary>Cores given for reaching a level.</summary>
        public int CoresAt(int level)
        {
            var cores = balance.masteryCores;
            return cores != null && level >= 1 && level <= cores.Length ? cores[level - 1] : 0;
        }

        /// <summary>Total XP needed for a level.</summary>
        int XpAt(int level) => balance.masteryXpStep * level * (level - 1) / 2;

        int LevelFor(int xp)
        {
            int level = 1;
            while (level < MaxLevel && xp >= XpAt(level + 1)) level++;
            return level;
        }

        /// <summary>Gives the deck its XP and pays for the new levels. The caller saves.</summary>
        internal void OnMatchFinished(int outcome, MatchRewards rewards)
        {
            int xp = balance.masteryXpPerMatch + (outcome > 0 ? balance.masteryXpWinBonus : 0);
            var risen = new List<int>();
            foreach (int ship in profiles.Profile.deck)
            {
                int before = Level(ship);
                Of(ship).xp += xp;
                int after = Level(ship);
                if (after > before) risen.Add(ship);
                for (int level = before + 1; level <= after; level++) rewards.MasteryCores += CoresAt(level);
            }
            profiles.Profile.cores += rewards.MasteryCores;
            rewards.MasteredShips = risen;
        }

        // ---- Looks ----

        public int CosmeticCount => balance.cosmetics != null ? balance.cosmetics.Length : 0;

        /// <summary>Null for the stock look.</summary>
        public Cosmetic Get(int id) => id > 0 && id <= CosmeticCount ? balance.cosmetics[id - 1] : null;

        /// <summary>What a level of the Commander Path gives to every ship.</summary>
        public IEnumerable<Cosmetic> CommanderLooks(int level)
        {
            for (int id = 1; id <= CosmeticCount; id++)
                if (Get(id).commanderLevel == level) yield return Get(id);
        }

        public int EquippedId(int ship, CosmeticSlot slot) => slot == CosmeticSlot.Paint ? Of(ship).paint : Of(ship).trail;

        /// <summary>What the ship wears; null for the stock look.</summary>
        public Cosmetic Equipped(int ship, CosmeticSlot slot) => Get(EquippedId(ship, slot));

        public bool Owns(int ship, int id)
        {
            if (id == 0) return true;
            var item = Get(id);
            if (item == null) return false;
            return (Of(ship).bought & Bit(id)) != 0
                || item.masteryLevel > 0 && Level(ship) >= item.masteryLevel
                || item.commanderLevel > 0 && profiles.CommanderLevel >= item.commanderLevel
                || item.season > 0 && profiles.Season.Has(id);
        }

        /// <summary>Puts an owned cosmetic on; id 0 returns the slot to stock.</summary>
        public bool TryEquip(int ship, CosmeticSlot slot, int id)
        {
            if (!Fits(ship, slot, id)) return false;
            Put(Of(ship), slot, id);
            profiles.Save();
            return true;
        }

        /// <summary>Buys a cosmetic for one ship and puts it on.</summary>
        public bool TryBuy(int ship, int id)
        {
            var item = Get(id);
            if (item == null || item.cores <= 0 || Owns(ship, id) || !profiles.IsUnlocked(ship)) return false;
            if (profiles.Profile.cores < item.cores) return false;
            profiles.Profile.cores -= item.cores;
            Of(ship).bought |= Bit(id);
            Put(Of(ship), item.slot, id);
            profiles.Save();
            return true;
        }

        bool Fits(int ship, CosmeticSlot slot, int id) => id == 0 || Owns(ship, id) && Get(id).slot == slot;

        static int Bit(int id) => 1 << (id - 1);

        static void Put(ShipProgress ship, CosmeticSlot slot, int id)
        {
            if (slot == CosmeticSlot.Paint) ship.paint = id;
            else ship.trail = id;
        }

        /// <summary>Makes a loaded profile safe to use: one record per ship, wearing only what it may.</summary>
        internal void Normalize(int shipCount)
        {
            var saved = profiles.Profile.ships;
            var ships = new ShipProgress[shipCount];
            for (int i = 0; i < shipCount; i++)
            {
                ships[i] = saved != null && i < saved.Length && saved[i] != null ? saved[i] : new ShipProgress();
                ships[i].xp = Math.Max(0, ships[i].xp);
            }
            profiles.Profile.ships = ships;
            for (int i = 0; i < shipCount; i++)
            {
                if (!Fits(i, CosmeticSlot.Paint, ships[i].paint)) ships[i].paint = 0;
                if (!Fits(i, CosmeticSlot.Trail, ships[i].trail)) ships[i].trail = 0;
            }
        }
    }
}
