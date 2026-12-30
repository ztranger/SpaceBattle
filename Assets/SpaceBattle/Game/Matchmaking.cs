using System;
using Random = UnityEngine.Random;

namespace SpaceBattle.Game
{
    /// <summary>
    /// The search for a rival before a duel. The rival is ready at once; the wait is there to be seen.
    /// The duel is made only when the rival is found, so a search can be dropped at no cost. Has no visuals.
    /// </summary>
    public sealed class Matchmaking
    {
        // Together they keep the player waiting for 3.5 to 5 seconds.
        const float MinSearchSeconds = 2f, MaxSearchSeconds = 3.5f;
        const float FoundSeconds = 1.5f; // to read the rival's name

        readonly Func<MatchSession> find;
        readonly float searchSeconds = Random.Range(MinSearchSeconds, MaxSearchSeconds);

        /// <param name="find">Makes the duel; may return null if it is no longer available.</param>
        public Matchmaking(Func<MatchSession> find) => this.find = find;

        public float Elapsed { get; private set; }

        /// <summary>The duel with the rival found; null during the search.</summary>
        public MatchSession Session { get; private set; }

        /// <summary>Seconds since the rival was found, 0 during the search.</summary>
        public float SinceFound => Session != null ? Elapsed - searchSeconds : 0f;

        /// <summary>Time to move on: to the duel or, without a session, back.</summary>
        public bool Done { get; private set; }

        public void Advance(float deltaTime)
        {
            if (Done) return;
            Elapsed += deltaTime;
            if (Elapsed < searchSeconds) return;
            if (Session == null) Session = find();
            Done = Session == null || SinceFound >= FoundSeconds;
        }
    }
}
