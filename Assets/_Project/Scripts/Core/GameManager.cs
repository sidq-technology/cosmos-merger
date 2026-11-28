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
        Ended
    }

    /// <summary>
    /// Single run-state owner for CosmosMerge. Coordinates theme selection,
    /// score progression, discovery events, and run lifecycle.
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

        public GameState State { get; private set; } = GameState.Title;
        public ThemeConfig ActiveTheme { get; private set; }
        public int Score { get; private set; }
        public int BestScore { get; private set; }
        public int NextTierIndex { get; private set; }
        public int ComboCount { get; private set; }
        public bool HasUsedReviveThisRun { get; private set; }

        public IReadOnlyList<ThemeConfig> AvailableThemes => availableThemes;
        public IReadOnlyList<MergeItem> ActiveItems => _activeItems;

        public event Action<GameState> OnStateChanged;
        public event Action<int, int, bool> OnScoreChanged; // score, best, isNewBest
        public event Action<int> OnNextTierChanged;
        public event Action<MergeTierData, bool> OnTierDiscovered; // tier, isFirstEver
        public event Action<ThemeConfig> OnThemeChanged;

        private float _lastMergeTime = -10f;
        private PhysicsMaterial2D _orbPhysicsMaterial;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _orbPhysicsMaterial = new PhysicsMaterial2D("OrbPhysicsMat")
            {
                friction = 0.35f,
                bounciness = 0.16f
            };
        }

        private void Start()
        {
            EnsureDefaultThemesInMemory();
            string savedId = SaveService.Instance != null ? SaveService.Instance.Data.activeThemeId : "planets";
            SelectTheme(savedId);
            SetState(GameState.Title);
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

            OnThemeChanged?.Invoke(ActiveTheme);
            OnScoreChanged?.Invoke(Score, BestScore, false);
        }

        public void StartRun()
        {
            ClearAllItems();
            _sessionDiscovered.Clear();
            Score = 0;
            ComboCount = 0;
            HasUsedReviveThisRun = false;
            Time.timeScale = 1f;

            BestScore = SaveService.Instance != null
                ? SaveService.Instance.GetBestScore(ActiveTheme.themeId)
                : 0;

            RollNextTier();
            SetState(GameState.Playing);
            OnScoreChanged?.Invoke(Score, BestScore, false);

            if (dropController != null)
                dropController.PrepareNextItem(PopAndRollNextTier());
            if (dangerLineDetector != null)
                dangerLineDetector.ResetTimer();

            AudioManager.Instance?.PlayUiClick();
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
                SaveService.Instance.Data.coins += Mathf.Max(1, Score / 50);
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

            // Clear upper 35% of the jar so the player gets breathing room
            float clearAboveY = Mathf.Lerp(jarBottomY, dangerLineY, 0.45f);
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
                    vfxController?.PlayBurst(item.transform.position, item.TierData.primaryColor, 10);
                    RemoveItem(item);
                    Destroy(item.gameObject);
                }
            }

            dangerLineDetector?.ResetTimer();
            SetState(GameState.Playing);
            if (dropController != null && !dropController.HasPendingItem)
                dropController.PrepareNextItem(PopAndRollNextTier());
            AudioManager.Instance?.PlayDiscoverySting();
            return true;
        }

        public MergeItem SpawnItem(int tierIndex, Vector3 worldPos, bool isDropped)
        {
            var tier = ActiveTheme.GetTier(tierIndex);
            var item = CreateOrInstantiateItem(worldPos);
            item.Initialize(ActiveTheme.themeId, tier, _orbPhysicsMaterial, isDropped);
            _activeItems.Add(item);
            return item;
        }

        public void HandleMerge(MergeItem a, MergeItem b)
        {
            if (State != GameState.Playing || a == null || b == null) return;
            if (a.TierIndex != b.TierIndex) return;

            int currentTier = a.TierIndex;
            Vector3 midPoint = (a.transform.position + b.transform.position) * 0.5f;

            RemoveItem(a);
            RemoveItem(b);
            Destroy(a.gameObject);
            Destroy(b.gameObject);

            if (Time.time - _lastMergeTime <= 1.25f)
                ComboCount++;
            else
                ComboCount = 1;
            _lastMergeTime = Time.time;

            int nextTierIndex = currentTier + 1;
            if (nextTierIndex <= ActiveTheme.MaxTierIndex)
            {
                var merged = SpawnItem(nextTierIndex, midPoint, isDropped: true);
                merged.PlayMergePop();

                var rb = merged.GetComponent<Rigidbody2D>();
                if (rb != null)
                    rb.AddForce(Vector2.up * 1.4f, ForceMode2D.Impulse);

                var tierData = ActiveTheme.GetTier(nextTierIndex);
                AddScore(tierData.scoreValue * (ComboCount > 2 ? 2 : 1));
                vfxController?.PlayBurst(midPoint, tierData.primaryColor, 10 + nextTierIndex * 2);
                if (nextTierIndex >= 6)
                    vfxController?.ShakeCamera(0.08f, 0.14f);

                AudioManager.Instance?.PlayMergePop(nextTierIndex);

                // EdTech Discovery Toast when first reached in session or lifetime
                if (_sessionDiscovered.Add(nextTierIndex))
                {
                    bool firstEver = SaveService.Instance != null &&
                                     SaveService.Instance.MarkDiscovered(ActiveTheme.themeId, nextTierIndex);
                    OnTierDiscovered?.Invoke(tierData, firstEver);
                    if (firstEver)
                        AudioManager.Instance?.PlayDiscoverySting();
                }
            }
            else
            {
                // Max tier + max tier vanishes with mega bonus!
                var maxTier = ActiveTheme.GetTier(currentTier);
                AddScore(maxTier.scoreValue * 2);
                vfxController?.PlayBurst(midPoint, Palette.AccentGold, 30);
                vfxController?.ShakeCamera(0.14f, 0.25f);
                AudioManager.Instance?.PlayDiscoverySting();
            }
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
            OnScoreChanged?.Invoke(Score, BestScore, isNewBest);
        }

        public int PopAndRollNextTier()
        {
            int chosen = NextTierIndex;
            RollNextTier();
            return chosen;
        }

        public void RemoveItem(MergeItem item)
        {
            _activeItems.Remove(item);
        }

        private void RollNextTier()
        {
            // Only spawn tiers 0..3 so larger tiers must be earned via merging
            int maxDrop = Mathf.Min(3, ActiveTheme != null ? ActiveTheme.MaxTierIndex : 3);
            NextTierIndex = UnityEngine.Random.Range(0, maxDrop + 1);
            OnNextTierChanged?.Invoke(NextTierIndex);
        }

        private void SetState(GameState newState)
        {
            State = newState;
            OnStateChanged?.Invoke(State);
        }

        private void ClearAllItems()
        {
            for (int i = _activeItems.Count - 1; i >= 0; i--)
            {
                if (_activeItems[i] != null)
                    Destroy(_activeItems[i].gameObject);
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
            if (availableThemes != null && availableThemes.Count > 0) return;
            availableThemes = new List<ThemeConfig>
            {
                CreatePlanetsThemeRuntime(),
                CreateFruitsThemeRuntime()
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
                Tier(0, "Asteroid", 0.23f, 2, "#8D99AE", "#5C677D", DecorationType.Cratered, "Asteroids are rocky leftovers from when our solar system formed 4.6B years ago!"),
                Tier(1, "Moon", 0.30f, 4, "#CBD5E1", "#94A3B8", DecorationType.Cratered, "The Moon is drifting away from Earth by about 3.8 cm every year!"),
                Tier(2, "Mercury", 0.37f, 8, "#B0A89F", "#7F776E", DecorationType.Cratered, "Mercury zips around the Sun fastest — a year there is just 88 Earth days!"),
                Tier(3, "Mars", 0.45f, 16, "#E76F51", "#9E3B24", DecorationType.Cratered, "Mars hosts Olympus Mons, a volcano three times taller than Mount Everest!"),
                Tier(4, "Venus", 0.54f, 32, "#F4A261", "#E9C46A", DecorationType.None, "Venus spins backward compared to most planets — the Sun rises in the west!"),
                Tier(5, "Earth", 0.63f, 64, "#3A86FF", "#2EC4B6", DecorationType.None, "Earth is the only known world with liquid oceans on its surface!"),
                Tier(6, "Neptune", 0.72f, 128, "#4361EE", "#7209B7", DecorationType.None, "Neptune has the fastest winds in the solar system, over 2,000 km/h!"),
                Tier(7, "Uranus", 0.81f, 256, "#4CC9F0", "#90E0EF", DecorationType.PlanetRing, "Uranus rolls on its side at a 98-degree tilt as it orbits the Sun!"),
                Tier(8, "Saturn", 0.92f, 512, "#F3C677", "#FDE68A", DecorationType.PlanetRing, "Saturn's sparkling rings are made of billions of ice and rock chunks!"),
                Tier(9, "Jupiter", 1.04f, 1024, "#E07A5F", "#F2CC8F", DecorationType.None, "Jupiter is so huge that over 1,300 Earths could fit inside it!"),
                Tier(10, "Sun", 1.16f, 2048, "#FFB703", "#FB8500", DecorationType.SunRays, "The Sun holds 99.86% of all mass in our entire solar system!")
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
                Tier(0, "Blueberry", 0.23f, 2, "#4F46E5", "#818CF8", DecorationType.LeafStem, "Blueberries are tiny brain-boosters packed with antioxidants!"),
                Tier(1, "Cherry", 0.30f, 4, "#E11D48", "#FB7185", DecorationType.LeafStem, "Sweet cherries belong to the rose family of plants!"),
                Tier(2, "Strawberry", 0.37f, 8, "#EF4444", "#FDE047", DecorationType.SeedSpecks, "Strawberries are the only fruit that wear their seeds on the outside!"),
                Tier(3, "Tangerine", 0.45f, 16, "#F97316", "#FDBA74", DecorationType.LeafStem, "Tangerines are rich in Vitamin C, keeping your immune system strong!"),
                Tier(4, "Lemon", 0.54f, 32, "#FACC15", "#FEF08A", DecorationType.LeafStem, "A single lemon tree can produce up to 600 pounds of lemons a year!"),
                Tier(5, "Kiwi", 0.63f, 64, "#84CC16", "#365314", DecorationType.SeedSpecks, "Kiwis actually contain more Vitamin C per gram than oranges!"),
                Tier(6, "Peach", 0.72f, 128, "#FB923C", "#F43F5E", DecorationType.LeafStem, "Peaches originated in ancient China more than 8,000 years ago!"),
                Tier(7, "Apple", 0.81f, 256, "#DC2626", "#FCA5A5", DecorationType.LeafStem, "About 25% of an apple's volume is air — that's why apples float in water!"),
                Tier(8, "Pineapple", 0.92f, 512, "#EAB308", "#FDE047", DecorationType.SeedSpecks, "One pineapple is actually dozens of small berries fused together!"),
                Tier(9, "Melon", 1.04f, 1024, "#10B981", "#A7F3D0", DecorationType.LeafStem, "Cantaloupe melons are around 90% water — super refreshing!"),
                Tier(10, "Watermelon", 1.16f, 2048, "#16A34A", "#F43F5E", DecorationType.SeedSpecks, "Watermelons are both a fruit and a vegetable — related to cucumbers!")
            };
            return theme;
        }

        private static MergeTierData Tier(int index, string name, float radius, int score, string primaryHex, string accentHex, DecorationType deco, string fact)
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
                funFact = fact
            };
        }
    }
}
