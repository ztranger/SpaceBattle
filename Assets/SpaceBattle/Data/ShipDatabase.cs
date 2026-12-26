using System.Collections.Generic;
using UnityEngine;
using SpaceBattle.Core.Ships;

namespace SpaceBattle.Data
{
    /// <summary>The full roster. Builds a Core ShipCatalog for the simulation.</summary>
    [CreateAssetMenu(menuName = "Star Draft/Ship Database", fileName = "ShipDatabase")]
    public sealed class ShipDatabase : ScriptableObject
    {
        [SerializeField] List<ShipDefinition> ships = new List<ShipDefinition>();

        public IReadOnlyList<ShipDefinition> Ships => ships;
        public int Count => ships.Count;

        public ShipDefinition GetById(int id)
        {
            for (int i = 0; i < ships.Count; i++)
                if (ships[i] != null && ships[i].Id == id) return ships[i];
            return null;
        }

        public ShipCatalog BuildCatalog()
        {
            var list = new List<IShipArchetype>(ships.Count);
            for (int i = 0; i < ships.Count; i++)
                if (ships[i] != null) list.Add(ships[i]);
            return new ShipCatalog(list);
        }

#if UNITY_EDITOR
        public void EditorSetShips(List<ShipDefinition> list) => ships = list;
#endif
    }
}
