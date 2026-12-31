using UnityEngine;
using SpaceBattle.Core.Combat;

namespace SpaceBattle.Game.View
{
    /// <summary>
    /// How the fleets gather before a battle: drafted ships fly in from beyond the edge of the
    /// screen, the others make room for them, upgraded ones light up. The match itself answers
    /// the player's pick at once; here the rival takes its turn a little later, to be seen.
    /// Lives through the whole draft and into the battle, so that a redrawn screen goes on from the same moment.
    /// </summary>
    public sealed class FleetArrival
    {
        const float FlightSeconds = 0.85f, MoveSeconds = 0.45f;
        const float Interval = 0.08f, MaxDelay = 0.5f; // between ships that take off together
        const float RivalThinks = 0.35f; // before its ships take off
        const float PlayerShown = 0.45f; // and this much more if the player's ships are on their way
        const float RivalShown = 0.8f;   // from the rival's takeoff to the player's turn
        const float GlowSeconds = RivalShown; // one full turn for each upgrade

        struct Ship
        {
            public float Flight, Move, Glow; // seconds left, with the wait for the start
            public Vector2 MovedFrom;        // from the ship's place, in field units
        }

        Ship[] ships = new Ship[0];

        /// <summary>The fleets as they stand after the latest pick.</summary>
        public BattleSimulator Battle { get; private set; }

        /// <summary>Seconds since the player's turn has come; below zero while the rival takes its own.</summary>
        public float PlayerTurn { get; private set; }

        /// <summary>The offer cards are on the field. Without them the fleets take up the whole of it.</summary>
        public bool Drafting { get; set; } = true;

        /// <summary>How much of their room the cards still have, 1..0.</summary>
        public float HandRoom { get; private set; } = 1f;

        /// <summary>Holds everyone where they are.</summary>
        public bool Paused { get; set; }

        /// <summary>Everyone is in place: the battle may start.</summary>
        public bool Done { get; private set; } = true;

        /// <param name="battle">The fleets that are already on the field; null if there are none.</param>
        public FleetArrival(BattleSimulator battle = null)
        {
            if (battle == null) return;
            Battle = battle;
            ships = new Ship[battle.Ships.Count];
        }

        /// <summary>
        /// Takes in the fleets after the player's pick, the rival's or both: the rival's is then shown second.
        /// Ships are only added, and keep their order within a class.
        /// </summary>
        public void Deploy(BattleSimulator next)
        {
            var gathered = new Ship[next.Ships.Count];
            int old = 0;
            bool playerPicked = false, rivalPicked = false;
            float start = 0f, delay = 0f; // the player's ships come first in the list
            for (int i = 0; i < gathered.Length; i++)
            {
                var ship = next.Ships[i];
                var before = old < ships.Length ? Battle.Ships[old] : null;
                if (!ship.Ally && start == 0f)
                {
                    start = RivalThinks + (playerPicked ? PlayerShown : 0f);
                    delay = 0f;
                }
                if (before == null || before.Ally != ship.Ally || before.ArchetypeId != ship.ArchetypeId)
                {
                    gathered[i].Flight = start + delay + FlightSeconds;
                    delay = Mathf.Min(MaxDelay, delay + Interval);
                    if (ship.Ally) playerPicked = true;
                    else rivalPicked = true;
                    continue;
                }

                gathered[i] = ships[old];
                gathered[i].MovedFrom = BattleView.FieldPosition(before) + Shift(old) - BattleView.FieldPosition(ship);
                gathered[i].Move = gathered[i].MovedFrom == Vector2.zero ? 0f : start + MoveSeconds;
                if (ship.MaxHealth > before.MaxHealth)
                {
                    gathered[i].Glow = start + GlowSeconds;
                    if (ship.Ally) playerPicked = true;
                    else rivalPicked = true;
                }
                old++;
            }
            ships = gathered;
            Battle = next;
            PlayerTurn = rivalPicked ? -(start + RivalShown) : 0f;
            Done = false;
        }

        public void Advance(float dt)
        {
            if (Paused) return;
            PlayerTurn += dt;
            HandRoom = Mathf.MoveTowards(HandRoom, Drafting ? 1f : 0f, dt / MoveSeconds);
            Done = Drafting || HandRoom == 0f;
            for (int i = 0; i < ships.Length; i++)
            {
                ref var ship = ref ships[i];
                ship.Flight = Mathf.Max(0f, ship.Flight - dt);
                ship.Move = Mathf.Max(0f, ship.Move - dt);
                ship.Glow = Mathf.Max(0f, ship.Glow - dt);
                if (ship.Flight > 0f || ship.Move > 0f || ship.Glow > 0f) Done = false;
            }
        }

        /// <summary>The ship is on the field or on its way there: the pick that brought it has been shown.</summary>
        public bool TookOff(int i) => ships[i].Flight <= FlightSeconds;

        /// <summary>The way left to the ship's place: 1 is beyond the edge of the screen, 0 is there.</summary>
        public float Distance(int i)
        {
            float left = Mathf.Clamp01(ships[i].Flight / FlightSeconds);
            return left * left * left;
        }

        /// <summary>How far the ship still is from its new place in the formation, in field units.</summary>
        public Vector2 Shift(int i) => ships[i].MovedFrom * Mathf.SmoothStep(0f, 1f, ships[i].Move / MoveSeconds);

        /// <summary>The light of a fresh upgrade, 1..0.</summary>
        public float Glow(int i) => ships[i].Glow > GlowSeconds ? 0f : ships[i].Glow / GlowSeconds;

        /// <summary>One ship representing the upgrade currently visible on the field.</summary>
        public ShipInstance Upgrading
        {
            get
            {
                for (int i = 0; i < ships.Length; i++)
                    if (Glow(i) > 0f) return Battle.Ships[i];
                return null;
            }
        }
    }
}
