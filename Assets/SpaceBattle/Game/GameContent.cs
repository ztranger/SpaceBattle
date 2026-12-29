using System.Collections.Generic;
using UnityEngine;
using SpaceBattle.Core.Ships;
using SpaceBattle.Data;
using SpaceBattle.Meta;

namespace SpaceBattle.Game
{
    /// <summary>Shared game data and the current presentation of the roster.</summary>
    public sealed class GameContent
    {
        public ShipDatabase Db { get; }
        public BalanceConfig Balance { get; }
        public ShipCatalog Catalog { get; }

        /// <summary>Ship visuals, indexed by archetype id.</summary>
        readonly ShipLook[] looks;
        public IReadOnlyList<ShipLook> Looks => looks;

        public GameContent(ShipDatabase db, BalanceConfig balance)
        {
            Db = db;
            Balance = balance;
            Catalog = db.BuildCatalog();

            looks = new ShipLook[Catalog.Capacity];
            SetShipArtStyle(ShipArtStyle.Classic);
        }

        public void SetShipArtStyle(ShipArtStyle style)
        {
            foreach (var ship in Db.Ships)
                if (ship != null) looks[ship.Id] = LookFor(ship, style);
        }

        // ShipLook is a value type. Leave the shared definition and any equipped cosmetics intact.
        internal static ShipLook LookFor(ShipDefinition ship, ShipArtStyle style)
        {
            var look = ship.Look;
            if (style != ShipArtStyle.Classic && look.sprite != null)
            {
                var sprite = Resources.Load<Sprite>($"ShipArt/{style}/{look.sprite.name}");
                if (sprite != null) look.sprite = sprite;
            }
            return look;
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
