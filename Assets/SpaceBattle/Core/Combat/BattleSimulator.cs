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
    /// range, and fires on cooldown. Ships make room for each other before movement
    /// and damage are committed, so both sides can trade a final blow on the same tick.
    ///
    /// All math is integer or fixed point, so the same fleets give the same battle on
    /// every platform. Keep floats out of this class.
    /// </summary>
    public sealed class BattleSimulator
    {
        const int FieldSize = 100 * Fixed.One;
        const int Columns = 7;
        const int DeploymentPasses = 32;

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

            // Settle crowded rows before the first frame, without spending battle ticks.
            for (int pass = 0; pass < DeploymentPasses; pass++)
                if (!SeparateShips()) break;
            foreach (var ship in Ships)
            {
                ship.X = ship.NextX;
                ship.Y = ship.NextY;
            }
        }

        void Deploy(Fleet fleet, bool ally, ShipCatalog catalog, int perLevelPercent, int commanderPercent)
        {
            int rows = (fleet.TotalUnits() + Columns - 1) / Columns;
            int columnSpacing = rows > 1 ? 12 : 10;
            int slot = 0;
            foreach (int id in fleet.Deck)
            {
                var stats = ShipStats.FromArchetype(catalog.Get(id), fleet.Level(id), fleet.Upgrades(id), perLevelPercent, commanderPercent);
                int n = fleet.Count(id);
                if (n == 0) continue;
                // Long-range ships start farther back. Fit even the last row on the field.
                int front = Math.Max(0, 33 * Fixed.One - (int)(stats.Range * 45L / 100));
                int rowSpacing = Math.Min(5 * Fixed.One, front / rows);
                for (int k = 0; k < n; k++, slot++)
                {
                    // Stagger the rows so the ships behind can fly through the gaps.
                    int row = slot / Columns;
                    int column = slot * 3 % Columns - Columns / 2;
                    int x = (50 + column * columnSpacing + (row % 2) * columnSpacing / 2) * Fixed.One;
                    int y = front - row * rowSpacing;
                    Ships.Add(new ShipInstance(stats, ally, slot % Columns, x, ally ? y : FieldSize - y));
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
                ship.InRange = nearest <= (long)ship.Range * ship.Range;
                ship.NextX = ship.X;
                ship.NextY = ship.Y;
                if (targetIndex < 0) continue;
                var target = Ships[targetIndex];

                if (ship.Cooldown > 0) ship.Cooldown--;

                if (!ship.InRange)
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

            SeparateShips();
            for (int i = 0; i < Ships.Count; i++)
            {
                var ship = Ships[i];
                if (!ship.Alive) continue;
                CommitMove(ship);
                if (ship.PendingDamage > 0)
                {
                    ship.Health = Math.Max(0, ship.Health - ship.PendingDamage);
                    ship.PendingDamage = 0;
                    if (!ship.Alive) events.Add(BattleEvent.Destroyed(i));
                }
            }

            return Health(true) == 0 || Health(false) == 0 || Ticks >= MaxTicks;
        }

        void CommitMove(ShipInstance ship)
        {
            // A crowd can push from several directions. Keep the whole move within one step.
            long dx = ship.NextX - ship.X;
            long dy = ship.NextY - ship.Y;
            long step = ship.Speed / TicksPerSecond;
            long squared = dx * dx + dy * dy;
            if (squared > step * step)
            {
                long distance = Fixed.Sqrt(squared);
                ship.NextX = ship.X + (int)(dx * step / distance);
                ship.NextY = ship.Y + (int)(dy * step / distance);
            }
            ship.X = ship.NextX;
            ship.Y = ship.NextY;
        }

        bool SeparateShips()
        {
            // Every pair sees the same proposed positions, including ships already firing.
            for (int i = 0; i < Ships.Count; i++)
            {
                var a = Ships[i];
                if (!a.Alive) continue;
                for (int j = i + 1; j < Ships.Count; j++)
                {
                    var b = Ships[j];
                    if (!b.Alive) continue;
                    long spacing = a.Radius + b.Radius;
                    long dx = b.NextX - a.NextX;
                    long dy = b.NextY - a.NextY;
                    long squared = dx * dx + dy * dy;
                    if (squared >= spacing * spacing) continue;

                    // Short-range opponents must still be able to reach each other.
                    if (a.Ally != b.Ally) spacing = Math.Min(spacing, Math.Min(a.Range, b.Range));
                    long distance = Fixed.Sqrt(squared);
                    if (distance >= spacing) continue;
                    long push = (spacing - distance) / 2;
                    if (distance == 0)
                    {
                        // Alternate axes to spread a stack without randomness.
                        distance = 1;
                        if (a.Ally == b.Ally && (j - i) % 2 == 1) dx = 1;
                        else dy = a.Ally ? 1 : -1;
                    }
                    else if (dx == 0 && a.Ally == b.Ally)
                        dx = distance / 8; // let a ship slip past the one directly ahead
                    int x = (int)(dx * push / distance);
                    int y = (int)(dy * push / distance);
                    a.PushX -= x;
                    a.PushY -= y;
                    b.PushX += x;
                    b.PushY += y;
                }
            }

            bool moved = false;
            foreach (var ship in Ships)
            {
                if (ship.PushX == 0 && ship.PushY == 0) continue;
                ship.NextX = Math.Clamp(ship.NextX + ship.PushX, 0, FieldSize);
                ship.NextY = Math.Clamp(ship.NextY + ship.PushY, 0, FieldSize);
                ship.PushX = ship.PushY = 0;
                moved = true;
            }
            return moved;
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
