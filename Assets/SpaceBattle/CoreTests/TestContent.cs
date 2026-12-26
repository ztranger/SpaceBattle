using System.Collections.Generic;
using SpaceBattle.Core.Match;
using SpaceBattle.Core.Model;
using SpaceBattle.Core.Ships;

namespace SpaceBattle.Tests
{
    /// <summary>A minimal in-memory archetype so Core tests need no Unity assets.</summary>
    public sealed class TestArchetype : IShipArchetype
    {
        public int Id { get; set; }
        public string DisplayName { get; set; } = "Test";
        public ShipRole Role { get; set; }
        public int SquadSize { get; set; } = 1;
        public int BaseHealth { get; set; } = 50;
        public int BaseDamage { get; set; } = 10;
        public int ReloadTicks { get; set; } = 15;
        public float Range { get; set; } = 20f;
        public float Speed { get; set; } = 9f;
    }

    public static class TestContent
    {
        public static ShipCatalog Catalog()
        {
            var list = new List<IShipArchetype>
            {
                new TestArchetype { Id = 0, Role = ShipRole.Swarm,       SquadSize = 3, BaseHealth = 31,  BaseDamage = 6,  ReloadTicks = 12, Range = 12, Speed = 11 },
                new TestArchetype { Id = 1, Role = ShipRole.Interceptor, SquadSize = 2, BaseHealth = 48,  BaseDamage = 9,  ReloadTicks = 13, Range = 16, Speed = 13 },
                new TestArchetype { Id = 2, Role = ShipRole.Bulwark,     SquadSize = 1, BaseHealth = 160, BaseDamage = 16, ReloadTicks = 23, Range = 12, Speed = 7  },
                new TestArchetype { Id = 3, Role = ShipRole.Lance,       SquadSize = 1, BaseHealth = 57,  BaseDamage = 26, ReloadTicks = 22, Range = 38, Speed = 6  }
            };
            return new ShipCatalog(list);
        }

        public static MatchConfig Config() => new MatchConfig();

        public static Loadout Loadout() => new Loadout(new[] { 0, 1, 2, 3 }, new[] { 1, 1, 1, 1 });
    }
}
