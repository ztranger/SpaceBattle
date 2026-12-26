using System.Text;
using UnityEngine;
using SpaceBattle.Core.AI;
using SpaceBattle.Core.Match;
using SpaceBattle.Core.Model;
using SpaceBattle.Core.Rng;
using SpaceBattle.Core.Ships;
using SpaceBattle.Data;
using SpaceBattle.Meta;

namespace SpaceBattle.Game
{
    /// <summary>
    /// M0 smoke test: loads generated content, builds the player profile, and runs
    /// a full bot match end-to-end, logging the result to the Console. There is no
    /// UI yet (see Docs/Roadmap.md, M1) — this proves the core wires up correctly.
    /// Attach to an empty GameObject in a scene and press Play. It plays on an
    /// in-memory copy of the save, so rewards never reach the real profile.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] int seed = 12345;
        [SerializeField] bool runStatsSample = true;
        [SerializeField, Min(1)] int statsMatches = 200;

        ShipDatabase db;
        BalanceConfig balance;
        ProfileService profiles;

        void Start()
        {
            db = Resources.Load<ShipDatabase>("ShipDatabase");
            balance = Resources.Load<BalanceConfig>("BalanceConfig");
            if (db == null || balance == null)
            {
                Debug.LogError("[Star Draft] Content not found. Run the menu: Star Draft -> Generate Default Content, then press Play again.");
                return;
            }

            profiles = new ProfileService(CopyOfRealSave(), db, balance);
            Debug.Log($"[Star Draft] Profile loaded: {profiles.Profile.credits} cr, {profiles.Profile.trophies} trophies.");

            RunDemoMatch();
            if (runStatsSample) RunStatsSample();
        }

        static ISaveStore CopyOfRealSave()
        {
            var real = new PlayerPrefsSaveStore();
            var copy = new InMemorySaveStore();
            foreach (string key in new[] { ProfileService.SaveKey, ProfileService.BackupKey })
                if (real.Has(key)) copy.SetString(key, real.GetString(key));
            return copy;
        }

        void RunDemoMatch()
        {
            var catalog = db.BuildCatalog();
            var cfg = balance.ToMatchConfig();
            var loadout = profiles.BuildLoadout();

            var match = new MatchController(seed, loadout, loadout, catalog, cfg);
            var pickRng = new DeterministicRandom(seed ^ 0x5BD1E995);

            var log = new StringBuilder();
            log.AppendLine("=== Star Draft demo match (player auto-drafted) ===");

            while (match.Phase != MatchPhase.Finished)
            {
                switch (match.Phase)
                {
                    case MatchPhase.Draft:
                        match.Pick(DraftAi.ChooseOffer(match.Offers, match.Player, match.Rival, catalog, cfg, pickRng));
                        break;
                    case MatchPhase.Battle:
                        match.ResolveBattle();
                        log.AppendLine($"Round {match.Round}: player {match.Battle.Health(true)} hp vs rival {match.Battle.Health(false)} hp " +
                                       $"in {match.Battle.Ticks} ticks  ->  lives {match.PlayerLives}:{match.RivalLives}");
                        break;
                    case MatchPhase.Debrief:
                        match.NextRound();
                        break;
                }
            }

            string result = match.Outcome > 0 ? "PLAYER WINS" : match.Outcome < 0 ? "RIVAL WINS" : "DRAW";
            log.AppendLine($"Result: {result}  (lives {match.PlayerLives}:{match.RivalLives}, {match.Round} rounds)");
            Debug.Log(log.ToString());

            profiles.GrantMatchRewards(match.Outcome);
            Debug.Log($"[Star Draft] Rewards applied. Now: {profiles.Profile.credits} cr, {profiles.Profile.trophies} trophies.");
        }

        void RunStatsSample()
        {
            var catalog = db.BuildCatalog();
            var cfg = balance.ToMatchConfig();
            var loadout = profiles.BuildLoadout();

            int playerWins = 0, rivalWins = 0, draws = 0, totalRounds = 0;
            for (int i = 0; i < statsMatches; i++)
            {
                var match = new MatchController(seed + i, loadout, loadout, catalog, cfg);
                var pickRng = new DeterministicRandom((seed + i) ^ 0x5BD1E995);
                while (match.Phase != MatchPhase.Finished)
                {
                    switch (match.Phase)
                    {
                        case MatchPhase.Draft: match.Pick(DraftAi.ChooseOffer(match.Offers, match.Player, match.Rival, catalog, cfg, pickRng)); break;
                        case MatchPhase.Battle: match.ResolveBattle(); break;
                        case MatchPhase.Debrief: match.NextRound(); break;
                    }
                }
                totalRounds += match.Round;
                if (match.Outcome > 0) playerWins++;
                else if (match.Outcome < 0) rivalWins++;
                else draws++;
            }

            Debug.Log($"[Star Draft] Mirror-match sample over {statsMatches}: " +
                      $"player {playerWins} / rival {rivalWins} / draw {draws}, avg {(float)totalRounds / statsMatches:0.0} rounds.");
        }
    }
}
