using System.Collections.Generic;
using UnityEngine;
using SpaceBattle.Core.Ships;
using SpaceBattle.Data;

namespace SpaceBattle.Game
{
    /// <summary>Read-only game data shared by the whole app: roster, balance and the Core catalog.</summary>
    public sealed class GameContent
    {
        public ShipDatabase Db { get; }
        public BalanceConfig Balance { get; }
        public ShipCatalog Catalog { get; }

        /// <summary>Ship visuals, indexed by archetype id.</summary>
        public IReadOnlyList<ShipLook> Looks { get; }

        public GameContent(ShipDatabase db, BalanceConfig balance)
        {
            Db = db;
            Balance = balance;
            Catalog = db.BuildCatalog();

            var looks = new ShipLook[Catalog.Capacity];
            foreach (var ship in db.Ships)
                if (ship != null) looks[ship.Id] = ship.Look;
            Looks = looks;
        }

        /// <summary>Loads the generated assets; null if they are missing.</summary>
        public static GameContent Load()
        {
            var db = Resources.Load<ShipDatabase>("ShipDatabase");
            var balance = Resources.Load<BalanceConfig>("BalanceConfig");
            return db == null || balance == null || db.Count == 0 ? null : new GameContent(db, balance);
        }
    }
}
