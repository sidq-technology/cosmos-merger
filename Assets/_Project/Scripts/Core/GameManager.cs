using System;
using System.Collections.Generic;
using CosmosMerge.Audio;
using CosmosMerge.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CosmosMerge.Core
{
    public enum GameState
    {
        Title,
        Playing,
        Paused,
        Ended,
        LevelComplete
    }

    /// <summary>
    /// Single run-state owner for CosmosMerge. Coordinates theme selection,
    /// 20-level campaign progression, endless sandbox, queue, and run lifecycle.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Themes")]
        [SerializeField] private List<ThemeConfig> availableThemes = new List<ThemeConfig>();

        [Header("Scene References")]
        [SerializeField] private DropController dropController;
        [SerializeField] private DangerLineDetector dangerLineDetector;
        [SerializeField] private VfxController vfxController;
        [SerializeField] private Transform itemsParent;
        [SerializeField] private MergeItem itemPrefab;

        [Header("Jar Geometry")]
        public float jarHalfWidth = 2.35f;
        public float jarBottomY = -3.85f;
        public float dangerLineY = 2.65f;
        public float dropSpawnY = 3.55f;

        private readonly List<MergeItem> _activeItems = new List<MergeItem>();
        private readonly HashSet<int> _sessionDiscovered = new HashSet<int>();
        private readonly List<int> _upcomingQueue = new List<int>();
        private readonly List<LevelConfig> _campaignLevels = new List<LevelConfig>();

        public GameState State { get; private set; } = GameState.Title;
        public GameMode Mode { get; private set; } = GameMode.AdventureLevel;
        public LevelConfig ActiveLevel { get; private set; }
        public ThemeConfig ActiveTheme { get; private set; }
        public int Score { get; private set; }
        public int BestScore { get; private set; }
        public int NextTierIndex => _upcomingQueue.Count > 0 ? _upcomingQueue[0] : 0;
        public int CurrentHeldTierIndex { get; private set; }
        public int ComboCount { get; private set; }
        public bool HasUsedReviveThisRun { get; private set; }
        public int DropsUsed { get; private set; }
        public int LevelTargetsReached { get; private set; }
        public int SecondaryTargetsReached { get; private set; }
        public int FrozenOrbsMelted { get; private set; }
        public int LastEarnedStars { get; private set; }
        public int LastEarnedCoins { get; private set; }
        public float BaseJarHalfWidth { get; private set; } = 2.35f;

        public int DropsRemaining => (Mode == GameMode.AdventureLevel && ActiveLevel != null && ActiveLevel.maxDrops > 0)
            ? Mathf.Max(0, ActiveLevel.maxDrops - DropsUsed)
            : -1;
        public float LevelTimeRemaining { get; private set; }
        public bool HasActiveTimer => Mode == GameMode.AdventureLevel && ActiveLevel != null && ActiveLevel.timeLimitSeconds > 0.1f;
        public float ActiveLateralWaveForce => (Mode == GameMode.AdventureLevel && ActiveLevel != null) ? ActiveLevel.lateralWaveForce : 0f;
        public bool HasEmergencyBoosterAvailable =>
            Mode == GameMode.AdventureLevel && State == GameState.Playing && ActiveLevel != null &&
            ((ActiveLevel.maxDrops > 0 && DropsRemaining > 0 && DropsRemaining <= 3) ||
             (HasActiveTimer && LevelTimeRemaining > 0f && LevelTimeRemaining <= 15f));
        public bool EndedByTimeout { get; private set; }
        public bool IsFeverActive => Time.time < _feverUntilTime;
        public float FeverTimeRemaining => Mathf.Max(0f, _feverUntilTime - Time.time);
        public VfxController Vfx => vfxController;

        public IReadOnlyList<ThemeConfig> AvailableThemes => availableThemes;
        public IReadOnlyList<MergeItem> ActiveItems => _activeItems;
        public IReadOnlyList<LevelConfig> CampaignLevels => _campaignLevels;
        public IReadOnlyList<int> UpcomingQueue => _upcomingQueue;

        public event Action<GameState> OnStateChanged;
        public event Action<int, int, bool> OnScoreChanged; // score, best, isNewBest
        public event Action<int> OnNextTierChanged;
        public event Action OnQueueChanged;
        public event Action<MergeTierData, bool> OnTierDiscovered; // tier, isFirstEver
        public event Action<ThemeConfig> OnThemeChanged;
        public event Action OnLevelProgressChanged;
        public event Action<float> OnTimerChanged;
        public event Action OnFirstDropCompleted;
        public event Action<bool> OnFeverChanged;
        public event Action<int, bool> OnComboChanged; // comboCount, isFeverActive

        private float _lastMergeTime = -10f;
        private float _lastDropTime = -10f;
        private int _lastTickSecond = -1;
        private float _feverUntilTime = -10f;
        private bool _wasFeverActive;
        private bool _waitingOutOfMovesCheck;
        private bool _isAdPresenting;
        private GameState _stateBeforeAd = GameState.Title;
        private PhysicsMaterial2D _orbPhysicsMaterial;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                SafeDestroy(gameObject);
                return;
            }
            Instance = this;
            if (Application.isPlaying)
            {
                Application.targetFrameRate = 60;
                QualitySettings.vSyncCount = 0;
            }
            BaseJarHalfWidth = jarHalfWidth;

            _campaignLevels.Clear();
            _campaignLevels.AddRange(LevelConfig.BuildDefaultCampaignLevels());

            _orbPhysicsMaterial = new PhysicsMaterial2D("OrbPhysicsMat")
            {
                friction = 0.35f,
                bounciness = 0.16f
            };
        }

        public void InitializeForTests()
        {
            Awake();
            EnsureDefaultThemesInMemory();
        }

        public void SetObjectiveProgressForTests(int primary, int secondary, int frozenMelted = 0)
        {
            LevelTargetsReached = primary;
            SecondaryTargetsReached = secondary;
            FrozenOrbsMelted = frozenMelted;
        }

        private static void SafeDestroy(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        private void Start()
        {
            EnsureDefaultThemesInMemory();
            string savedId = SaveService.Instance != null ? SaveService.Instance.Data.activeThemeId : "planets";
            SelectTheme(savedId);
            SetState(GameState.Title);
        }

        private void Update()
        {
            if (State != GameState.Playing) return;

            bool feverNow = IsFeverActive;
            if (feverNow != _wasFeverActive)
            {
                _wasFeverActive = feverNow;
                SpaceAtmosphereController.Instance?.SetFeverMode(feverNow);
                OnFeverChanged?.Invoke(feverNow);
                OnComboChanged?.Invoke(ComboCount, feverNow);
            }
            if (!feverNow && ComboCount > 0 && Time.time - _lastMergeTime > 1.55f)
            {
                ComboCount = 0;
                OnComboChanged?.Invoke(0, false);
            }

            if (HasActiveTimer && LevelTimeRemaining > 0f)
            {
                LevelTimeRemaining = Mathf.Max(0f, LevelTimeRemaining - Time.deltaTime);
                int sec = Mathf.CeilToInt(LevelTimeRemaining);
                if (sec != _lastTickSecond)
                {
                    _lastTickSecond = sec;
                    OnTimerChanged?.Invoke(LevelTimeRemaining);
                    if (sec > 0 && sec <= 10)
                        AudioManager.Instance?.PlayTimerTick(sec <= 5);
                }

                if (LevelTimeRemaining <= 0f)
                {
                    EndedByTimeout = true;
                    TriggerGameOver();
                    return;
                }
            }

            if (!_waitingOutOfMovesCheck) return;
            if (Mode != GameMode.AdventureLevel || ActiveLevel == null || ActiveLevel.maxDrops <= 0)
            {
                _waitingOutOfMovesCheck = false;
                return;
            }

            if (Time.time - Mathf.Max(_lastDropTime, _lastMergeTime) > 2.2f)
            {
                if (IsCurrentObjectiveComplete())
                {
                    _waitingOutOfMovesCheck = false;
                    CompleteActiveLevel();
                }
                else if (HasActiveCascadeMovement())
                {
                    // Keep waiting briefly while orbs are still actively falling/merging
                    _waitingOutOfMovesCheck = true;
                }
                else
                {
                    _waitingOutOfMovesCheck = false;
                    TriggerGameOver();
                }
            }
        }

        private bool HasActiveCascadeMovement()
        {
            for (int i = 0; i < _activeItems.Count; i++)
            {
                var item = _activeItems[i];
                if (item == null || !item.HasBeenDropped) continue;
                var rb = item.GetComponent<Rigidbody2D>();
                if (rb != null && rb.linearVelocity.sqrMagnitude > 0.12f)
                    return true;
            }
            return false;
        }

        /// <summary>Evaluates the full objective predicate (including DualTarget secondary counts & MeltCryoIce).</summary>
        public bool IsCurrentObjectiveComplete()
        {
            if (Mode != GameMode.AdventureLevel || ActiveLevel == null) return false;
            if (ActiveLevel.objectiveKind == ObjectiveKind.MeltCryoIce)
            {
                int remainingFrozen = 0;
                for (int i = 0; i < _activeItems.Count; i++)
                {
                    if (_activeItems[i] != null && _activeItems[i].IsFrozen)
                        remainingFrozen++;
                }
                return FrozenOrbsMelted >= ActiveLevel.targetCount || remainingFrozen == 0;
            }

            bool primaryDone = LevelTargetsReached >= ActiveLevel.targetCount;
            bool secondaryDone = ActiveLevel.objectiveKind != ObjectiveKind.DualTarget ||
                                 SecondaryTargetsReached >= ActiveLevel.secondaryTargetCount;
            return primaryDone && secondaryDone;
        }

        /// <summary>Returns true if at least one active orb pair in the jar can still merge (same tier, non-frozen, non-stone, reasonably close or moving).</summary>
        public bool HasAnyLegalMergeRemaining()
        {
            for (int i = 0; i < _activeItems.Count; i++)
            {
                var a = _activeItems[i];
                if (a == null || !a.HasBeenDropped || a.IsStoneBlocker || a.IsFrozen) continue;
                var rbA = a.GetComponent<Rigidbody2D>();
                if (rbA != null && rbA.linearVelocity.sqrMagnitude > 0.08f)
                    return true; // Orbs are still actively settling/cascading

                for (int j = i + 1; j < _activeItems.Count; j++)
                {
                    var b = _activeItems[j];
                    if (b == null || !b.HasBeenDropped || b.IsStoneBlocker || b.IsFrozen) continue;
                    if (a.TierIndex == b.TierIndex)
                    {
                        float maxReach = (a.TierData.radius + b.TierData.radius) * 1.45f;
                        if (Vector2.Distance(a.transform.position, b.transform.position) <= maxReach)
                            return true;
                    }
                }
            }
            return false;
        }

        public void SetAdPresenting(bool presenting)
        {
            _isAdPresenting = presenting;
            if (presenting)
            {
                _stateBeforeAd = State;
                if (State == GameState.Playing)
                    Time.timeScale = 0f;
            }
            else
            {
                Time.timeScale = State == GameState.Paused ? 0f : 1f;
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                SaveService.Instance?.SaveLocal(false);
                if (State == GameState.Playing && !_isAdPresenting)
                    PauseRun();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                SaveService.Instance?.SaveLocal(false);
                if (State == GameState.Playing && !_isAdPresenting)
                    PauseRun();
            }
        }

        public void ConfigureReferences(
            DropController dropper,
            DangerLineDetector dangerDetector,
            VfxController vfx,
            Transform container,
            MergeItem prefab,
            List<ThemeConfig> themes)
        {
            dropController = dropper;
            dangerLineDetector = dangerDetector;
            vfxController = vfx;
            itemsParent = container;
            itemPrefab = prefab;
            if (themes != null && themes.Count > 0)
                availableThemes = themes;
        }

        public void SelectTheme(string themeId)
        {
            EnsureDefaultThemesInMemory();
            ThemeConfig found = availableThemes.Find(t => t != null && t.themeId == themeId);
            if (found == null) found = availableThemes[0];

            ActiveTheme = found;
            if (SaveService.Instance != null)
            {
                SaveService.Instance.Data.activeThemeId = ActiveTheme.themeId;
                SaveService.Instance.SaveLocal(false);
                BestScore = SaveService.Instance.GetBestScore(ActiveTheme.themeId);
            }

            if (Camera.main != null)
                Camera.main.backgroundColor = ActiveTheme.backgroundColor;

            SpaceAtmosphereController.Instance?.ApplyThemeMood(ActiveTheme.themeId);
            OnThemeChanged?.Invoke(ActiveTheme);
            OnScoreChanged?.Invoke(Score, BestScore, false);
        }

        public void StartRun()
        {
            if (Mode == GameMode.AdventureLevel)
            {
                int lvl = ActiveLevel != null
                    ? ActiveLevel.levelNumber
                    : (SaveService.Instance != null ? SaveService.Instance.Data.highestUnlockedLevel : 1);
                StartLevel(lvl);
            }
            else
            {
                StartEndless(ActiveTheme != null ? ActiveTheme.themeId : "planets");
            }
        }

        public void StartEndless(string themeId = null)
        {
            Mode = GameMode.Endless;
            ActiveLevel = null;
            if (!string.IsNullOrEmpty(themeId))
                SelectTheme(themeId);
            ApplyJarScale(1f, 0.16f);
            BeginRunInternal();
        }

        public void StartLevel(int levelNumber)
        {
            if (_campaignLevels.Count == 0)
                _campaignLevels.AddRange(LevelConfig.BuildDefaultCampaignLevels());

            int idx = Mathf.Clamp(levelNumber - 1, 0, _campaignLevels.Count - 1);
            ActiveLevel = _campaignLevels[idx];
            Mode = GameMode.AdventureLevel;
            SelectTheme(ActiveLevel.themeId);
            ApplyJarScale(ActiveLevel.jarWidthScale, ActiveLevel.orbBounciness);
            BeginRunInternal();
            SpawnLevelStartingOrbs(ActiveLevel);
        }

        private void BeginRunInternal()
        {
            ClearAllItems();
            _sessionDiscovered.Clear();
            Score = 0;
            ComboCount = 0;
            DropsUsed = 0;
            LevelTargetsReached = 0;
            SecondaryTargetsReached = 0;
            FrozenOrbsMelted = 0;
            LastEarnedStars = 0;
            _waitingOutOfMovesCheck = false;
            EndedByTimeout = false;
            _lastTickSecond = -1;
            _feverUntilTime = -10f;
            _wasFeverActive = false;
            SpaceAtmosphereController.Instance?.SetFeverMode(false);
            SpaceAtmosphereController.Instance?.ApplyThemeMood(ActiveTheme != null ? ActiveTheme.themeId : "planets");
            OnFeverChanged?.Invoke(false);
            OnComboChanged?.Invoke(0, false);
            LevelTimeRemaining = HasActiveTimer ? ActiveLevel.timeLimitSeconds : 0f;
            HasUsedReviveThisRun = false;
            Time.timeScale = 1f;

            BestScore = SaveService.Instance != null
                ? SaveService.Instance.GetBestScore(ActiveTheme.themeId)
                : 0;

            EnsureQueueFilled();
            SetState(GameState.Playing);
            OnScoreChanged?.Invoke(Score, BestScore, false);
            OnLevelProgressChanged?.Invoke();
            OnTimerChanged?.Invoke(LevelTimeRemaining);

            if (dropController != null)
                dropController.PrepareNextItem(PopAndRollNextTier());
            if (dangerLineDetector != null)
                dangerLineDetector.ResetTimer();

            AudioManager.Instance?.PlayUiClick();
        }

        private void SpawnLevelStartingOrbs(LevelConfig lvl)
        {
            if (lvl == null) return;
            if (lvl.preSpawnTiers != null && lvl.preSpawnTiers.Length > 0)
            {
                int count = lvl.preSpawnTiers.Length;
                for (int i = 0; i < count; i++)
                {
                    float frac = count == 1 ? 0f : Mathf.Lerp(-0.68f, 0.68f, i / (float)(count - 1));
                    float x = frac * (jarHalfWidth - 0.48f);
                    float y = jarBottomY + 0.42f + (i % 2) * 0.58f;
                    SpawnItem(lvl.preSpawnTiers[i], new Vector3(x, y, 0f), isDropped: true);
                }
            }

            int iceCount = lvl.frozenOrbCount > 0 ? lvl.frozenOrbCount : (lvl.hasFrozenOrb ? 1 : 0);
            for (int i = 0; i < iceCount; i++)
            {
                float frac = iceCount == 1 ? 0f : Mathf.Lerp(-0.62f, 0.62f, i / (float)(iceCount - 1));
                float x = frac * (jarHalfWidth - 0.55f);
                float y = jarBottomY + 1.15f + (i % 2) * 0.58f;
                int iceTier = Mathf.Clamp(1 + (i % 2), 0, 3);
                var frozen = SpawnItem(iceTier, new Vector3(x, y, 0f), isDropped: true);
                frozen.SetFrozen(true);
            }

            for (int i = 0; i < lvl.stoneBlockerCount; i++)
            {
                float frac = lvl.stoneBlockerCount == 1 ? 0f : Mathf.Lerp(-0.62f, 0.62f, i / (float)(lvl.stoneBlockerCount - 1));
                float x = frac * (jarHalfWidth - 0.58f);
                float y = jarBottomY + 1.72f + (i % 2) * 0.48f;
                var blocker = SpawnItem(3, new Vector3(x, y, 0f), isDropped: true);
                blocker.SetStoneBlocker(2);
            }
        }

        public bool TryEmergencyExtension()
        {
            if (!HasEmergencyBoosterAvailable) return false;
            if (HasActiveTimer)
            {
                LevelTimeRemaining += 20f;
                _lastTickSecond = -1;
                OnTimerChanged?.Invoke(LevelTimeRemaining);
            }
            if (ActiveLevel != null && ActiveLevel.maxDrops > 0)
            {
                DropsUsed = Mathf.Max(0, DropsUsed - 5);
                _waitingOutOfMovesCheck = false;
                OnLevelProgressChanged?.Invoke();
            }

            AudioManager.Instance?.PlayDiscoverySting();
            vfxController?.PlayBurst(new Vector3(0f, dropSpawnY, 0f), Palette.SuccessMint, 14, 1.0f);
            return true;
        }

        public void NotifyFrozenOrbThawed()
        {
            if (State != GameState.Playing) return;
            FrozenOrbsMelted++;
            OnLevelProgressChanged?.Invoke();
            EvaluateLevelObjective(-1);
        }

        private void ApplyJarScale(float widthScale, float bounciness)
        {
            jarHalfWidth = BaseJarHalfWidth * Mathf.Clamp(widthScale, 0.78f, 1.05f);
            if (_orbPhysicsMaterial != null)
                _orbPhysicsMaterial.bounciness = bounciness;

            var jar = GameObject.Find("GameplayJar");
            if (jar == null) return;
            var left = jar.transform.Find("WallLeft");
            var right = jar.transform.Find("WallRight");
            var back = jar.transform.Find("JarBackdrop");
            var frame = jar.transform.Find("JarNeonFrame");
            var danger = jar.transform.Find("DangerLine");
            if (left != null) left.position = new Vector3(-(jarHalfWidth + 0.12f), left.position.y, 0f);
            if (right != null) right.position = new Vector3(jarHalfWidth + 0.12f, right.position.y, 0f);
            if (back != null) back.localScale = new Vector3(jarHalfWidth * 2f, back.localScale.y, 1f);
            if (frame != null) frame.localScale = new Vector3((jarHalfWidth * 2f + 0.48f) / 5.12f, 6.42f / 6.40f, 1f);
            if (danger != null) danger.localScale = new Vector3(jarHalfWidth * 2f - 0.06f, danger.localScale.y, 1f);
        }

        public bool CanSpawnAnotherDrop()
        {
            if (Mode != GameMode.AdventureLevel || ActiveLevel == null || ActiveLevel.maxDrops <= 0)
                return true;
            return DropsUsed < ActiveLevel.maxDrops;
        }

        public void NotifyItemDropped()
        {
            DropsUsed++;
            _lastDropTime = Time.time;

            if (SaveService.Instance != null && !SaveService.Instance.Data.hasCompletedFirstDropTutorial)
            {
                SaveService.Instance.Data.hasCompletedFirstDropTutorial = true;
                SaveService.Instance.SaveLocal(false);
                OnFirstDropCompleted?.Invoke();
            }

            OnLevelProgressChanged?.Invoke();

            if (Mode == GameMode.AdventureLevel && ActiveLevel != null && ActiveLevel.maxDrops > 0 && DropsUsed >= ActiveLevel.maxDrops)
            {
                _waitingOutOfMovesCheck = true;
            }
        }

        public void PauseRun()
        {
            if (State != GameState.Playing) return;
            Time.timeScale = 0f;
            SetState(GameState.Paused);
            AudioManager.Instance?.PlayUiClick();
        }

        public void ResumeRun()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            SetState(GameState.Playing);
            AudioManager.Instance?.PlayUiClick();
        }

        public void ReturnToTitle()
        {
            Time.timeScale = 1f;
            ClearAllItems();
            SetState(GameState.Title);
            AudioManager.Instance?.PlayUiClick();
        }

        public void RestartRun()
        {
            Time.timeScale = 1f;
            StartRun();
        }

        public void ReloadSceneClean()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void TriggerGameOver()
        {
            if (State != GameState.Playing) return;
            Time.timeScale = 1f;

            if (SaveService.Instance != null)
            {
                SaveService.Instance.Data.gamesPlayed++;
                SaveService.Instance.TrySetBestScore(ActiveTheme.themeId, Score);
                SaveService.Instance.SaveLocal(alsoSyncCloud: true);
            }

            SetState(GameState.Ended);
            AudioManager.Instance?.PlayGameOver();
        }

        public bool ReviveRun()
        {
            if (State != GameState.Ended || HasUsedReviveThisRun) return false;
            HasUsedReviveThisRun = true;
            _waitingOutOfMovesCheck = false;

            if (EndedByTimeout || (HasActiveTimer && LevelTimeRemaining <= 5f))
            {
                LevelTimeRemaining = Mathf.Max(LevelTimeRemaining, 0f) + 30f;
                EndedByTimeout = false;
                _lastTickSecond = -1;
                OnTimerChanged?.Invoke(LevelTimeRemaining);
            }

            if (Mode == GameMode.AdventureLevel && ActiveLevel != null && ActiveLevel.maxDrops > 0 && DropsUsed >= ActiveLevel.maxDrops)
            {
                // Grant +5 extra drops when revived on a move-limited level
                DropsUsed = Mathf.Max(0, ActiveLevel.maxDrops - 5);
                OnLevelProgressChanged?.Invoke();
            }

            // Clear upper 35% of the jar so the player gets breathing room (accounting for thawed Cryo targets)
            float clearAboveY = Mathf.Lerp(jarBottomY, dangerLineY, 0.45f);
            bool anyThawed = false;
            for (int i = _activeItems.Count - 1; i >= 0; i--)
            {
                var item = _activeItems[i];
                if (item == null)
                {
                    _activeItems.RemoveAt(i);
                    continue;
                }
                if (item.transform.position.y >= clearAboveY)
                {
                    if (item.IsFrozen)
                    {
                        item.SetFrozen(false);
                        FrozenOrbsMelted++;
                        anyThawed = true;
                    }
                    vfxController?.PlayBurst(item.transform.position, item.TierData.primaryColor, 10, 0.9f);
                    RemoveItem(item);
                    Destroy(item.gameObject);
                }
            }

            dangerLineDetector?.ResetTimer();
            SetState(GameState.Playing);
            if (anyThawed)
                OnLevelProgressChanged?.Invoke();
            EvaluateLevelObjective(-1);
            if (State != GameState.Playing)
                return true;

            if (dropController != null && !dropController.HasPendingItem && CanSpawnAnotherDrop())
                dropController.PrepareNextItem(PopAndRollNextTier());
            AudioManager.Instance?.PlayDiscoverySting();
            return true;
        }

        public MergeItem SpawnItem(int tierIndex, Vector3 worldPos, bool isDropped)
        {
            var tier = ActiveTheme.GetTier(tierIndex);
            var item = CreateOrInstantiateItem(worldPos);
            float grav = (Mode == GameMode.AdventureLevel && ActiveLevel != null) ? ActiveLevel.orbGravityScale : 1.45f;
            item.Initialize(ActiveTheme.themeId, tier, _orbPhysicsMaterial, isDropped, grav);
            _activeItems.Add(item);
            return item;
        }

        public void HandleMerge(MergeItem a, MergeItem b)
        {
            if (State != GameState.Playing || a == null || b == null) return;
            if (a.IsStoneBlocker || b.IsStoneBlocker) return;
            if (a.TierIndex != b.TierIndex) return;

            int currentTier = a.TierIndex;
            Vector3 midPoint = (a.transform.position + b.transform.position) * 0.5f;

            RemoveItem(a);
            RemoveItem(b);
            Destroy(a.gameObject);
            Destroy(b.gameObject);

            if (Time.time - _lastMergeTime <= 1.55f)
                ComboCount++;
            else
                ComboCount = 1;
            _lastMergeTime = Time.time;

            if (ComboCount >= 3)
            {
                bool newlyTriggered = !IsFeverActive;
                _feverUntilTime = Mathf.Max(_feverUntilTime + 1.5f, Time.time + 6.5f);
                _feverUntilTime = Mathf.Min(_feverUntilTime, Time.time + 8.5f);
                if (newlyTriggered)
                {
                    _wasFeverActive = true;
                    SpaceAtmosphereController.Instance?.SetFeverMode(true);
                    OnFeverChanged?.Invoke(true);
                    AudioManager.Instance?.PlayFeverActivate();
                    vfxController?.PlayCosmicFeverBanner(midPoint);
                }
            }
            OnComboChanged?.Invoke(ComboCount, IsFeverActive);

            int nextTierIndex = currentTier + 1;
            if (nextTierIndex <= ActiveTheme.MaxTierIndex)
            {
                var merged = SpawnItem(nextTierIndex, midPoint, isDropped: true);
                merged.PlayMergePop();

                var rb = merged.GetComponent<Rigidbody2D>();
                if (rb != null)
                    rb.AddForce(Vector2.up * 1.4f, ForceMode2D.Impulse);

                var tierData = ActiveTheme.GetTier(nextTierIndex);
                int earnedPts = tierData.scoreValue * (ComboCount > 2 ? 2 : 1) * (IsFeverActive ? 2 : 1);
                AddScore(earnedPts);
                float vfxScale = 0.85f + nextTierIndex * 0.11f;
                vfxController?.PlayBurst(midPoint, tierData.primaryColor, 12 + nextTierIndex * 2, vfxScale);
                vfxController?.PlayFloatingScore(midPoint, earnedPts, ComboCount, IsFeverActive);
                SpaceAtmosphereController.Instance?.TriggerAuroraPulse(tierData.primaryColor, ComboCount >= 2 ? 0.90f : 0.45f);
                if (nextTierIndex >= 5)
                    vfxController?.ShakeCamera(0.08f, 0.14f);

                AudioManager.Instance?.PlayMergePop(nextTierIndex, ComboCount);
                AchievementsAndLeaderboardService.Instance?.RecordMerge(ActiveTheme.themeId, nextTierIndex, ComboCount);

                ApplyMergeShockwaves(midPoint);

                // EdTech Discovery Toast when first reached in session or lifetime
                if (_sessionDiscovered.Add(nextTierIndex))
                {
                    bool firstEver = SaveService.Instance != null &&
                                     SaveService.Instance.MarkDiscovered(ActiveTheme.themeId, nextTierIndex);
                    OnTierDiscovered?.Invoke(tierData, firstEver);
                    if (firstEver)
                        AudioManager.Instance?.PlayDiscoverySting();
                }

                EvaluateLevelObjective(nextTierIndex);
            }
            else
            {
                // Max tier + max tier vanishes with mega bonus!
                var maxTier = ActiveTheme.GetTier(currentTier);
                int megaPts = maxTier.scoreValue * 2 * (IsFeverActive ? 2 : 1);
                AddScore(megaPts);
                vfxController?.PlayBurst(midPoint, Palette.AccentGold, 32, 1.85f);
                vfxController?.PlayFloatingScore(midPoint, megaPts, ComboCount, IsFeverActive);
                vfxController?.ShakeCamera(0.16f, 0.28f);
                AudioManager.Instance?.PlayDiscoverySting();
                ApplyMergeShockwaves(midPoint);
                EvaluateLevelObjective(currentTier);
            }
        }

        private void ApplyMergeShockwaves(Vector3 midPoint)
        {
            bool brokeIce = false;
            bool crackedStone = false;
            for (int i = _activeItems.Count - 1; i >= 0; i--)
            {
                var item = _activeItems[i];
                if (item == null) continue;
                float dist = Vector3.Distance(item.transform.position, midPoint);

                if (item.IsFrozen && dist < 2.25f)
                {
                    item.SetFrozen(false);
                    FrozenOrbsMelted++;
                    vfxController?.PlayBurst(item.transform.position, Palette.IceBlue, 14, 0.9f);
                    brokeIce = true;
                }
                else if (item.IsStoneBlocker && dist < 2.35f)
                {
                    crackedStone = true;
                    if (item.DamageStoneBlocker(1))
                    {
                        Vector3 pos = item.transform.position;
                        vfxController?.PlayBurst(pos, Palette.WarnAmber, 18, 1.1f);
                        AddScore(25);
                        RemoveItem(item);
                        Destroy(item.gameObject);
                    }
                }
            }

            if (brokeIce || crackedStone)
                AudioManager.Instance?.PlayIceBreak();
            if (brokeIce)
                OnLevelProgressChanged?.Invoke();
        }

        private void EvaluateLevelObjective(int reachedTierIndex)
        {
            if (Mode != GameMode.AdventureLevel || ActiveLevel == null || State != GameState.Playing)
                return;

            bool progressChanged = false;
            bool won = false;

            if (ActiveLevel.objectiveKind == ObjectiveKind.MeltCryoIce)
            {
                int remainingFrozen = 0;
                for (int i = 0; i < _activeItems.Count; i++)
                {
                    if (_activeItems[i] != null && _activeItems[i].IsFrozen)
                        remainingFrozen++;
                }
                LevelTargetsReached = Mathf.Min(ActiveLevel.targetCount, FrozenOrbsMelted);
                progressChanged = true;
                won = FrozenOrbsMelted >= ActiveLevel.targetCount || remainingFrozen == 0;
            }
            else
            {
                if (reachedTierIndex >= 0 && reachedTierIndex == ActiveLevel.targetTierIndex)
                {
                    LevelTargetsReached++;
                    progressChanged = true;
                }
                if (ActiveLevel.objectiveKind == ObjectiveKind.DualTarget &&
                    reachedTierIndex >= 0 && reachedTierIndex == ActiveLevel.secondaryTierIndex)
                {
                    SecondaryTargetsReached++;
                    progressChanged = true;
                }

                bool primaryDone = LevelTargetsReached >= ActiveLevel.targetCount;
                bool secondaryDone = ActiveLevel.objectiveKind != ObjectiveKind.DualTarget ||
                                     SecondaryTargetsReached >= ActiveLevel.secondaryTargetCount;
                won = primaryDone && secondaryDone;
            }

            if (progressChanged)
                OnLevelProgressChanged?.Invoke();
            if (won)
                CompleteActiveLevel();
        }

        private void CompleteActiveLevel()
        {
            if (State != GameState.Playing || ActiveLevel == null) return;
            _waitingOutOfMovesCheck = false;

            int stars = 3;
            if (ActiveLevel.maxDrops > 0)
            {
                float usedRatio = (float)DropsUsed / ActiveLevel.maxDrops;
                stars = usedRatio <= 0.72f ? 3 : (usedRatio <= 0.90f ? 2 : 1);
            }
            else if (HasUsedReviveThisRun)
            {
                stars = 2;
            }
            LastEarnedStars = stars;

            if (SaveService.Instance != null)
            {
                SaveService.Instance.Data.gamesPlayed++;
                SaveService.Instance.TrySetBestScore(ActiveTheme.themeId, Score);
                LastEarnedCoins = SaveService.Instance.RecordLevelWin(ActiveLevel.levelNumber, stars, ActiveLevel.coinReward);
            }
            else
            {
                LastEarnedCoins = 0;
            }

            AchievementsAndLeaderboardService.Instance?.RecordLevelCleared(ActiveLevel.levelNumber);
            SetState(GameState.LevelComplete);
            AudioManager.Instance?.PlayLevelWin();
        }

        public void AddScore(int delta)
        {
            if (delta <= 0) return;
            Score += delta;
            bool isNewBest = false;
            if (Score > BestScore)
            {
                BestScore = Score;
                isNewBest = true;
                SaveService.Instance?.TrySetBestScore(ActiveTheme.themeId, BestScore);
            }
            AchievementsAndLeaderboardService.Instance?.RecordScore(Score);
            OnScoreChanged?.Invoke(Score, BestScore, isNewBest);
        }

        public int PopAndRollNextTier()
        {
            EnsureQueueFilled();
            int chosen = _upcomingQueue[0];
            _upcomingQueue.RemoveAt(0);
            CurrentHeldTierIndex = chosen;
            EnsureQueueFilled();
            OnNextTierChanged?.Invoke(NextTierIndex);
            OnQueueChanged?.Invoke();
            return chosen;
        }

        /// <summary>Swaps the currently held orb with the next queued orb when player taps the Queue ring.</summary>
        public bool TrySwapHeldWithNext()
        {
            if (State != GameState.Playing || dropController == null || !dropController.HasPendingItem)
                return false;

            EnsureQueueFilled();
            if (_upcomingQueue.Count == 0) return false;

            int oldHeld = CurrentHeldTierIndex;
            int nextTier = _upcomingQueue[0];
            _upcomingQueue[0] = oldHeld;
            CurrentHeldTierIndex = nextTier;

            dropController.ReplacePendingTier(CurrentHeldTierIndex);
            AudioManager.Instance?.PlaySwap();
            OnNextTierChanged?.Invoke(NextTierIndex);
            OnQueueChanged?.Invoke();
            return true;
        }

        public void RemoveItem(MergeItem item)
        {
            _activeItems.Remove(item);
        }

        private void EnsureQueueFilled()
        {
            var (minDrop, maxDrop) = Mode == GameMode.AdventureLevel
                ? LevelConfig.GetDropTierRange(ActiveLevel)
                : (0, 3);
            int maxAllowed = ActiveTheme != null ? ActiveTheme.MaxTierIndex : 4;
            minDrop = Mathf.Clamp(minDrop, 0, maxAllowed);
            maxDrop = Mathf.Clamp(maxDrop, minDrop, maxAllowed);
            while (_upcomingQueue.Count < 3)
            {
                _upcomingQueue.Add(UnityEngine.Random.Range(minDrop, maxDrop + 1));
            }
        }

        private void RollNextTier()
        {
            EnsureQueueFilled();
            OnNextTierChanged?.Invoke(NextTierIndex);
            OnQueueChanged?.Invoke();
        }

        private void SetState(GameState newState)
        {
            State = newState;
            if (Application.isPlaying)
            {
                Screen.sleepTimeout = newState == GameState.Playing
                    ? SleepTimeout.NeverSleep
                    : SleepTimeout.SystemSetting;
            }
            OnStateChanged?.Invoke(State);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                if (Application.isPlaying)
                    Screen.sleepTimeout = SleepTimeout.SystemSetting;
                Instance = null;
            }
        }

        private void ClearAllItems()
        {
            for (int i = _activeItems.Count - 1; i >= 0; i--)
            {
                if (_activeItems[i] != null)
                {
                    _activeItems[i].gameObject.SetActive(false);
                    SafeDestroy(_activeItems[i].gameObject);
                }
            }
            _activeItems.Clear();

            if (dropController != null)
                dropController.ClearPending();
        }

        private MergeItem CreateOrInstantiateItem(Vector3 worldPos)
        {
            if (itemPrefab != null)
                return Instantiate(itemPrefab, worldPos, Quaternion.identity, itemsParent);

            var go = new GameObject("MergeOrb");
            go.transform.SetParent(itemsParent);
            go.transform.position = worldPos;
            return go.AddComponent<MergeItem>();
        }

        private void EnsureDefaultThemesInMemory()
        {
            if (availableThemes != null && availableThemes.Count >= 3) return;
            availableThemes = new List<ThemeConfig>
            {
                CreatePlanetsThemeRuntime(),
                CreateFruitsThemeRuntime(),
                CreateOceanThemeRuntime()
            };
        }

        public static ThemeConfig CreatePlanetsThemeRuntime()
        {
            var theme = ScriptableObject.CreateInstance<ThemeConfig>();
            theme.themeId = "planets";
            theme.themeTitle = "Solar System";
            theme.subtitle = "Merge cosmic worlds & learn space facts!";
            theme.unlockedByDefault = true;
            theme.backgroundColor = Palette.SpaceDeep;
            theme.jarTintColor = Palette.JarInnerBg;
            theme.trimColor = Palette.JarTrim;
            theme.tiers = new List<MergeTierData>
            {
                Tier(0, "Asteroid", 0.23f, 2, "#8D99AE", "#5C677D", DecorationType.Cratered, "Asteroids are rocky leftovers from when our solar system formed 4.6B years ago!", "Cosmic/planet_0"),
                Tier(1, "Moon", 0.30f, 4, "#CBD5E1", "#94A3B8", DecorationType.Cratered, "The Moon is drifting away from Earth by about 3.8 cm every year!", "Cosmic/planet_1"),
                Tier(2, "Mercury", 0.37f, 8, "#B0A89F", "#7F776E", DecorationType.Cratered, "Mercury zips around the Sun fastest — a year there is just 88 Earth days!", "Cosmic/planet_2"),
                Tier(3, "Mars", 0.45f, 16, "#E76F51", "#9E3B24", DecorationType.Cratered, "Mars hosts Olympus Mons, a volcano three times taller than Mount Everest!", "Cosmic/planet_3"),
                Tier(4, "Venus", 0.54f, 32, "#F4A261", "#E9C46A", DecorationType.None, "Venus spins backward compared to most planets — the Sun rises in the west!", "Cosmic/planet_4"),
                Tier(5, "Earth", 0.63f, 64, "#3A86FF", "#2EC4B6", DecorationType.None, "Earth is the only known world with liquid oceans on its surface!", "Cosmic/planet_5"),
                Tier(6, "Neptune", 0.72f, 128, "#4361EE", "#7209B7", DecorationType.None, "Neptune has the fastest winds in the solar system, over 2,000 km/h!", "Cosmic/planet_6"),
                Tier(7, "Uranus", 0.81f, 256, "#4CC9F0", "#90E0EF", DecorationType.PlanetRing, "Uranus rolls on its side at a 98-degree tilt as it orbits the Sun!", "Cosmic/planet_7"),
                Tier(8, "Saturn", 0.92f, 512, "#F3C677", "#FDE68A", DecorationType.PlanetRing, "Saturn's sparkling rings are made of billions of ice and rock chunks!", "Cosmic/planet_8"),
                Tier(9, "Jupiter", 1.04f, 1024, "#E07A5F", "#F2CC8F", DecorationType.None, "Jupiter is so huge that over 1,300 Earths could fit inside it!", "Cosmic/planet_9"),
                Tier(10, "Sun", 1.16f, 2048, "#FFB703", "#FB8500", DecorationType.SunRays, "The Sun holds 99.86% of all mass in our entire solar system!", "Cosmic/planet_10")
            };
            return theme;
        }

        public static ThemeConfig CreateFruitsThemeRuntime()
        {
            var theme = ScriptableObject.CreateInstance<ThemeConfig>();
            theme.themeId = "fruits";
            theme.themeTitle = "Cute Fruits";
            theme.subtitle = "Juicy orchard merge & healthy food facts!";
            theme.unlockedByDefault = false;
            theme.backgroundColor = Palette.Hex("#1A142E");
            theme.jarTintColor = Palette.Hex("#251D3D");
            theme.trimColor = Palette.Hex("#8B5CF6");
            theme.tiers = new List<MergeTierData>
            {
                Tier(0, "Blueberry", 0.23f, 2, "#4F46E5", "#818CF8", DecorationType.LeafStem, "Blueberries are tiny brain-boosters packed with antioxidants!", "Cosmic/Fruits/fruit_0"),
                Tier(1, "Cherry", 0.30f, 4, "#E11D48", "#FB7185", DecorationType.LeafStem, "Sweet cherries belong to the rose family of plants!", "Cosmic/Fruits/fruit_1"),
                Tier(2, "Strawberry", 0.37f, 8, "#EF4444", "#FDE047", DecorationType.SeedSpecks, "Strawberries are the only fruit that wear their seeds on the outside!", "Cosmic/Fruits/fruit_2"),
                Tier(3, "Tangerine", 0.45f, 16, "#F97316", "#FDBA74", DecorationType.LeafStem, "Tangerines are rich in Vitamin C, keeping your immune system strong!", "Cosmic/Fruits/fruit_3"),
                Tier(4, "Lemon", 0.54f, 32, "#FACC15", "#FEF08A", DecorationType.LeafStem, "A single lemon tree can produce up to 600 pounds of lemons a year!", "Cosmic/Fruits/fruit_4"),
                Tier(5, "Kiwi", 0.63f, 64, "#84CC16", "#365314", DecorationType.SeedSpecks, "Kiwis actually contain more Vitamin C per gram than oranges!", "Cosmic/Fruits/fruit_5"),
                Tier(6, "Peach", 0.72f, 128, "#FB923C", "#F43F5E", DecorationType.LeafStem, "Peaches originated in ancient China more than 8,000 years ago!", "Cosmic/Fruits/fruit_6"),
                Tier(7, "Apple", 0.81f, 256, "#DC2626", "#FCA5A5", DecorationType.LeafStem, "About 25% of an apple's volume is air — that's why apples float in water!", "Cosmic/Fruits/fruit_7"),
                Tier(8, "Pineapple", 0.92f, 512, "#EAB308", "#FDE047", DecorationType.SeedSpecks, "One pineapple is actually dozens of small berries fused together!", "Cosmic/Fruits/fruit_8"),
                Tier(9, "Melon", 1.04f, 1024, "#10B981", "#A7F3D0", DecorationType.LeafStem, "Cantaloupe melons are around 90% water — super refreshing!", "Cosmic/Fruits/fruit_9"),
                Tier(10, "Watermelon", 1.16f, 2048, "#16A34A", "#F43F5E", DecorationType.SeedSpecks, "Watermelons are both a fruit and a vegetable — related to cucumbers!", "Cosmic/Fruits/fruit_10")
            };
            return theme;
        }

        public static ThemeConfig CreateOceanThemeRuntime()
        {
            var theme = ScriptableObject.CreateInstance<ThemeConfig>();
            theme.themeId = "ocean";
            theme.themeTitle = "Deep Ocean";
            theme.subtitle = "Discover glowing sea creatures & marine biology!";
            theme.unlockedByDefault = false;
            theme.backgroundColor = Palette.Hex("#071B2E");
            theme.jarTintColor = Palette.Hex("#0A2540");
            theme.trimColor = Palette.NeonCyan;
            theme.tiers = new List<MergeTierData>
            {
                Tier(0, "Shrimp", 0.23f, 2, "#FB7185", "#FDE047", DecorationType.OceanCaustics, "Clean-up shrimp set up underwater cleaning stations to help bigger fish!", "Cosmic/Ocean/ocean_0"),
                Tier(1, "Clownfish", 0.30f, 4, "#F97316", "#F8FAFC", DecorationType.OceanCaustics, "Clownfish live safely inside stinging sea anemones thanks to a special slime coat!", "Cosmic/Ocean/ocean_1"),
                Tier(2, "Crab", 0.37f, 8, "#EF4444", "#FCA5A5", DecorationType.OceanCaustics, "Most crabs walk sideways because their leg joints bend outward cleanly!", "Cosmic/Ocean/ocean_2"),
                Tier(3, "Sea Turtle", 0.45f, 16, "#10B981", "#A7F3D0", DecorationType.OceanCaustics, "Sea turtles navigate thousands of miles using Earth's magnetic field!", "Cosmic/Ocean/ocean_3"),
                Tier(4, "Octopus", 0.54f, 32, "#A855F7", "#F472B6", DecorationType.OceanCaustics, "An octopus has three hearts and blue copper-based blood!", "Cosmic/Ocean/ocean_4"),
                Tier(5, "Penguin", 0.63f, 64, "#334155", "#38BDF8", DecorationType.OceanCaustics, "Emperor penguins can dive deeper than 500 meters on a single breath!", "Cosmic/Ocean/ocean_5"),
                Tier(6, "Dolphin", 0.72f, 128, "#0EA5E9", "#BAE6FD", DecorationType.OceanCaustics, "Dolphins call each other using unique signature whistles like names!", "Cosmic/Ocean/ocean_6"),
                Tier(7, "Manta Ray", 0.81f, 256, "#6366F1", "#67E8F9", DecorationType.OceanCaustics, "Manta rays have the largest brains of all fish in the ocean!", "Cosmic/Ocean/ocean_7"),
                Tier(8, "Hammerhead", 0.92f, 512, "#0284C7", "#E2E8F0", DecorationType.OceanCaustics, "A hammerhead shark's wide head gives it a full 360-degree view!", "Cosmic/Ocean/ocean_8"),
                Tier(9, "Orca Whale", 1.04f, 1024, "#1E293B", "#F8FAFC", DecorationType.OceanCaustics, "Orcas live in tight family pods and teach hunting skills to their calves!", "Cosmic/Ocean/ocean_9"),
                Tier(10, "Blue Whale", 1.16f, 2048, "#1D4ED8", "#38BDF8", DecorationType.OceanCaustics, "The Blue Whale is the largest animal ever to live — its heart is the size of a car!", "Cosmic/Ocean/ocean_10")
            };
            return theme;
        }

        private static MergeTierData Tier(int index, string name, float radius, int score, string primaryHex, string accentHex, DecorationType deco, string fact, string resourcePath = null)
        {
            return new MergeTierData
            {
                tierIndex = index,
                displayName = name,
                radius = radius,
                scoreValue = score,
                primaryColor = Palette.Hex(primaryHex),
                accentColor = Palette.Hex(accentHex),
                decoration = deco,
                funFact = fact,
                customSprite = !string.IsNullOrEmpty(resourcePath) ? Resources.Load<Sprite>(resourcePath) : null
            };
        }
    }
}
