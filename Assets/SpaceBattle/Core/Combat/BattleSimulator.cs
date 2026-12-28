using System;
using System.Collections.Generic;
using SpaceBattle.Core.Model;
using SpaceBattle.Core.Numerics;
using SpaceBattle.Core.Ships;

namespace SpaceBattle.Core.Combat
{
    /// <summary>
    /// Deterministic fixed-tick auto-battle. Both fleets are deployed into a
    /// formation, then each tick every ship targets the nearest enemy, closes to
    /// range, and fires on cooldown. Movement and damage are committed in a second
    /// pass so both sides can trade a final blow on the same tick.
    ///
    /// All math is integer or fixed point, so the same fleets give the same battle on
    /// every platform. Keep floats out of this class.
    /// </summary>
    public sealed class BattleSimulator
    {
        public readonly List<ShipInstance> Ships = new List<ShipInstance>();
        public int Ticks { get; private set; }
        public int TicksPerSecond { get; }
        public int MaxTicks { get; }

        /// <summary>What happened during the latest tick; replaced by the next Step.</summary>
        public IReadOnlyList<BattleEvent> Events => events;

        readonly List<BattleEvent> events = new List<BattleEvent>();
        readonly int counterBonusPercent;

        public BattleSimulator(Fleet ally, Fleet enemy, ShipCatalog catalog,
            int ticksPerSecond, int timeoutSeconds, int perLevelPercent,
            int allyCommanderPercent, int enemyCommanderPercent, int counterBonusPercent)
        {
            TicksPerSecond = ticksPerSecond;
            MaxTicks = timeoutSeconds * ticksPerSecond;
            this.counterBonusPercent = counterBonusPercent;
            Deploy(ally, true, catalog, perLevelPercent, allyCommanderPercent);
            Deploy(enemy, false, catalog, perLevelPercent, enemyCommanderPercent);
        }

        void Deploy(Fleet fleet, bool ally, ShipCatalog catalog, int perLevelPercent, int commanderPercent)
        {
            int slot = 0;
            foreach (int id in fleet.Deck)
            {
                var stats = ShipStats.FromArchetype(catalog.Get(id), fleet.Level(id), fleet.Upgrades(id), perLevelPercent, commanderPercent);
                int n = fleet.Count(id);
                for (int k = 0; k < n; k++, slot++)
                {
                    // Spread the formation across the field; snipers start further back.
                    int x = (50 + ((slot * 3 % 7) - 3) * 10) * Fixed.One;
                    int y = 33 * Fixed.One - (int)(stats.Range * 45L / 100) - slot / 7 * (Fixed.One * 9 / 5);
                    Ships.Add(new ShipInstance(stats, ally, slot % 7, x, ally ? y : 100 * Fixed.One - y));
                }
            }
        }

        public int Health(bool ally)
        {
            int total = 0;
            for (int i = 0; i < Ships.Count; i++)
                if (Ships[i].Ally == ally) total += Ships[i].Health;
            return total;
        }

        public int AliveCount(bool ally)
        {
            int c = 0;
            for (int i = 0; i < Ships.Count; i++)
                if (Ships[i].Ally == ally && Ships[i].Alive) c++;
            return c;
        }

        /// <summary>Advances one tick. Returns true once the battle is over.</summary>
        public bool Step()
        {
            Ticks++;
            events.Clear();

            for (int i = 0; i < Ships.Count; i++)
            {
                var ship = Ships[i];
                if (!ship.Alive) continue;

                int targetIndex = -1;
                long nearest = long.MaxValue; // squared distance
                for (int j = 0; j < Ships.Count; j++)
                {
                    var other = Ships[j];
                    if (other.Ally == ship.Ally || !other.Alive) continue;
                    long dx = other.X - ship.X;
                    long dy = other.Y - ship.Y;
                    long d = dx * dx + dy * dy;
                    if (d >= nearest) continue;
                    nearest = d;
                    targetIndex = j;
                }

                ship.TargetIndex = targetIndex;
                ship.NextX = ship.X;
                ship.NextY = ship.Y;
                if (targetIndex < 0) continue;
                var target = Ships[targetIndex];

                if (ship.Cooldown > 0) ship.Cooldown--;

                if (nearest > (long)ship.Range * ship.Range)
                {
                    long step = ship.Speed / TicksPerSecond;
                    long distance = Fixed.Sqrt(nearest);
                    ship.NextX += (int)((target.X - ship.X) * step / distance);
                    ship.NextY += (int)((target.Y - ship.Y) * step / distance);
                }
                else if (ship.Cooldown == 0)
                {
                    int damage = ship.Damage;
                    if (counterBonusPercent > 0 && RoleCounters.Beats(ship.Role, target.Role))
                        damage = damage * (100 + counterBonusPercent) / 100;
                    target.PendingDamage += damage;
                    events.Add(BattleEvent.Shot(i, targetIndex, damage));
                    ship.Cooldown = ship.ReloadTicks;
                }
            }

            for (int i = 0; i < Ships.Count; i++)
            {
                var ship = Ships[i];
                if (!ship.Alive) continue;
                ship.X = ship.NextX;
                ship.Y = ship.NextY;
                if (ship.PendingDamage > 0)
                {
                    ship.Health = Math.Max(0, ship.Health - ship.PendingDamage);
                    ship.PendingDamage = 0;
                    if (!ship.Alive) events.Add(BattleEvent.Destroyed(i));
                }
            }

            return Health(true) == 0 || Health(false) == 0 || Ticks >= MaxTicks;
        }

        public void AddTo(ref StateHash hash)
        {
            hash.Add(Ticks);
            foreach (var ship in Ships)
            {
                hash.Add(ship.ArchetypeId);
                hash.Add(ship.Health);
                hash.Add(ship.Cooldown);
                hash.Add(ship.X);
                hash.Add(ship.Y);
            }
        }

        /// <summary>Runs the battle to completion.</summary>
        public void Resolve()
        {
            while (!Step()) { }
        }

        /// <summary>1 = ally wins, -1 = enemy wins, 0 = draw. Valid once the battle is over.</summary>
        public int Winner => Math.Sign(Health(true) - Health(false));
    }
}
