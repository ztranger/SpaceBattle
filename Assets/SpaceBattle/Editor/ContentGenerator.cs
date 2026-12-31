using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using SpaceBattle.Core.Ships;
using SpaceBattle.Data;
using SpaceBattle.Meta;

namespace SpaceBattle.EditorTools
{
    /// <summary>
    /// One-click generator for the default roster, ShipDatabase and BalanceConfig.
    /// Assets land in Data/Resources so the runtime can Resources.Load them.
    /// Re-running only adds what is missing, so inspector edits are safe. Menu: Star Draft.
    /// </summary>
    public static class ContentGenerator
    {
        const string Dir = "Assets/SpaceBattle/Data/Resources";
        const string ArtDir = "Assets/SpaceBattle/Art/Ships";

        struct Row
        {
            public int id;
            public string name;
            public ShipRole role;
            public int squad, hp, dmg, reload;
            public float range, speed;
            public int unlock;
            public string desc;
            public string art;
            public float size, turn;
            public Color32 color;
        }

        static readonly Row[] Roster =
        {
            new Row { id = 0, name = "Искра",   role = ShipRole.Swarm,       squad = 3, hp = 370,  dmg = 74,  reload = 12, range = 14, speed = 13, unlock = 0,  desc = "Рой лёгких дронов. Давит числом.", art = "Ship_00_Spark", size = 50, turn = 420, color = new Color32(90, 237, 211, 255) },
            new Row { id = 1, name = "Стриж",   role = ShipRole.Interceptor, squad = 2, hp = 540,  dmg = 102,  reload = 13, range = 16, speed = 13, unlock = 0,  desc = "Быстрый перехватчик лёгких целей.", art = "Ship_01_Swift", size = 66, turn = 440, color = new Color32(141, 188, 255, 255) },
            new Row { id = 2, name = "Бастион", role = ShipRole.Bulwark,     squad = 1, hp = 1700, dmg = 170, reload = 22, range = 12, speed = 7,  unlock = 0,  desc = "Броненосец, держит линию.", art = "Ship_02_Bastion", size = 88, turn = 120, color = new Color32(251, 193, 104, 255) },
            new Row { id = 3, name = "Копьё",   role = ShipRole.Lance,       squad = 1, hp = 650,  dmg = 268, reload = 22, range = 28, speed = 7,  unlock = 0,  desc = "Дальний снайпер по одиночной цели.", art = "Ship_03_Lance", size = 84, turn = 150, color = new Color32(194, 162, 255, 255) },
            new Row { id = 4, name = "Вектор",  role = ShipRole.Escort,      squad = 2, hp = 540,  dmg = 64,  reload = 11, range = 22, speed = 9,  unlock = 0,  desc = "Универсальный эскорт, прикрывает фланги.", art = "Ship_04_Vector", size = 68, turn = 270, color = new Color32(216, 228, 107, 255) },
            new Row { id = 5, name = "Пульсар", role = ShipRole.Dreadnought, squad = 1, hp = 980,  dmg = 370, reload = 34, range = 28, speed = 7,  unlock = 20,  desc = "Тяжёлый дредноут. Открывается за 20 трофеев.", art = "Ship_05_Pulsar", size = 94, turn = 110, color = new Color32(255, 142, 175, 255) },

            new Row { id = 6,  name = "Оса",      role = ShipRole.Swarm,       squad = 4, hp = 285,  dmg = 54,  reload = 10, range = 14, speed = 12, unlock = 50,  desc = "Сверхрой: ещё больше дронов, ещё слабее каждый.", art = "Ship_06_Wasp", size = 48, turn = 440, color = new Color32(120, 220, 170, 255) },
            new Row { id = 7,  name = "Фантом",   role = ShipRole.Interceptor, squad = 2, hp = 300,  dmg = 100, reload = 11, range = 23, speed = 15, unlock = 80,  desc = "Стеклянная пушка: очень быстрый и хрупкий.", art = "Ship_07_Phantom", size = 74, turn = 480, color = new Color32(120, 160, 230, 255) },
            new Row { id = 8,  name = "Цитадель", role = ShipRole.Bulwark,     squad = 1, hp = 2150, dmg = 215, reload = 26, range = 14, speed = 6,  unlock = 120, desc = "Сверхброненосец, неприступная стена.", art = "Ship_08_Citadel", size = 104, turn = 90, color = new Color32(240, 170, 110, 255) },
            new Row { id = 9,  name = "Разлом",   role = ShipRole.Lance,       squad = 1, hp = 490,  dmg = 270, reload = 28, range = 50, speed = 5,  unlock = 160, desc = "Орудие экстремальной дальности.", art = "Ship_09_Rift", size = 96, turn = 110, color = new Color32(168, 140, 240, 255) },
            new Row { id = 10, name = "Эгида",    role = ShipRole.Escort,      squad = 2, hp = 560,  dmg = 76, reload = 13, range = 26, speed = 10,  unlock = 220, desc = "Прочный эскорт поддержки.", art = "Ship_10_Aegis", size = 78, turn = 240, color = new Color32(198, 224, 130, 255) },
            new Row { id = 11, name = "Левиафан", role = ShipRole.Dreadnought, squad = 1, hp = 2120, dmg = 500, reload = 60, range = 28, speed = 6,  unlock = 320, desc = "Флагманский капитал-корабль, апекс огневой мощи.", art = "Ship_11_Leviathan", size = 120, turn = 70, color = new Color32(240, 120, 150, 255) }
        };

        static ShipLook Look(Row r)
            => new ShipLook(AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtDir}/{r.art}.png"), r.size, r.turn, r.color);

        [MenuItem("Star Draft/Generate Default Content")]
        public static void Generate()
        {
            int created = GenerateInto(Dir, false);
            Debug.Log($"[Star Draft] Content ready in {Dir}: {created} ships created, existing assets left untouched.");
        }

        [MenuItem("Star Draft/Reset Default Ships...")]
        public static void ResetDefaultShips()
        {
            if (!EditorUtility.DisplayDialog("Reset default ships",
                $"Overwrite the stats of the {Roster.Length} default ships with the values from ContentGenerator? " +
                "Inspector edits to them will be lost. Other ships and BalanceConfig are not touched.",
                "Reset", "Cancel")) return;
            GenerateInto(Dir, true);
            Debug.Log($"[Star Draft] {Roster.Length} default ships reset.");
        }

        /// <summary>
        /// Adds whatever default content is missing in <paramref name="dir"/> and returns
        /// the number of ships created. Existing ships keep their inspector values unless
        /// <paramref name="resetDefaults"/> is set; ships outside the roster always do.
        /// </summary>
        public static int GenerateInto(string dir, bool resetDefaults)
        {
            CreateFolder(dir);

            var db = LoadOrCreate<ShipDatabase>($"{dir}/ShipDatabase.asset");
            LoadOrCreate<BalanceConfig>($"{dir}/BalanceConfig.asset");

            var ships = new List<ShipDefinition>();
            foreach (var ship in db.Ships)
                if (ship != null) ships.Add(ship);
            foreach (string guid in AssetDatabase.FindAssets("t:ShipDefinition", new[] { dir }))
            {
                var ship = AssetDatabase.LoadAssetAtPath<ShipDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (ship != null && !ships.Exists(s => s.Id == ship.Id)) ships.Add(ship);
            }

            int created = 0;
            foreach (var r in Roster)
            {
                var def = ships.Find(s => s.Id == r.id);
                bool isNew = def == null;
                if (!isNew && !resetDefaults) continue;

                if (isNew) def = ScriptableObject.CreateInstance<ShipDefinition>();
                def.EditorInit(r.id, r.name, r.role, r.squad, r.hp, r.dmg, r.reload, r.range, r.speed, r.unlock, r.desc, Look(r));
                if (isNew)
                {
                    AssetDatabase.CreateAsset(def, AssetDatabase.GenerateUniqueAssetPath($"{dir}/Ship_{r.id:00}_{r.role}.asset"));
                    ships.Add(def);
                    created++;
                }
                EditorUtility.SetDirty(def);
            }

            if (!SameShips(db.Ships, ships))
            {
                db.EditorSetShips(ships);
                EditorUtility.SetDirty(db);
            }
            AssetDatabase.SaveAssets();
            return created;
        }

        static bool SameShips(IReadOnlyList<ShipDefinition> a, List<ShipDefinition> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < b.Count; i++)
                if (a[i] != b[i]) return false;
            return true;
        }

        // Wipes the player profile so the next run starts fresh (first-match tutorial,
        // unlocks, currencies).
        [MenuItem("Star Draft/Reset Save")]
        public static void ResetSave()
        {
            ProfileService.DeleteSave(new PlayerPrefsSaveStore());
            Debug.Log("[Star Draft] Save cleared (profile reset).");
        }

        static void CreateFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            CreateFolder(parent);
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
