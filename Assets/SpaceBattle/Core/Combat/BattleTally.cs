namespace SpaceBattle.Core.Combat
{
    /// <summary>
    /// What each of the player's ship classes did over a match, counted from battle events.
    /// It only watches the battles, so it cannot change how they go. Arrays are by ship id.
    /// </summary>
    public sealed class BattleTally
    {
        public readonly int[] Damage; // taken off enemy hulls, without overkill
        public readonly int[] Kills;  // enemy ships finished off
        public readonly int[] Losses; // own ships destroyed

        BattleSimulator battle;
        int[] health; // before the tick being counted

        public BattleTally(int capacity)
        {
            Damage = new int[capacity];
            Kills = new int[capacity];
            Losses = new int[capacity];
        }

        /// <summary>Counts the battle's latest tick. Call it after every tick, from the first one on.</summary>
        public void Count(BattleSimulator current)
        {
            var ships = current.Ships;
            if (battle != current)
            {
                battle = current;
                health = new int[ships.Count];
                for (int i = 0; i < health.Length; i++) health[i] = ships[i].MaxHealth;
            }

            foreach (var e in current.Events)
            {
                if (e.Kind == BattleEventKind.Destroyed)
                {
                    if (ships[e.Ship].Ally) Losses[ships[e.Ship].ArchetypeId]++;
                    continue;
                }

                // Shots of one tick land together; the one that takes the last of the hull gets the kill.
                int left = health[e.Target];
                if (left <= 0) continue;
                int dealt = e.Damage < left ? e.Damage : left;
                health[e.Target] = left - dealt;
                var shooter = ships[e.Ship];
                if (!shooter.Ally) continue;
                Damage[shooter.ArchetypeId] += dealt;
                if (dealt == left) Kills[shooter.ArchetypeId]++;
            }
        }
    }
}
