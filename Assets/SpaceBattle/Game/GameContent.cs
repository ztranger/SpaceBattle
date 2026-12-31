using System.Collections.Generic;
using System.Linq;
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

        /// <summary>What rivals may be called: the lines of Data/Resources/RivalNames.txt.</summary>
        public IReadOnlyList<string> RivalNames { get; }

        /// <summary>Ship visuals, indexed by archetype id.</summary>
        readonly ShipLook[] looks;
        public IReadOnlyList<ShipLook> Looks => looks;

        public GameContent(ShipDatabase db, BalanceConfig balance)
        {
            Db = db;
            Balance = balance;
            Catalog = db.BuildCatalog();
            var names = Resources.Load<TextAsset>("RivalNames");
            RivalNames = ParseNames(names != null ? names.text : "");

            looks = new ShipLook[Catalog.Capacity];
            SetShipArtStyle(ShipArtStyle.Classic);
        }

        /// <summary>One name per line. Empty lines and spaces around the names do not count.</summary>
        public static string[] ParseNames(string text)
            => text.Split('\n').Select(line => line.Trim(' ', '\t', '\r', '\uFEFF')).Where(name => name.Length > 0).ToArray();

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
        public static GameContent Load() => Load(Resources.Load<ShipDatabase>("ShipDatabase"));

        internal static GameContent Load(ShipDatabase db)
        {
            var balance = Resources.Load<BalanceConfig>("BalanceConfig");
            return db == null || balance == null || db.Count == 0 ? null : new GameContent(db, balance);
        }
    }
}
