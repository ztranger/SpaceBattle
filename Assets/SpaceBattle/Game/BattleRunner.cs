using System;
using SpaceBattle.Core.Match;

namespace SpaceBattle.Game
{
    public enum BattleStep
    {
        Running,  // the battle is being simulated (or is paused)
        Ended,    // the last tick has just been played; reported once
        Settling, // short pause so the last explosions can be seen
        Done      // time to show the result
    }

    /// <summary>
    /// Plays a session's current battle in real time: turns frame time into fixed
    /// simulation ticks and holds a short pause at the end. Has no visuals.
    /// </summary>
    public sealed class BattleRunner
    {
        const float MaxFrameSeconds = 0.2f; // a long hitch must not fast-forward the battle
        const float SettleSeconds = 1.1f; // Let the lost heart shatter and return to the header.

        readonly MatchSession session;
        readonly float tickSeconds;
        float accumulator;
        float settleLeft;
        bool ended;

        public BattleRunner(MatchSession session)
        {
            this.session = session;
            tickSeconds = 1f / session.Config.TicksPerSecond;
        }

        /// <summary>Raised after every simulation tick; several may happen in one frame.</summary>
        public event Action Ticked;

        public bool Paused { get; set; }

        /// <summary>How far the current frame is between two ticks, 0..1.</summary>
        public float Alpha { get; private set; }

        /// <summary>Progress of the pause for end-of-round effects, from the last tick to the result.</summary>
        public float SettleProgress => ended ? 1f - Math.Max(0f, settleLeft) / SettleSeconds : 0f;

        /// <summary>Whole seconds until the battle times out.</summary>
        public int SecondsLeft
        {
            get
            {
                var battle = session.Match.Battle;
                int perSecond = session.Config.TicksPerSecond;
                return Math.Max(0, (battle.MaxTicks - battle.Ticks + perSecond - 1) / perSecond);
            }
        }

        public BattleStep Advance(float deltaTime)
        {
            if (Paused) return BattleStep.Running;

            if (ended)
            {
                settleLeft -= deltaTime;
                return settleLeft > 0f ? BattleStep.Settling : BattleStep.Done;
            }

            accumulator += Math.Min(deltaTime, MaxFrameSeconds);
            while (accumulator >= tickSeconds && session.Match.Phase == MatchPhase.Battle)
            {
                accumulator -= tickSeconds;
                session.Tick();
                Ticked?.Invoke();
            }
            Alpha = Math.Min(1f, accumulator / tickSeconds);

            if (session.Match.Phase == MatchPhase.Battle) return BattleStep.Running;
            ended = true;
            settleLeft = SettleSeconds;
            return BattleStep.Ended;
        }
    }
}
