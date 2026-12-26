using UnityEngine;
using SpaceBattle.Core.Ships;

namespace SpaceBattle.Data
{
    /// <summary>
    /// Designer-authored ship data as a ScriptableObject. Implements the Core
    /// IShipArchetype contract so the simulation can consume it without a Unity
    /// dependency. Create via the asset menu or the content generator.
    /// </summary>
    [CreateAssetMenu(menuName = "Star Draft/Ship Definition", fileName = "Ship")]
    public sealed class ShipDefinition : ScriptableObject, IShipArchetype
    {
        [SerializeField] int id;
        [SerializeField] string displayName = "Ship";
        [SerializeField] ShipRole role;
        [SerializeField, Min(1)] int squadSize = 1;
        [SerializeField, Min(1)] int baseHealth = 50;
        [SerializeField, Min(1)] int baseDamage = 10;
        [SerializeField, Min(1)] int reloadTicks = 15;
        [SerializeField, Min(1f)] float range = 20f;
        [SerializeField, Min(1f)] float speed = 9f;
        [SerializeField, Min(0)] int unlockTrophies;
        [SerializeField, TextArea(2, 4)] string description;
        [SerializeField] ShipLook look = new ShipLook(new Color32(166, 190, 207, 255), 0.62f, 0.9f, -0.38f);

        public int Id => id;
        public string DisplayName => displayName;
        public ShipRole Role => role;
        public int SquadSize => squadSize;
        public int BaseHealth => baseHealth;
        public int BaseDamage => baseDamage;
        public int ReloadTicks => reloadTicks;
        public float Range => range;
        public float Speed => speed;
        public int UnlockTrophies => unlockTrophies;
        public string Description => description;
        public ShipLook Look => look;

#if UNITY_EDITOR
        public void EditorInit(int id, string displayName, ShipRole role, int squadSize,
            int baseHealth, int baseDamage, int reloadTicks, float range, float speed,
            int unlockTrophies, string description, ShipLook? look = null)
        {
            this.id = id;
            this.displayName = displayName;
            this.role = role;
            this.squadSize = squadSize;
            this.baseHealth = baseHealth;
            this.baseDamage = baseDamage;
            this.reloadTicks = reloadTicks;
            this.range = range;
            this.speed = speed;
            this.unlockTrophies = unlockTrophies;
            this.description = description;
            if (look.HasValue) this.look = look.Value;
        }
#endif
    }
}
