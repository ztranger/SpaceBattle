using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using SpaceBattle.Core.Ships;
using SpaceBattle.Data;

namespace SpaceBattle.EditorTools
{
    /// <summary>
    /// One-click generator for the default roster, ShipDatabase and BalanceConfig.
    /// Assets land in Data/Resources so the runtime can Resources.Load them.
    /// Re-running updates the existing assets in place. Menu: Star Draft.
    /// </summary>
    public static class ContentGenerator
    {
        const string Dir = "Assets/SpaceBattle/Data/Resources";

        struct Row
        {
            public int id;
            public string name;
            public ShipRole role;
            public int squad, hp, dmg, reload;
            public float range, speed;
            public int unlock;
            public string desc;
        }

        static readonly Row[] Roster =
        {
            new Row { id = 0, name = "Искра",   role = ShipRole.Swarm,       squad = 3, hp = 31,  dmg = 6,  reload = 12, range = 12, speed = 11, unlock = 0,  desc = "Рой лёгких дронов. Давит числом." },
            new Row { id = 1, name = "Стриж",   role = ShipRole.Interceptor, squad = 2, hp = 48,  dmg = 9,  reload = 13, range = 16, speed = 13, unlock = 0,  desc = "Быстрый перехватчик лёгких целей." },
            new Row { id = 2, name = "Бастион", role = ShipRole.Bulwark,     squad = 1, hp = 160, dmg = 16, reload = 23, range = 12, speed = 7,  unlock = 0,  desc = "Броненосец, держит линию." },
            new Row { id = 3, name = "Копьё",   role = ShipRole.Lance,       squad = 1, hp = 57,  dmg = 26, reload = 22, range = 38, speed = 6,  unlock = 0,  desc = "Дальний снайпер по одиночной цели." },
            new Row { id = 4, name = "Вектор",  role = ShipRole.Escort,      squad = 2, hp = 52,  dmg = 7,  reload = 11, range = 22, speed = 9,  unlock = 0,  desc = "Универсальный эскорт, прикрывает фланги." },
            new Row { id = 5, name = "Пульсар", role = ShipRole.Dreadnought, squad = 1, hp = 89,  dmg = 36, reload = 34, range = 32, speed = 7,  unlock = 20,  desc = "Тяжёлый дредноут. Открывается за 20 трофеев." },

            new Row { id = 6,  name = "Оса",      role = ShipRole.Swarm,       squad = 4, hp = 26,  dmg = 5,  reload = 10, range = 14, speed = 12, unlock = 50,  desc = "Сверхрой: ещё больше дронов, ещё слабее каждый." },
            new Row { id = 7,  name = "Фантом",   role = ShipRole.Interceptor, squad = 2, hp = 42,  dmg = 14, reload = 11, range = 18, speed = 15, unlock = 80,  desc = "Стеклянная пушка: очень быстрый и хрупкий." },
            new Row { id = 8,  name = "Цитадель", role = ShipRole.Bulwark,     squad = 1, hp = 240, dmg = 20, reload = 26, range = 14, speed = 6,  unlock = 120, desc = "Сверхброненосец, неприступная стена." },
            new Row { id = 9,  name = "Разлом",   role = ShipRole.Lance,       squad = 1, hp = 50,  dmg = 34, reload = 28, range = 48, speed = 5,  unlock = 160, desc = "Орудие экстремальной дальности." },
            new Row { id = 10, name = "Эгида",    role = ShipRole.Escort,      squad = 2, hp = 78,  dmg = 11, reload = 13, range = 24, speed = 8,  unlock = 220, desc = "Прочный эскорт поддержки." },
            new Row { id = 11, name = "Левиафан", role = ShipRole.Dreadnought, squad = 1, hp = 150, dmg = 52, reload = 40, range = 36, speed = 6,  unlock = 320, desc = "Флагманский капитал-корабль, апекс огневой мощи." }
        };

        [MenuItem("Star Draft/Generate Default Content")]
        public static void Generate()
        {
            EnsureFolders();

            var defs = new List<ShipDefinition>();
            foreach (var r in Roster)
            {
                string path = $"{Dir}/Ship_{r.id:00}_{r.role}.asset";
                var def = AssetDatabase.LoadAssetAtPath<ShipDefinition>(path);
                if (def == null)
                {
                    def = ScriptableObject.CreateInstance<ShipDefinition>();
                    AssetDatabase.CreateAsset(def, path);
                }
                def.EditorInit(r.id, r.name, r.role, r.squad, r.hp, r.dmg, r.reload, r.range, r.speed, r.unlock, r.desc);
                EditorUtility.SetDirty(def);
                defs.Add(def);
            }

            var db = LoadOrCreate<ShipDatabase>($"{Dir}/ShipDatabase.asset");
            db.EditorSetShips(defs);
            EditorUtility.SetDirty(db);

            var balance = LoadOrCreate<BalanceConfig>($"{Dir}/BalanceConfig.asset");
            EditorUtility.SetDirty(balance);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Star Draft] Generated {defs.Count} ships, ShipDatabase and BalanceConfig in {Dir}");
        }

        // Wipes the player profile so the next run starts fresh (first-match tutorial,
        // unlocks, currencies). Key mirrors ProfileService.Key.
        [MenuItem("Star Draft/Reset Save")]
        public static void ResetSave()
        {
            PlayerPrefs.DeleteKey("stardraft.profile.v1");
            PlayerPrefs.Save();
            Debug.Log("[Star Draft] Save cleared (profile reset).");
        }

        static void EnsureFolders()
        {
            CreateFolder("Assets/SpaceBattle");
            CreateFolder("Assets/SpaceBattle/Data");
            CreateFolder("Assets/SpaceBattle/Data/Resources");
        }

        static void CreateFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }
    }
}
