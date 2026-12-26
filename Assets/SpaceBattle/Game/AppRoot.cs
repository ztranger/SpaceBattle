using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using SpaceBattle.Core.Match;
using SpaceBattle.Core.Model;
using SpaceBattle.Core.Ships;
using SpaceBattle.Data;
using SpaceBattle.Game.UI;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game
{
    /// <summary>
    /// The playable app entry point for milestone M1. Builds the runtime UGUI,
    /// owns the services and the current match, swaps screens, and drives the
    /// battle tick. Auto-spawns on Play so no scene setup is required; it can also
    /// be placed on a GameObject manually.
    /// </summary>
    public sealed class AppRoot : MonoBehaviour
    {
        public ProfileService Profiles { get; private set; }
        public ShipDatabase Db { get; private set; }
        public BalanceConfig Balance { get; private set; }
        public ShipCatalog Catalog { get; private set; }
        public MatchConfig Cfg { get; private set; }
        public MatchController Match { get; private set; }

        internal BattleView ActiveBattle;
        internal Text BattleTimer;
        internal int SelectedShipId;

        RectTransform host;
        RectTransform safeArea;
        float tickAccumulator;
        bool rewardsGranted;
        bool coachActive;
        float resultDelay = -1f;
        internal int lastCreditReward;
        internal int lastTrophyReward;

        enum Screen { Error, Hangar, Draft, Battle, Result, Detail, Replace, Commander }
        Screen current = Screen.Hangar;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            if (FindFirstObjectByType<AppRoot>() != null) return;
            var go = new GameObject("Star Draft App");
            DontDestroyOnLoad(go);
            go.AddComponent<AppRoot>();
        }

        void Start()
        {
            Db = Resources.Load<ShipDatabase>("ShipDatabase");
            Balance = Resources.Load<BalanceConfig>("BalanceConfig");

            BuildCanvas();
            Sfx.Init(gameObject);

            if (Db == null || Balance == null || Db.Count == 0)
            {
                current = Screen.Error;
                ErrorScreen.Build(this, host);
                return;
            }

            Catalog = Db.BuildCatalog();
            Cfg = Balance.ToMatchConfig();
            Profiles = new ProfileService(new PlayerPrefsSaveStore(), Db, Balance);
            ShowHangar();
        }

        void BuildCanvas()
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Theme.Ink;
            }

            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetParent(transform, false);
            }

            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            var cs = canvasGo.GetComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            cs.scaleFactor = 1f;

            UiFactory.FullScreen("Background", canvasGo.transform, Theme.Ink);
            safeArea = UiFactory.Stretch("SafeArea", canvasGo.transform);
            host = UiFactory.Centered("Host", safeArea, 1080, 1920);
            FitLayout();
        }

        // Scales the fixed 1080x1920 design to fit (contain) inside the device safe
        // area, centered — so nothing is clipped by notches, rounded corners or the
        // home indicator, and nothing falls off-screen on any aspect ratio.
        void FitLayout() => ApplySafeArea(UnityEngine.Screen.safeArea, UnityEngine.Screen.width, UnityEngine.Screen.height);

        // Screen shake for Overlay UI: nudge the whole design container by a quick
        // decaying random offset (set by explosions and match end via Juice).
        void ApplyShake()
        {
            if (host == null) return;
            if (Juice.ShakeAmount > 0.1f)
            {
                Juice.ShakeAmount = Mathf.Max(0f, Juice.ShakeAmount - Time.deltaTime * 45f);
                host.anchoredPosition = UnityEngine.Random.insideUnitCircle * Juice.ShakeAmount;
            }
            else if (host.anchoredPosition != Vector2.zero)
            {
                host.anchoredPosition = Vector2.zero;
            }
        }

        internal void ApplySafeArea(Rect sa, float screenW, float screenH)
        {
            if (safeArea == null || host == null) return;

            float sw = Mathf.Max(1f, screenW), sh = Mathf.Max(1f, screenH);
            safeArea.anchorMin = new Vector2(sa.xMin / sw, sa.yMin / sh);
            safeArea.anchorMax = new Vector2(sa.xMax / sw, sa.yMax / sh);
            safeArea.offsetMin = Vector2.zero;
            safeArea.offsetMax = Vector2.zero;

            float scale = Mathf.Min(sa.width / 1080f, sa.height / 1920f);
            host.localScale = new Vector3(scale, scale, 1f);
        }

        void Clear()
        {
            ActiveBattle = null;
            BattleTimer = null;
            for (int i = host.childCount - 1; i >= 0; i--)
                Destroy(host.GetChild(i).gameObject);
        }

        public void ShowHangar()
        {
            current = Screen.Hangar;
            Match = null;
            ApplyArena();
            Clear();
            HangarScreen.Build(this, host);
            Fade.Play(host);
            MaybeCoach(Tutorial.Hangar, Loc.Tr("tut.hangar.title"), Loc.Tr("tut.hangar.body"));
        }

        public void ShowShipDetail(int shipId)
        {
            SelectedShipId = shipId;
            current = Screen.Detail;
            Clear();
            ShipDetailScreen.Build(this, host);
            Fade.Play(host);
        }

        public void ShowReplaceSlot()
        {
            current = Screen.Replace;
            Clear();
            ReplaceSlotScreen.Build(this, host);
            Fade.Play(host);
        }

        public void UpgradeSelected()
        {
            Profiles.TryUpgrade(SelectedShipId);
            ShowShipDetail(SelectedShipId);
        }

        public void ReplaceDeckSlot(int slot)
        {
            Profiles.TrySetDeckSlot(slot, SelectedShipId);
            ShowHangar();
        }

        public void StartDuel()
        {
            int seed = Guid.NewGuid().GetHashCode();
            var player = Profiles.BuildLoadout();
            var rival = BuildRivalLoadout(seed);
            var cfg = Balance.ToMatchConfig(Profiles.CommanderBonusPercent);
            Match = new MatchController(seed, player, rival, Catalog, cfg);
            rewardsGranted = false;
            ShowDraft();
        }

        // The bot fields its own themed fleet (so role counters matter), scaled by
        // the player's peak trophies for a rising challenge.
        static readonly int[][] RivalDecks =
        {
            new[] { 0, 1, 4, 5 }, // натиск
            new[] { 2, 3, 4, 5 }, // крепость
            new[] { 0, 2, 3, 1 }, // смешанный
            new[] { 1, 3, 5, 4 }  // снайперы
        };

        Loadout BuildRivalLoadout(int seed)
        {
            var rng = new System.Random(seed ^ 0x1234567);
            int[] deck = RivalDecks[rng.Next(RivalDecks.Length)];
            int level = Mathf.Clamp(1 + Profiles.Profile.peakTrophies / 40, 1, Balance.maxShipLevel);
            var levels = new int[Catalog.Capacity];
            for (int i = 0; i < levels.Length; i++) levels[i] = level;
            return new Loadout(deck, levels);
        }

        public void ShowCommanderPath()
        {
            current = Screen.Commander;
            Clear();
            CommanderPathScreen.Build(this, host);
            Fade.Play(host);
        }

        public void ToggleLanguage()
        {
            Profiles.SetLanguage(Profiles.Language == "ru" ? "en" : "ru");
            ShowHangar();
        }

        void ApplyArena()
        {
            BattleView.Current = Arenas.ForTier(League.Tier(Profiles.Profile.trophies));
        }

        public void ShowDraft()
        {
            current = Screen.Draft;
            Clear();
            DraftScreen.Build(this, host);
            Fade.Play(host);
            MaybeCoach(Tutorial.Draft, Loc.Tr("tut.draft.title"), Loc.Tr("tut.draft.body"));
        }

        public void Pick(int slot)
        {
            if (Match == null || Match.Phase != MatchPhase.Draft) return;
            Match.Pick(slot);
            if (Match.Phase == MatchPhase.Battle) ShowBattle();
            else ShowDraft();
        }

        public void ShowBattle()
        {
            current = Screen.Battle;
            tickAccumulator = 0f;
            resultDelay = -1f;
            Clear();
            BattleScreen.Build(this, host);
            Fade.Play(host);
            MaybeCoach(Tutorial.Battle, Loc.Tr("tut.battle.title"), Loc.Tr("tut.battle.body"));
        }

        public void ShowResult()
        {
            current = Screen.Result;
            Clear();
            ResultScreen.Build(this, host);
            Fade.Play(host);
            MaybeCoach(Tutorial.Result, Loc.Tr("tut.result.title"), Loc.Tr("tut.result.body"));
        }

        public void AdvanceAfterResult()
        {
            if (Match == null) return;
            if (Match.Phase == MatchPhase.Finished)
            {
                ShowHangar();
            }
            else
            {
                Match.NextRound();
                ShowDraft();
            }
        }

        void MaybeCoach(int tip, string title, string body)
        {
            if (Profiles.HasSeenTip(tip)) return;
            coachActive = true;
            Coach.Show(host, title, body, () =>
            {
                Profiles.MarkTipSeen(tip);
                coachActive = false;
            });
        }

        void Update()
        {
            FitLayout();
            ApplyShake();

            if (coachActive || current != Screen.Battle || Match == null) return;

            float step = 1f / Cfg.TicksPerSecond;

            if (Match.Phase == MatchPhase.Battle)
            {
                tickAccumulator += Mathf.Min(Time.deltaTime, 0.2f);
                while (tickAccumulator >= step && Match.Phase == MatchPhase.Battle)
                {
                    tickAccumulator -= step;
                    Match.Tick();
                }
                if (ActiveBattle != null)
                {
                    ActiveBattle.Alpha = Mathf.Clamp01(tickAccumulator / step);
                    ActiveBattle.Advance(Time.deltaTime);
                }
                if (BattleTimer != null && Match.Battle != null)
                {
                    int left = Mathf.Max(0, (Match.Battle.MaxTicks - Match.Battle.Ticks + Cfg.TicksPerSecond - 1) / Cfg.TicksPerSecond);
                    BattleTimer.text = Loc.Tr("battle.timer", left);
                }
                return;
            }

            // Battle just ended: let the last explosions settle, then show the result.
            if (resultDelay < 0f)
            {
                resultDelay = 0.8f;
                if (Match.Phase == MatchPhase.Finished && !rewardsGranted)
                {
                    int creditsBefore = Profiles.Profile.credits, trophiesBefore = Profiles.Profile.trophies;
                    Profiles.GrantMatchRewards(Match.Outcome);
                    lastCreditReward = Profiles.Profile.credits - creditsBefore;
                    lastTrophyReward = Profiles.Profile.trophies - trophiesBefore;
                    rewardsGranted = true;
                    if (Match.Outcome > 0) Sfx.Win();
                    else if (Match.Outcome < 0) Sfx.Lose();
                    Juice.Shake(28f);
                }
            }
            if (ActiveBattle != null) ActiveBattle.Advance(Time.deltaTime);
            resultDelay -= Time.deltaTime;
            if (resultDelay <= 0f)
            {
                resultDelay = -1f;
                ShowResult();
            }
        }
    }
}
