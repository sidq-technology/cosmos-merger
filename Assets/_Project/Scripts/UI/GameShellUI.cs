using System.Collections;
using System.Collections.Generic;
using CosmosMerge.Audio;
using CosmosMerge.Core;
using CosmosMerge.Gameplay;
using CosmosMerge.Monetization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CosmosMerge.UI
{
    /// <summary>
    /// Portrait 1080x1920 uGUI shell: Full-Screen Welcome Home Dashboard, Level Map & Cosmic Atlas,
    /// Neon In-Game HUD (4-Slot Power-Up Dock + Glowing Queue/Evolution Strip), Level Complete,
    /// Pause/Audio+Haptics, Game Over/Revive, and Monthly VIP Pass modal.
    /// </summary>
    public class GameShellUI : MonoBehaviour
    {
        private Canvas _canvas;
        private CanvasGroup _fadeGroup;
        private RectTransform _titlePanel;
        private RectTransform _hudPanel;
        private RectTransform _pausePanel;
        private RectTransform _endedPanel;
        private RectTransform _levelWinPanel;
        private RectTransform _vipPanel;
        private RectTransform _toastPanel;
        private RectTransform _fingerGuideRoot;
        private RectTransform _fingerPointer;

        private AtlasAndMapModals _modals;

        // Home dashboard refs
        private TextMeshProUGUI _homeTitlePrompt;
        private TextMeshProUGUI _homeCoinsText;
        private TextMeshProUGUI _homePlayBtnLabel;
        private TextMeshProUGUI _homeLevelObjectiveText;
        private TextMeshProUGUI _dailyBtnLabel;
        private UnityEngine.UI.Button _dailyBtn;
        private readonly List<RectTransform> _floatingOrbs = new List<RectTransform>();
        private readonly List<Vector2> _floatingBasePos = new List<Vector2>();

        // HUD refs
        private TextMeshProUGUI _hudPrimaryLabel;
        private TextMeshProUGUI _hudPrimaryValue;
        private TextMeshProUGUI _hudGoalLabel;
        private TextMeshProUGUI _hudGoalValue;
        private TextMeshProUGUI _hudCoinsText;
        private TextMeshProUGUI _hudDropsText;
        private TextMeshProUGUI _hudTimerText;
        private UnityEngine.UI.Image _hudGoalIcon;
        private UnityEngine.UI.Image _hudBannerGoalIcon;
        private TextMeshProUGUI _hudBannerGoalText;
        private readonly UnityEngine.UI.Image[] _queueImages = new UnityEngine.UI.Image[3];
        private readonly TextMeshProUGUI[] _powerCostLabels = new TextMeshProUGUI[4];
        private RectTransform _evolutionRow;
        private TextMeshProUGUI _bottomThemeLabel;

        // Discovery Toast
        private TextMeshProUGUI _toastTitleText;
        private TextMeshProUGUI _toastFactText;
        private UnityEngine.UI.Image _toastIconImg;

        // Ended Modal
        private TextMeshProUGUI _endedHeadingText;
        private TextMeshProUGUI _endedScoreText;
        private TextMeshProUGUI _endedBestText;
        private TextMeshProUGUI _endedNewBestBadge;
        private UnityEngine.UI.Button _reviveButton;
        private TextMeshProUGUI _reviveBtnLabel;

        // Level Win Modal
        private TextMeshProUGUI _winBannerText;
        private TextMeshProUGUI _winTitleText;
        private TextMeshProUGUI _winRewardText;
        private TextMeshProUGUI _winFactText;
        private TextMeshProUGUI _winNextBtnLabel;
        private readonly UnityEngine.UI.Image[] _winStarImages = new UnityEngine.UI.Image[3];

        // VIP & Settings
        private TextMeshProUGUI _vipStatusText;
        private TextMeshProUGUI _vipPriceBtnLabel;
        private UnityEngine.UI.Slider _musicSlider;
        private UnityEngine.UI.Slider _sfxSlider;
        private TextMeshProUGUI _musicMuteBtnLabel;
        private TextMeshProUGUI _hapticsBtnLabel;

        private Coroutine _toastRoutine;
        private Coroutine _scoreAnimRoutine;
        private int _displayedScore;

        private void Awake()
        {
            EnsureEventSystem();
            BuildCanvasHierarchy();
        }

        private void Start()
        {
            BindEvents();
            if (GameManager.Instance != null)
            {
                HandleThemeChanged(GameManager.Instance.ActiveTheme);
                HandleStateChanged(GameManager.Instance.State);
                HandleScoreChanged(GameManager.Instance.Score, GameManager.Instance.BestScore, false);
                HandleQueueChanged();
                HandleLevelProgressChanged();
            }
            RefreshStaticLabels();
            StartCoroutine(AnimateHomeShowcaseRoutine());
        }

        private void OnDestroy()
        {
            UnbindEvents();
        }

        private void Update()
        {
            // Support Android hardware / gesture Back button cleanly
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (_modals != null && _modals.IsAnyOpen)
                {
                    _modals.CloseAll();
                    return;
                }
                if (_vipPanel != null && _vipPanel.gameObject.activeSelf)
                {
                    AudioManager.Instance?.PlayUiClick();
                    _vipPanel.gameObject.SetActive(false);
                    return;
                }
                if (_pausePanel != null && _pausePanel.gameObject.activeSelf)
                {
                    _pausePanel.gameObject.SetActive(false);
                    if (GameManager.Instance != null && GameManager.Instance.State == GameState.Paused)
                        GameManager.Instance.ResumeRun();
                    return;
                }
                if (GameManager.Instance != null && GameManager.Instance.State == GameState.Playing)
                {
                    GameManager.Instance.PauseRun();
                }
            }
        }

        private void BindEvents()
        {
            if (GameManager.Instance != null)
            {
                UnbindEvents();
                GameManager.Instance.OnStateChanged += HandleStateChanged;
                GameManager.Instance.OnScoreChanged += HandleScoreChanged;
                GameManager.Instance.OnNextTierChanged += HandleNextTierChanged;
                GameManager.Instance.OnQueueChanged += HandleQueueChanged;
                GameManager.Instance.OnTierDiscovered += HandleTierDiscovered;
                GameManager.Instance.OnThemeChanged += HandleThemeChanged;
                GameManager.Instance.OnLevelProgressChanged += HandleLevelProgressChanged;
                GameManager.Instance.OnTimerChanged += HandleTimerChanged;
                GameManager.Instance.OnFirstDropCompleted += HandleFirstDropCompleted;
            }
            if (SaveService.Instance != null)
                SaveService.Instance.OnDataChanged += RefreshStaticLabels;
            if (AchievementsAndLeaderboardService.Instance != null)
                AchievementsAndLeaderboardService.Instance.OnAchievementUnlocked += HandleAchievementUnlocked;
        }

        private void UnbindEvents()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
                GameManager.Instance.OnScoreChanged -= HandleScoreChanged;
                GameManager.Instance.OnNextTierChanged -= HandleNextTierChanged;
                GameManager.Instance.OnQueueChanged -= HandleQueueChanged;
                GameManager.Instance.OnTierDiscovered -= HandleTierDiscovered;
                GameManager.Instance.OnThemeChanged -= HandleThemeChanged;
                GameManager.Instance.OnLevelProgressChanged -= HandleLevelProgressChanged;
                GameManager.Instance.OnTimerChanged -= HandleTimerChanged;
                GameManager.Instance.OnFirstDropCompleted -= HandleFirstDropCompleted;
            }
            if (SaveService.Instance != null)
                SaveService.Instance.OnDataChanged -= RefreshStaticLabels;
            if (AchievementsAndLeaderboardService.Instance != null)
                AchievementsAndLeaderboardService.Instance.OnAchievementUnlocked -= HandleAchievementUnlocked;
        }

        private void EnsureEventSystem()
        {
            var es = FindAnyObjectByType<EventSystem>();
            if (es == null)
            {
                var go = new GameObject("EventSystem");
                es = go.AddComponent<EventSystem>();
                go.AddComponent<InputSystemUIInputModule>();
            }
            else if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                var legacy = es.GetComponent<StandaloneInputModule>();
                if (legacy != null) Destroy(legacy);
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private void BuildCanvasHierarchy()
        {
            var canvasGo = new GameObject("GameShellCanvas");
            canvasGo.transform.SetParent(transform, false);

            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = Camera.main;
            _canvas.planeDistance = 5f;
            _canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            var root = canvasGo.GetComponent<RectTransform>();
            _titlePanel = BuildTitlePanel(root);
            _hudPanel = BuildHudPanel(root);
            _toastPanel = BuildToastPanel(root);
            _pausePanel = BuildPausePanel(root);
            _endedPanel = BuildEndedPanel(root);
            _levelWinPanel = BuildLevelCompletePanel(root);
            _vipPanel = BuildVipPanel(root);
            _modals = new AtlasAndMapModals(
                root,
                levelNum => StartCoroutine(TransitionAndRun(() => GameManager.Instance?.StartLevel(levelNum))),
                themeId => StartCoroutine(TransitionAndRun(() => GameManager.Instance?.StartEndless(themeId))),
                OpenVipModal);
            _fadeGroup = BuildFadeOverlay(root);
        }

        private RectTransform BuildTitlePanel(RectTransform root)
        {
            var panel = UiKit.CreatePanel(root, "TitlePanel", Vector2.zero, Vector2.one, Palette.SpaceVioletDeep);

            // Full-screen cosmic nebula art backdrop
            var bgImg = UiKit.CreateEmptyRect(panel, "SpaceHeroBackdrop", Vector2.zero, Vector2.one)
                .gameObject.AddComponent<UnityEngine.UI.Image>();
            bgImg.sprite = Resources.Load<Sprite>("Cosmic/SpaceBackdrop");
            bgImg.color = bgImg.sprite != null ? new Color(1f, 1f, 1f, 0.92f) : Palette.SpaceVioletDeep;
            bgImg.preserveAspect = false;
            bgImg.raycastTarget = false;

            // Subtle floating ambient planets tucked cleanly in open corners
            var planets = GameManager.CreatePlanetsThemeRuntime();
            int[] floatTiers = { 1, 3, 5, 8 };
            Vector2[] floatCoords = { new Vector2(-430f, 690f), new Vector2(430f, 680f), new Vector2(-435f, -790f), new Vector2(420f, -770f) };
            float[] floatSizes = { 110f, 120f, 125f, 155f };
            for (int i = 0; i < floatTiers.Length; i++)
            {
                var t = planets.GetTier(floatTiers[i]);
                var orb = UiKit.CreateIconImage(panel, $"HomeFloat_{t.displayName}", SpriteFactory.GetTierSprite("planets", t),
                    floatCoords[i], new Vector2(floatSizes[i], floatSizes[i]), new Color(1f, 1f, 1f, 0.45f));
                _floatingOrbs.Add(orb.rectTransform);
                _floatingBasePos.Add(floatCoords[i]);
            }

            // Top Home Utility Bar (Coins, Daily Bonus, VIP, Audio)
            var topUtility = UiKit.CreateNeonBorderPanel(panel, "HomeTopBar", new Vector2(0.5f, 1f),
                new Vector2(980f, 118f), Palette.UiPanel, Palette.UiBorder, 28);
            topUtility.anchoredPosition = new Vector2(0f, -86f);

            _homeCoinsText = UiKit.CreateTmp(topUtility, "HomeCoins", "150 COINS", 28f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(-335f, 0f), new Vector2(240f, 50f));

            _dailyBtn = UiKit.CreateActionButton(topUtility, "DailyBonusBtn", "DAILY +100", Palette.SuccessMint, Palette.SpaceDeep,
                new Vector2(-70f, 0f), new Vector2(230f, 68f), OnClaimDailyPressed, 23f);
            _dailyBtnLabel = _dailyBtn.GetComponentInChildren<TextMeshProUGUI>();

            UiKit.CreateActionButton(topUtility, "HomeVipBtn", "VIP", Palette.VipPurple, Palette.UiTextPrimary,
                new Vector2(145f, 0f), new Vector2(150f, 68f), OpenVipModal, 24f);

            UiKit.CreateActionButton(topUtility, "HomeSettingsBtn", "AUDIO", Palette.UiPanelElevated, Palette.UiTextPrimary,
                new Vector2(350f, 0f), new Vector2(190f, 68f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    _pausePanel.gameObject.SetActive(true);
                }, 23f);

            // Welcome Title & Tagline
            UiKit.CreateTmp(panel, "WelcomeKicker", "WELCOME EXPLORER", 26f, FontStyles.Bold, Palette.NeonCyan,
                new Vector2(0f, 625f), new Vector2(820f, 40f));
            UiKit.CreateTmp(panel, "TitleHeading", "COSMOS MERGE", 84f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(0f, 540f), new Vector2(920f, 110f));
            _homeTitlePrompt = UiKit.CreateTmp(panel, "TitleSubtitle", "Drop it, merge it, keep it rolling!",
                32f, FontStyles.Bold, Palette.AccentGold, new Vector2(0f, 455f), new Vector2(860f, 52f));

            // "How To Merge" Visual Chain Card (helps players understand immediately)
            var guideCard = UiKit.CreateNeonBorderPanel(panel, "HowToMergeCard", new Vector2(0.5f, 0.5f),
                new Vector2(940f, 250f), Palette.UiPanel, Palette.NeonCyan, 28);
            guideCard.anchoredPosition = new Vector2(0f, 245f);

            UiKit.CreateTmp(guideCard, "GuideTitle", "HOW TO PLAY: MERGE TWO SAME WORLDS TO EVOLVE!",
                23f, FontStyles.Bold, Palette.NeonCyan, new Vector2(0f, 82f), new Vector2(880f, 38f));

            int[] sampleTiers = { 0, 1, 3, 8, 10 };
            float[] xs = { -350f, -175f, 0f, 175f, 350f };
            for (int i = 0; i < sampleTiers.Length; i++)
            {
                var tier = planets.GetTier(sampleTiers[i]);
                UiKit.CreateIconImage(guideCard, $"GuideIcon_{i}", SpriteFactory.GetTierSprite("planets", tier),
                    new Vector2(xs[i], -2f), new Vector2(94f, 94f));
                UiKit.CreateTmp(guideCard, $"GuideLbl_{i}", tier.displayName, 19f, FontStyles.Bold, Palette.UiTextPrimary,
                    new Vector2(xs[i], -78f), new Vector2(130f, 30f));

                if (i < sampleTiers.Length - 1)
                {
                    UiKit.CreateTmp(guideCard, $"Arrow_{i}", ">", 30f, FontStyles.Bold, Palette.AccentGold,
                        new Vector2((xs[i] + xs[i + 1]) * 0.5f, -2f), new Vector2(40f, 40f));
                }
            }
            Destroy(planets);

            // Main Hero Adventure Card + PLAY CTA
            var heroCard = UiKit.CreateNeonBorderPanel(panel, "HeroPlayCard", new Vector2(0.5f, 0.5f),
                new Vector2(940f, 450f), Palette.UiPanel, Palette.NeonMagenta, 32);
            heroCard.anchoredPosition = new Vector2(0f, -145f);

            UiKit.CreateTmp(heroCard, "AdventureBadge", "CAMPAIGN ADVENTURE (30 LEVELS)", 24f, FontStyles.Bold, Palette.NeonMagenta,
                new Vector2(0f, 170f), new Vector2(800f, 38f));

            _homeLevelObjectiveText = UiKit.CreateTmp(heroCard, "HomeGoal", "LEVEL 1: FIRST ORBIT  •  Target: Mars",
                30f, FontStyles.Bold, Palette.UiTextPrimary, new Vector2(0f, 115f), new Vector2(860f, 48f));

            var playBtn = UiKit.CreateActionButton(heroCard, "PlayButton", "PLAY LEVEL 1", Palette.SuccessMint, Palette.SpaceDeep,
                new Vector2(0f, 0f), new Vector2(680f, 128f), () =>
                {
                    int lvl = SaveService.Instance != null ? SaveService.Instance.Data.highestUnlockedLevel : 1;
                    StartCoroutine(TransitionAndRun(() => GameManager.Instance?.StartLevel(lvl)));
                }, 40f);
            _homePlayBtnLabel = playBtn.GetComponentInChildren<TextMeshProUGUI>();

            UiKit.CreateActionButton(heroCard, "EndlessModeBtn", "PLAY ENDLESS MODE", Palette.JarTrim, Palette.UiTextPrimary,
                new Vector2(0f, -142f), new Vector2(680f, 96f), () =>
                {
                    StartCoroutine(TransitionAndRun(() => GameManager.Instance?.StartEndless()));
                }, 30f);

            // Bottom Navigation Row (Level Map, Cosmic Atlas, Trophies & Ranks, VIP Pass)
            UiKit.CreateActionButton(panel, "OpenMapBtn", "LEVELS\n1 - 30", Palette.UiPanelElevated, Palette.NeonCyan,
                new Vector2(-366f, -520f), new Vector2(226f, 130f), () => _modals?.OpenLevelMap(), 23f);

            UiKit.CreateActionButton(panel, "OpenAtlasBtn", "COSMIC\nATLAS", Palette.UiPanelElevated, Palette.AccentGold,
                new Vector2(-122f, -520f), new Vector2(226f, 130f), () => _modals?.OpenCosmicAtlas(), 23f);

            UiKit.CreateActionButton(panel, "OpenRanksBtn", "TROPHIES\n& RANKS", Palette.UiPanelElevated, Palette.SuccessMint,
                new Vector2(122f, -520f), new Vector2(226f, 130f), () => _modals?.OpenHallOfFame(), 23f);

            UiKit.CreateActionButton(panel, "OpenVipMainBtn", "VIP PASS\nNO ADS", Palette.VipPurple, Palette.UiTextPrimary,
                new Vector2(366f, -520f), new Vector2(226f, 130f), OpenVipModal, 23f);

            UiKit.CreateTmp(panel, "FooterNote", "All Ages Family Arcade  •  Play Offline Anywhere", 23f, FontStyles.Normal, Palette.UiTextMuted,
                new Vector2(0f, -660f), new Vector2(820f, 40f));

            return panel;
        }

        private RectTransform BuildHudPanel(RectTransform root)
        {
            var panel = UiKit.CreateEmptyRect(root, "HudPanel", Vector2.zero, Vector2.one);

            // 1. Stylized Header Bar: Level Crest + BIG Points Card + Timer/Coins + Pause
            var topBar = UiKit.CreateNeonBorderPanel(panel, "TopStatusStrip", new Vector2(0.5f, 1f),
                new Vector2(1020f, 106f), Palette.SpaceVioletDeep, Palette.UiBorder, 24);
            topBar.anchoredPosition = new Vector2(0f, -22f);

            // Left: Stylized Level Crest
            var lvlCrest = UiKit.CreateNeonBorderPanel(topBar, "LevelCrest", new Vector2(0.5f, 0.5f),
                new Vector2(204f, 84f), Palette.UiPanelElevated, Palette.NeonCyan, 20);
            lvlCrest.anchoredPosition = new Vector2(-390f, 0f);
            _hudPrimaryLabel = UiKit.CreateTmp(lvlCrest, "LevelCaption", "LVL 1", 28f, FontStyles.Bold, Palette.NeonCyan,
                new Vector2(0f, 16f), new Vector2(180f, 34f));
            _hudDropsText = UiKit.CreateTmp(lvlCrest, "HudDrops", "FREE DROPS", 17f, FontStyles.Bold, Palette.UiTextMuted,
                new Vector2(0f, -18f), new Vector2(180f, 24f));

            // Center-Left: BIG Hero Points Counter
            var scoreCrest = UiKit.CreateNeonBorderPanel(topBar, "PointsCrest", new Vector2(0.5f, 0.5f),
                new Vector2(292f, 88f), Palette.UiPanel, Palette.AccentGold, 22);
            scoreCrest.anchoredPosition = new Vector2(-126f, 0f);
            _hudGoalLabel = UiKit.CreateTmp(scoreCrest, "PointsCaption", "POINTS", 17f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(-46f, 24f), new Vector2(170f, 22f));
            _hudPrimaryValue = UiKit.CreateTmp(scoreCrest, "ScoreValue", "0", 46f, FontStyles.Bold, Color.white,
                new Vector2(-46f, -12f), new Vector2(180f, 52f));
            _hudGoalIcon = UiKit.CreateIconImage(scoreCrest, "GoalIcon", SpriteFactory.GetStarSprite(), new Vector2(92f, 12f), new Vector2(40f, 40f));
            _hudGoalValue = UiKit.CreateTmp(scoreCrest, "GoalVal", "BEST 0", 16f, FontStyles.Bold, Palette.SuccessMint,
                new Vector2(88f, -23f), new Vector2(98f, 22f));

            // Center-Right: Level Timer Pill & Coins
            var timerPill = UiKit.CreateNeonBorderPanel(topBar, "TimerPill", new Vector2(0.5f, 0.5f),
                new Vector2(220f, 84f), Palette.UiPanelElevated, Palette.NeonMagenta, 20);
            timerPill.anchoredPosition = new Vector2(146f, 0f);
            _hudTimerText = UiKit.CreateTmp(timerPill, "HudTimer", "RELAXED", 28f, FontStyles.Bold, Palette.NeonCyan,
                new Vector2(0f, 15f), new Vector2(200f, 34f));
            _hudCoinsText = UiKit.CreateTmp(timerPill, "HudCoins", "150 COINS", 20f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, -18f), new Vector2(200f, 26f));

            UiKit.CreateActionButton(topBar, "PauseButton", "II", Palette.UiPanelElevated, Palette.UiTextPrimary,
                new Vector2(436f, 0f), new Vector2(84f, 80f), () => GameManager.Instance?.PauseRun(), 30f);

            // 2. Top 4 Distinct Stylized Cosmic Power-Up Cards
            var powerDock = UiKit.CreateEmptyRect(panel, "PowerUpDock", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            powerDock.pivot = new Vector2(0.5f, 1f);
            powerDock.sizeDelta = new Vector2(1020f, 102f);
            powerDock.anchoredPosition = new Vector2(0f, -140f);

            var powerConfigs = new (PowerUpKind kind, string name, string resPath, Color fill, Color border, float yLift)[]
            {
                (PowerUpKind.BlackHoleClear, "CLEAR", "Cosmic/Power_BlackHole", Palette.Hex("#1A1846"), Palette.NeonCyan, 0f),
                (PowerUpKind.MeteorStrike, "METEOR", "Cosmic/Power_Meteor", Palette.Hex("#3D1A12"), Palette.WarnAmber, 4f),
                (PowerUpKind.GravityShake, "SHAKE", "Cosmic/Power_Shake", Palette.Hex("#0F2D3D"), Palette.Hex("#22D3EE"), 0f),
                (PowerUpKind.CosmicUpgrade, "UPGRADE", "Cosmic/Power_Upgrade", Palette.Hex("#36154D"), Palette.NeonMagenta, 4f)
            };

            float[] slotX = { -372f, -124f, 124f, 372f };
            for (int i = 0; i < 4; i++)
            {
                var cfg = powerConfigs[i];
                var slot = UiKit.CreateNeonBorderPanel(powerDock, $"PowerSlot_{i}", new Vector2(0.5f, 0.5f),
                    new Vector2(236f, 94f), cfg.fill, cfg.border, 22);
                slot.anchoredPosition = new Vector2(slotX[i], cfg.yLift);

                var btn = slot.gameObject.AddComponent<UnityEngine.UI.Button>();
                btn.targetGraphic = slot.GetComponent<UnityEngine.UI.Image>();
                int captured = i;
                btn.onClick.AddListener(() => OnPowerSlotPressed(powerConfigs[captured].kind));

                var sp = Resources.Load<Sprite>(cfg.resPath) ?? SpriteFactory.GetGlowingRingSprite(cfg.border);
                UiKit.CreateIconImage(slot, "PowerAura", SpriteFactory.GetSoftGlowSprite(), new Vector2(-68f, 2f), new Vector2(76f, 76f),
                    new Color(cfg.border.r, cfg.border.g, cfg.border.b, 0.35f));
                UiKit.CreateIconImage(slot, "PowerIcon", sp, new Vector2(-68f, 2f), new Vector2(62f, 62f));
                UiKit.CreateTmp(slot, "PowerTitle", cfg.name, 20f, FontStyles.Bold, Palette.UiTextPrimary,
                    new Vector2(36f, 18f), new Vector2(130f, 28f));

                var badge = UiKit.CreateRoundedPanel(slot, "CostBadge", new Vector2(0.5f, 0.5f), new Vector2(96f, 32f), cfg.border, 14);
                badge.anchoredPosition = new Vector2(38f, -18f);
                badge.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
                _powerCostLabels[i] = UiKit.CreateTmp(badge, "PowerCost", "100", 20f, FontStyles.Bold, Palette.SpaceDeep,
                    Vector2.zero, new Vector2(90f, 28f));
            }

            // 3. Dedicated ENLARGED Queue + Goal Strip below Power-Up Cards (highly visible for kids!)
            var queueBar = UiKit.CreateNeonBorderPanel(panel, "QueueAndGoalStrip", new Vector2(0.5f, 1f),
                new Vector2(1020f, 92f), Palette.UiPanel, Palette.UiBorder, 24);
            queueBar.anchoredPosition = new Vector2(0f, -252f);

            UiKit.CreateTmp(queueBar, "NextHeader", "NEXT", 19f, FontStyles.Bold, Palette.NeonCyan,
                new Vector2(-445f, 0f), new Vector2(85f, 34f));

            float[] qX = { -355f, -240f, -140f };
            float[] qSize = { 76f, 60f, 50f };
            for (int i = 0; i < 3; i++)
            {
                if (i == 0)
                {
                    UiKit.CreateIconImage(queueBar, "ActiveCyanRing", SpriteFactory.GetGlowingRingSprite(Palette.NeonCyan),
                        new Vector2(qX[i], 0f), new Vector2(88f, 88f));
                }
                _queueImages[i] = UiKit.CreateIconImage(queueBar, $"QueueOrb_{i}", null,
                    new Vector2(qX[i], 0f), new Vector2(qSize[i], qSize[i]));

                if (i < 2)
                    UiKit.CreateTmp(queueBar, $"QArrow_{i}", ">", 24f, FontStyles.Bold, Palette.AccentGold,
                        new Vector2((qX[i] + qX[i + 1]) * 0.5f, 0f), new Vector2(28f, 32f));
            }

            // Right Side: Goal Banner inside Queue Strip
            _hudBannerGoalIcon = UiKit.CreateIconImage(queueBar, "BannerGoalIcon", SpriteFactory.GetStarSprite(),
                new Vector2(36f, 0f), new Vector2(68f, 68f));
            _hudBannerGoalText = UiKit.CreateTmp(queueBar, "BannerGoalTxt", "TARGET: MARS (0/1)", 24f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(275f, 0f), new Vector2(380f, 64f), TextAlignmentOptions.Left);
            _hudBannerGoalText.textWrappingMode = TextWrappingModes.Normal;

            // 4. Bottom Enlarged Evolution Showcase Bar (below the Neon Jar!)
            var evoBar = UiKit.CreateNeonBorderPanel(panel, "BottomEvolutionBar", new Vector2(0.5f, 0f),
                new Vector2(1020f, 84f), Palette.SpaceVioletDeep, Palette.UiBorder, 24);
            evoBar.anchoredPosition = new Vector2(0f, 128f);

            _evolutionRow = UiKit.CreateEmptyRect(evoBar, "EvolutionRow", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _evolutionRow.sizeDelta = new Vector2(970f, 72f);
            _evolutionRow.anchoredPosition = Vector2.zero;
            var hlg = _evolutionRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 12f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            // 5. Bottom Corner Action Row (Quick VIP/Theme Left + Prominent Settings Gear Right!)
            var themeBtn = UiKit.CreateActionButton(panel, "BottomVipThemeBtn", "THEME: SOLAR SYSTEM  •  GO VIP",
                Palette.VipPurple, Palette.UiTextPrimary, new Vector2(-150f, 36f), new Vector2(680f, 76f), OpenVipModal, 24f);
            var themeRt = themeBtn.GetComponent<RectTransform>();
            themeRt.anchorMin = new Vector2(0.5f, 0f);
            themeRt.anchorMax = new Vector2(0.5f, 0f);
            themeRt.pivot = new Vector2(0.5f, 0f);
            themeRt.anchoredPosition = new Vector2(-150f, 36f);
            _bottomThemeLabel = themeBtn.GetComponentInChildren<TextMeshProUGUI>();

            var gearPanel = UiKit.CreateNeonBorderPanel(panel, "BottomSettingsBtn", new Vector2(0.5f, 0f),
                new Vector2(290f, 76f), Palette.UiPanelElevated, Palette.NeonCyan, 24);
            gearPanel.anchoredPosition = new Vector2(365f, 36f);
            var gearBtn = gearPanel.gameObject.AddComponent<UnityEngine.UI.Button>();
            gearBtn.targetGraphic = gearPanel.GetComponent<UnityEngine.UI.Image>();
            gearBtn.onClick.AddListener(() => GameManager.Instance?.PauseRun());
            UiKit.CreateIconImage(gearPanel, "GearIcon", SpriteFactory.GetGearIconSprite(), new Vector2(-78f, 0f), new Vector2(46f, 46f), Palette.NeonCyan);
            UiKit.CreateTmp(gearPanel, "SettingsLbl", "SETTINGS", 24f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(26f, 0f), new Vector2(170f, 40f));

            // 6. First-Drop Finger Tutorial Hint Overlay (non-blocking)
            _fingerGuideRoot = UiKit.CreateEmptyRect(panel, "FingerTutorialHint", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _fingerGuideRoot.sizeDelta = new Vector2(540f, 160f);
            _fingerGuideRoot.anchoredPosition = new Vector2(0f, 40f);
            var hintPill = UiKit.CreateNeonBorderPanel(_fingerGuideRoot, "HintBg", new Vector2(0.5f, 0.5f),
                new Vector2(480f, 64f), Palette.UiPanelElevated, Palette.NeonCyan, 20);
            hintPill.anchoredPosition = new Vector2(0f, -45f);
            hintPill.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            UiKit.CreateTmp(hintPill, "HintTxt", "DRAG & RELEASE TO DROP!", 22f, FontStyles.Bold, Palette.UiTextPrimary,
                Vector2.zero, new Vector2(450f, 44f));

            var fingerImg = UiKit.CreateIconImage(_fingerGuideRoot, "FingerRing", SpriteFactory.GetGlowingRingSprite(Palette.AccentGold),
                new Vector2(0f, 22f), new Vector2(64f, 64f));
            _fingerPointer = fingerImg.rectTransform;
            _fingerGuideRoot.gameObject.SetActive(false);

            return panel;
        }

        private RectTransform BuildToastPanel(RectTransform root)
        {
            var toast = UiKit.CreateNeonBorderPanel(root, "DiscoveryToast", new Vector2(0.5f, 1f),
                new Vector2(940f, 128f), Palette.UiPanelElevated, Palette.AccentGold, 24);
            toast.anchoredPosition = new Vector2(0f, -380f);

            _toastIconImg = UiKit.CreateIconImage(toast, "ToastIcon", null, new Vector2(-385f, 0f), new Vector2(88f, 88f));
            _toastTitleText = UiKit.CreateTmp(toast, "ToastTitle", "DISCOVERED: EARTH", 27f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(48f, 28f), new Vector2(740f, 38f), TextAlignmentOptions.Left);
            _toastFactText = UiKit.CreateTmp(toast, "ToastFact", "Fact text", 21f, FontStyles.Normal, Palette.UiTextPrimary,
                new Vector2(48f, -22f), new Vector2(740f, 64f), TextAlignmentOptions.Left);
            _toastFactText.textWrappingMode = TextWrappingModes.Normal;

            toast.gameObject.SetActive(false);
            return toast;
        }

        private RectTransform BuildPausePanel(RectTransform root)
        {
            var panel = UiKit.CreatePanel(root, "PauseModal", Vector2.zero, Vector2.one, Palette.ScrimDark);
            var card = UiKit.CreateNeonBorderPanel(panel, "PauseCard", new Vector2(0.5f, 0.5f),
                new Vector2(880f, 1140f), Palette.SpaceVioletDeep, Palette.NeonCyan, 32);

            UiKit.CreateTmp(card, "PauseHeading", "SETTINGS & OPTIONS", 44f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(0f, 480f), new Vector2(760f, 64f));

            // Music toggle + volume slider
            var musicBtn = UiKit.CreateActionButton(card, "MusicToggleBtn", "BGM: ON", Palette.SuccessMint, Palette.SpaceDeep,
                new Vector2(-235f, 365f), new Vector2(230f, 64f), () =>
                {
                    AudioManager.Instance?.ToggleMusicMuted();
                    AudioManager.Instance?.PlayUiClick();
                    RefreshStaticLabels();
                }, 24f);
            _musicMuteBtnLabel = musicBtn.GetComponentInChildren<TextMeshProUGUI>();
            _musicSlider = UiKit.CreateSlider(card, "MusicSlider", new Vector2(145f, 365f), new Vector2(400f, 28f),
                v => AudioManager.Instance?.SetMusicVolume(v));

            UiKit.CreateTmp(card, "SfxLabel", "SFX VOLUME", 24f, FontStyles.Bold, Palette.UiTextMuted,
                new Vector2(-235f, 270f), new Vector2(230f, 40f));
            _sfxSlider = UiKit.CreateSlider(card, "SfxSlider", new Vector2(145f, 270f), new Vector2(400f, 28f),
                v => AudioManager.Instance?.SetSfxVolume(v));

            var hapBtn = UiKit.CreateActionButton(card, "HapticsToggleBtn", "VIBRATION / HAPTICS: ON",
                Palette.UiPanelElevated, Palette.NeonCyan, new Vector2(0f, 165f), new Vector2(680f, 74f), () =>
                {
                    if (AudioManager.Instance == null) return;
                    AudioManager.Instance.SetHapticsEnabled(!AudioManager.Instance.HapticsEnabled);
                    AudioManager.Instance.PlayUiClick();
                    RefreshStaticLabels();
                }, 25f);
            _hapticsBtnLabel = hapBtn.GetComponentInChildren<TextMeshProUGUI>();

            // Quick Theme Switcher right inside Settings!
            UiKit.CreateTmp(card, "ThemePickLabel", "SWITCH THEME WORLD", 22f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 82f), new Vector2(680f, 34f));
            UiKit.CreateActionButton(card, "SwitchPlanetsBtn", "PLANETS", Palette.JarTrim, Palette.UiTextPrimary,
                new Vector2(-230f, 20f), new Vector2(210f, 70f), () => SwitchThemeFromSettings("planets"), 22f);
            UiKit.CreateActionButton(card, "SwitchFruitsBtn", "FRUITS", Palette.VipPurple, Palette.UiTextPrimary,
                new Vector2(0f, 20f), new Vector2(210f, 70f), () => SwitchThemeFromSettings("fruits"), 22f);
            UiKit.CreateActionButton(card, "SwitchOceanBtn", "OCEAN", Palette.NeonCyan, Palette.SpaceDeep,
                new Vector2(230f, 20f), new Vector2(210f, 70f), () => SwitchThemeFromSettings("ocean"), 22f);

            // Premium VIP Option right inside Settings!
            UiKit.CreateActionButton(card, "SettingsVipBtn", "GO PREMIUM VIP  (NO ADS + ALL WORLDS)",
                Palette.VipPurple, Palette.AccentGold, new Vector2(0f, -95f), new Vector2(720f, 84f), () =>
                {
                    _pausePanel.gameObject.SetActive(false);
                    OpenVipModal();
                }, 24f);

            UiKit.CreateActionButton(card, "ResumeButton", "CONTINUE", Palette.SuccessMint, Palette.SpaceDeep,
                new Vector2(0f, -225f), new Vector2(560f, 96f), () =>
                {
                    _pausePanel.gameObject.SetActive(false);
                    if (GameManager.Instance != null && GameManager.Instance.State == GameState.Paused)
                        GameManager.Instance.ResumeRun();
                }, 34f);

            UiKit.CreateActionButton(card, "PauseRestartButton", "RESTART", Palette.JarTrim, Palette.UiTextPrimary,
                new Vector2(-150f, -355f), new Vector2(265f, 84f), () =>
                {
                    _pausePanel.gameObject.SetActive(false);
                    GameManager.Instance?.RestartRun();
                }, 26f);

            UiKit.CreateActionButton(card, "PauseHomeButton", "HOME", Palette.UiPanelElevated, Palette.UiTextPrimary,
                new Vector2(150f, -355f), new Vector2(265f, 84f), () =>
                {
                    _pausePanel.gameObject.SetActive(false);
                    GameManager.Instance?.ReturnToTitle();
                }, 26f);

            panel.gameObject.SetActive(false);
            return panel;
        }

        private void SwitchThemeFromSettings(string themeId)
        {
            AudioManager.Instance?.PlayUiClick();
            var save = SaveService.Instance;
            if (save != null && !save.IsThemeUnlocked(themeId))
            {
                var coord = MonetizationCoordinator.Instance;
                if (coord != null && coord.AdProvider != null && coord.AdProvider.IsRewardedReady)
                {
                    coord.RequestRewarded($"unlock_{themeId}", granted =>
                    {
                        if (granted)
                        {
                            save.UnlockTheme(themeId);
                            _pausePanel.gameObject.SetActive(false);
                            GameManager.Instance?.StartEndless(themeId);
                        }
                    });
                    return;
                }
                _pausePanel.gameObject.SetActive(false);
                OpenVipModal();
                return;
            }

            _pausePanel.gameObject.SetActive(false);
            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Title)
                GameManager.Instance.StartEndless(themeId);
            else
                GameManager.Instance?.SelectTheme(themeId);
        }

        private RectTransform BuildEndedPanel(RectTransform root)
        {
            var panel = UiKit.CreatePanel(root, "GameOverModal", Vector2.zero, Vector2.one, Palette.ScrimDark);
            var card = UiKit.CreateNeonBorderPanel(panel, "EndedCard", new Vector2(0.5f, 0.5f),
                new Vector2(840f, 880f), Palette.SpaceVioletDeep, Palette.DangerRed, 32);

            _endedHeadingText = UiKit.CreateTmp(card, "EndedHeading", "JAR FULL!", 54f, FontStyles.Bold, Palette.DangerRed,
                new Vector2(0f, 330f), new Vector2(720f, 74f));

            _endedNewBestBadge = UiKit.CreateTmp(card, "NewBestBadge", "NEW HIGH SCORE!", 28f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 250f), new Vector2(540f, 42f));

            _endedScoreText = UiKit.CreateTmp(card, "EndedScore", "SCORE: 0", 44f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(0f, 165f), new Vector2(680f, 60f));
            _endedBestText = UiKit.CreateTmp(card, "EndedBest", "BEST: 0", 32f, FontStyles.Bold, Palette.UiTextMuted,
                new Vector2(0f, 100f), new Vector2(680f, 48f));

            _reviveButton = UiKit.CreateActionButton(card, "ReviveButton", "REVIVE (WATCH AD)", Palette.AccentGold, Palette.SpaceDeep,
                new Vector2(0f, -35f), new Vector2(560f, 112f), OnRevivePressed, 32f);
            _reviveBtnLabel = _reviveButton.GetComponentInChildren<TextMeshProUGUI>();

            UiKit.CreateActionButton(card, "PlayAgainButton", "PLAY AGAIN", Palette.SuccessMint, Palette.SpaceDeep,
                new Vector2(0f, -175f), new Vector2(560f, 104f), () =>
                {
                    StartCoroutine(TransitionAndRun(() => GameManager.Instance?.RestartRun()));
                }, 32f);

            UiKit.CreateActionButton(card, "EndedHomeButton", "HOME SCREEN", Palette.UiPanelElevated, Palette.UiTextPrimary,
                new Vector2(0f, -310f), new Vector2(380f, 84f), () => GameManager.Instance?.ReturnToTitle(), 26f);

            panel.gameObject.SetActive(false);
            return panel;
        }

        private RectTransform BuildLevelCompletePanel(RectTransform root)
        {
            var panel = UiKit.CreatePanel(root, "LevelCompleteModal", Vector2.zero, Vector2.one, Palette.ScrimDark);
            var card = UiKit.CreateNeonBorderPanel(panel, "LevelWinCard", new Vector2(0.5f, 0.5f),
                new Vector2(860f, 920f), Palette.SpaceVioletDeep, Palette.AccentGold, 32);

            _winBannerText = UiKit.CreateTmp(card, "WinBanner", "LEVEL COMPLETE!", 54f, FontStyles.Bold, Palette.SuccessMint,
                new Vector2(0f, 345f), new Vector2(780f, 76f));

            _winTitleText = UiKit.CreateTmp(card, "WinSub", "LEVEL 1: FIRST ORBIT", 30f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(0f, 270f), new Vector2(740f, 44f));

            float[] starX = { -145f, 0f, 145f };
            for (int i = 0; i < 3; i++)
            {
                _winStarImages[i] = UiKit.CreateIconImage(card, $"WinStar_{i}", SpriteFactory.GetStarSprite(),
                    new Vector2(starX[i], 150f), new Vector2(115f, 115f));
            }

            _winRewardText = UiKit.CreateTmp(card, "WinCoins", "+50 COINS EARNED!", 38f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 20f), new Vector2(700f, 54f));

            _winFactText = UiKit.CreateTmp(card, "WinFact", "", 24f, FontStyles.Normal, Palette.UiTextMuted,
                new Vector2(0f, -70f), new Vector2(740f, 90f));
            _winFactText.textWrappingMode = TextWrappingModes.Normal;

            var nextBtn = UiKit.CreateActionButton(card, "NextLevelBtn", "NEXT LEVEL", Palette.SuccessMint, Palette.SpaceDeep,
                new Vector2(0f, -195f), new Vector2(580f, 114f), () =>
                {
                    var gm = GameManager.Instance;
                    if (gm != null && gm.ActiveLevel != null && gm.ActiveLevel.levelNumber >= gm.CampaignLevels.Count)
                    {
                        StartCoroutine(TransitionAndRun(() => gm.StartEndless()));
                        return;
                    }
                    int next = gm != null && gm.ActiveLevel != null
                        ? Mathf.Min(gm.ActiveLevel.levelNumber + 1, gm.CampaignLevels.Count)
                        : 1;
                    StartCoroutine(TransitionAndRun(() => gm?.StartLevel(next)));
                }, 36f);
            _winNextBtnLabel = nextBtn.GetComponentInChildren<TextMeshProUGUI>();

            UiKit.CreateActionButton(card, "WinHomeBtn", "HOME MENU", Palette.UiPanelElevated, Palette.UiTextPrimary,
                new Vector2(0f, -335f), new Vector2(360f, 84f), () => GameManager.Instance?.ReturnToTitle(), 28f);

            panel.gameObject.SetActive(false);
            return panel;
        }

        private RectTransform BuildVipPanel(RectTransform root)
        {
            var panel = UiKit.CreatePanel(root, "VipModal", Vector2.zero, Vector2.one, Palette.ScrimDark);
            var card = UiKit.CreateNeonBorderPanel(panel, "VipCard", new Vector2(0.5f, 0.5f),
                new Vector2(860f, 920f), Palette.SpaceVioletDeep, Palette.VipPurple, 32);

            UiKit.CreateTmp(card, "VipTitle", "COSMOS VIP PASS", 50f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 355f), new Vector2(740f, 70f));

            _vipStatusText = UiKit.CreateTmp(card, "VipStatus", "Unlock the complete family arcade experience!", 26f, FontStyles.Normal, Palette.UiTextPrimary,
                new Vector2(0f, 275f), new Vector2(740f, 48f));

            UiKit.CreateTmp(card, "VipPerks",
                "- Zero Forced Ads (Interrupt-Free Play)\n" +
                "- Unlimited Power-Ups (No Coin Cost!)\n" +
                "- All 20 Adventure Levels & Worlds Unlocked\n" +
                "- Instant Revive Without Ads",
                28f, FontStyles.Normal, Palette.UiTextPrimary,
                new Vector2(0f, 95f), new Vector2(740f, 260f));

            var subBtn = UiKit.CreateActionButton(card, "SubscribeVipButton", "GET VIP - $2.99 / MO", Palette.VipPurple, Palette.UiTextPrimary,
                new Vector2(0f, -125f), new Vector2(580f, 112f), OnSubscribeVipPressed, 32f);
            _vipPriceBtnLabel = subBtn.GetComponentInChildren<TextMeshProUGUI>();

            UiKit.CreateActionButton(card, "RestoreVipButton", "RESTORE PURCHASES", Palette.UiPanelElevated, Palette.UiTextMuted,
                new Vector2(0f, -250f), new Vector2(440f, 78f), OnRestoreVipPressed, 24f);

            UiKit.CreateActionButton(card, "CloseVipButton", "CLOSE", Palette.JarWall, Palette.UiTextPrimary,
                new Vector2(0f, -360f), new Vector2(280f, 76f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    _vipPanel.gameObject.SetActive(false);
                }, 26f);

            panel.gameObject.SetActive(false);
            return panel;
        }

        private CanvasGroup BuildFadeOverlay(RectTransform root)
        {
            var panel = UiKit.CreatePanel(root, "ScreenFadeOverlay", Vector2.zero, Vector2.one, Palette.SpaceDeep);
            panel.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            var cg = panel.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            return cg;
        }

        private void HandleStateChanged(GameState state)
        {
            _titlePanel.gameObject.SetActive(state == GameState.Title);
            _hudPanel.gameObject.SetActive(state != GameState.Title);
            _pausePanel.gameObject.SetActive(state == GameState.Paused);
            _endedPanel.gameObject.SetActive(state == GameState.Ended);
            _levelWinPanel.gameObject.SetActive(state == GameState.LevelComplete);

            if (state != GameState.Title)
                _modals?.CloseAllSilent();

            var gm = GameManager.Instance;
            if (state == GameState.Ended && gm != null)
            {
                bool timedOut = gm.EndedByTimeout;
                bool outOfMoves = !timedOut && gm.Mode == GameMode.AdventureLevel && gm.DropsRemaining == 0;
                _endedHeadingText.text = timedOut ? "TIME'S UP!" : (outOfMoves ? "OUT OF DROPS!" : "JAR FULL!");
                _endedScoreText.text = $"POINTS: {gm.Score}";
                _endedBestText.text = $"BEST: {gm.BestScore}";
                _endedNewBestBadge.gameObject.SetActive(gm.Score > 0 && gm.Score >= gm.BestScore);

                bool canRevive = !gm.HasUsedReviveThisRun;
                _reviveButton.gameObject.SetActive(canRevive);
                if (_reviveBtnLabel != null)
                {
                    bool vip = MonetizationCoordinator.Instance != null && MonetizationCoordinator.Instance.IsVipActive;
                    string reviveAction = timedOut
                        ? "+30s & CONTINUE"
                        : (outOfMoves ? "+5 MOVES & CLEAR" : "REVIVE & CLEAR");
                    _reviveBtnLabel.text = vip ? $"VIP FREE {reviveAction}" : $"{reviveAction} (AD)";
                }

                MonetizationCoordinator.Instance?.TryShowInterstitialOnGameOver();
            }
            else if (state == GameState.LevelComplete && gm != null && gm.ActiveLevel != null)
            {
                bool isFinalLevel = gm.ActiveLevel.levelNumber >= gm.CampaignLevels.Count;
                if (_winBannerText != null)
                    _winBannerText.text = isFinalLevel ? "ALL 30 LEVELS MASTERED!" : "LEVEL COMPLETE!";
                if (_winNextBtnLabel != null)
                    _winNextBtnLabel.text = isFinalLevel ? "PLAY ENDLESS MODE" : "NEXT LEVEL";

                _winTitleText.text = $"LEVEL {gm.ActiveLevel.levelNumber}: {gm.ActiveLevel.levelTitle.ToUpperInvariant()}";
                _winRewardText.text = $"+{gm.ActiveLevel.coinReward} COINS EARNED!";
                var targetTier = gm.ActiveTheme != null ? gm.ActiveTheme.GetTier(gm.ActiveLevel.targetTierIndex) : null;
                _winFactText.text = targetTier != null ? targetTier.funFact : "";

                for (int i = 0; i < 3; i++)
                {
                    _winStarImages[i].color = i < gm.LastEarnedStars
                        ? Color.white
                        : new Color(0.25f, 0.25f, 0.35f, 0.45f);
                }

                MonetizationCoordinator.Instance?.TryShowInterstitialOnGameOver();
            }

            if (_fingerGuideRoot != null)
            {
                bool showTutorial = state == GameState.Playing &&
                                    (SaveService.Instance == null || !SaveService.Instance.Data.hasCompletedFirstDropTutorial);
                _fingerGuideRoot.gameObject.SetActive(showTutorial);
            }

            HandleLevelProgressChanged();
            RefreshStaticLabels();
        }

        private void HandleFirstDropCompleted()
        {
            if (_fingerGuideRoot != null)
                _fingerGuideRoot.gameObject.SetActive(false);
        }

        private void HandleScoreChanged(int score, int best, bool isNewBest)
        {
            if (GameManager.Instance != null && GameManager.Instance.Mode == GameMode.Endless && _hudGoalValue != null)
                _hudGoalValue.text = best.ToString();

            if (_scoreAnimRoutine != null) StopCoroutine(_scoreAnimRoutine);
            _scoreAnimRoutine = StartCoroutine(AnimateScoreRoutine(_displayedScore, score));
        }

        private IEnumerator AnimateScoreRoutine(int from, int to)
        {
            if (from == to)
            {
                _displayedScore = to;
                if (_hudPrimaryValue != null) _hudPrimaryValue.text = to.ToString();
                yield break;
            }

            yield return Ease.Tween(0.28f, t =>
            {
                _displayedScore = Mathf.RoundToInt(Mathf.Lerp(from, to, t));
                if (_hudPrimaryValue != null) _hudPrimaryValue.text = _displayedScore.ToString();
            }, Ease.OutCubic, unscaled: true);

            _displayedScore = to;
            if (_hudPrimaryValue != null) _hudPrimaryValue.text = to.ToString();
        }

        private void HandleNextTierChanged(int _) => HandleQueueChanged();

        private void HandleQueueChanged()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.ActiveTheme == null) return;

            int[] displayTiers =
            {
                gm.CurrentHeldTierIndex,
                gm.UpcomingQueue.Count > 0 ? gm.UpcomingQueue[0] : gm.NextTierIndex,
                gm.UpcomingQueue.Count > 1 ? gm.UpcomingQueue[1] : gm.NextTierIndex
            };

            for (int i = 0; i < 3; i++)
            {
                if (_queueImages[i] == null) continue;
                var tier = gm.ActiveTheme.GetTier(displayTiers[i]);
                _queueImages[i].sprite = SpriteFactory.GetTierSprite(gm.ActiveTheme.themeId, tier);
                _queueImages[i].color = Color.white;
            }
        }

        private void HandleTimerChanged(float secondsRemaining)
        {
            if (_hudTimerText == null) return;
            var gm = GameManager.Instance;
            if (gm == null || !gm.HasActiveTimer)
            {
                _hudTimerText.text = gm != null && gm.Mode == GameMode.Endless ? "ENDLESS" : "RELAXED";
                _hudTimerText.color = Palette.NeonCyan;
                return;
            }

            int totalSec = Mathf.CeilToInt(secondsRemaining);
            int mins = totalSec / 60;
            int secs = totalSec % 60;
            _hudTimerText.text = $"{mins:00}:{secs:00}";
            _hudTimerText.color = totalSec <= 10 ? Palette.DangerRed : (totalSec <= 25 ? Palette.WarnAmber : Palette.SuccessMint);
        }

        private void HandleLevelProgressChanged()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.ActiveTheme == null) return;

            if (gm.Mode == GameMode.AdventureLevel && gm.ActiveLevel != null)
            {
                _hudPrimaryLabel.text = $"LVL {gm.ActiveLevel.levelNumber}";
                _hudGoalLabel.text = "POINTS";
                var tier = gm.ActiveTheme.GetTier(gm.ActiveLevel.targetTierIndex);
                _hudGoalValue.text = $"{gm.LevelTargetsReached}/{gm.ActiveLevel.targetCount}";
                _hudGoalIcon.sprite = SpriteFactory.GetTierSprite(gm.ActiveTheme.themeId, tier);
                _hudGoalIcon.color = Color.white;
                _hudDropsText.text = gm.DropsRemaining >= 0 ? $"{gm.DropsRemaining} DROPS" : gm.ActiveLevel.worldTitle.ToUpperInvariant();

                if (_hudBannerGoalIcon != null) _hudBannerGoalIcon.sprite = _hudGoalIcon.sprite;
                if (_hudBannerGoalText != null)
                    _hudBannerGoalText.text = $"GOAL: {tier.displayName.ToUpperInvariant()} ({gm.LevelTargetsReached}/{gm.ActiveLevel.targetCount})";
            }
            else
            {
                _hudPrimaryLabel.text = "ENDLESS";
                _hudGoalLabel.text = "POINTS";
                _hudGoalValue.text = $"BEST {gm.BestScore}";
                _hudGoalIcon.sprite = SpriteFactory.GetStarSprite();
                _hudGoalIcon.color = Palette.AccentGold;
                _hudDropsText.text = gm.ActiveTheme.themeTitle.ToUpperInvariant();

                if (_hudBannerGoalIcon != null)
                {
                    var topTier = gm.ActiveTheme.GetTier(gm.ActiveTheme.MaxTierIndex);
                    _hudBannerGoalIcon.sprite = SpriteFactory.GetTierSprite(gm.ActiveTheme.themeId, topTier);
                }
                if (_hudBannerGoalText != null)
                    _hudBannerGoalText.text = $"MERGE TO TOP: {gm.ActiveTheme.themeTitle.ToUpperInvariant()}";
            }

            if (_bottomThemeLabel != null)
            {
                bool vip = SaveService.Instance != null && SaveService.Instance.Data.isVipActive;
                _bottomThemeLabel.text = vip
                    ? $"VIP  •  THEME: {gm.ActiveTheme.themeTitle.ToUpperInvariant()}"
                    : $"THEME: {gm.ActiveTheme.themeTitle.ToUpperInvariant()}  •  GO VIP";
            }

            HandleTimerChanged(gm.LevelTimeRemaining);
        }

        private void HandleThemeChanged(ThemeConfig theme)
        {
            if (theme == null) return;
            RebuildEvolutionRow(theme);
            HandleQueueChanged();
            HandleLevelProgressChanged();
            RefreshStaticLabels();
        }

        private void RebuildEvolutionRow(ThemeConfig theme)
        {
            if (_evolutionRow == null) return;
            for (int i = _evolutionRow.childCount - 1; i >= 0; i--)
            {
                var old = _evolutionRow.GetChild(i).gameObject;
                old.SetActive(false);
                Destroy(old);
            }

            // Large, easily visible evolution strip below the jar for all players & kids
            for (int i = 0; i < theme.tiers.Count; i++)
            {
                var tier = theme.tiers[i];
                float iconSize = Mathf.Lerp(44f, 66f, (float)i / Mathf.Max(1, theme.tiers.Count - 1));
                var img = UiKit.CreateIconImage(_evolutionRow, $"Evo_{tier.displayName}",
                    SpriteFactory.GetTierSprite(theme.themeId, tier), Vector2.zero, new Vector2(iconSize, iconSize));
                var le = img.rectTransform.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = iconSize;
                le.preferredHeight = iconSize;
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(_evolutionRow);
        }

        private void HandleTierDiscovered(MergeTierData tier, bool isFirstEver)
        {
            if (tier == null || GameManager.Instance == null) return;
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ShowToastRoutine(
                SpriteFactory.GetTierSprite(GameManager.Instance.ActiveTheme.themeId, tier),
                (isFirstEver ? "NEW DISCOVERY: " : "MERGED: ") + tier.displayName.ToUpperInvariant(),
                tier.funFact));
        }

        private void HandleAchievementUnlocked(AchievementDefinition ach)
        {
            if (ach == null) return;
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ShowToastRoutine(
                SpriteFactory.GetStarSprite(),
                $"ACHIEVEMENT: {ach.title.ToUpperInvariant()} (+{ach.rewardCoins} C)",
                ach.description));
        }

        private IEnumerator ShowToastRoutine(Sprite icon, string title, string body)
        {
            _toastPanel.gameObject.SetActive(true);
            _toastIconImg.sprite = icon;
            _toastIconImg.color = Color.white;
            _toastTitleText.text = title;
            _toastFactText.text = body;

            _toastPanel.localScale = Vector3.one * 0.85f;
            yield return Ease.Tween(0.28f, t =>
            {
                _toastPanel.localScale = Vector3.LerpUnclamped(Vector3.one * 0.85f, Vector3.one, t);
            }, Ease.OutBack, unscaled: true);

            yield return new WaitForSecondsRealtime(2.4f);

            yield return Ease.Tween(0.18f, t =>
            {
                _toastPanel.localScale = Vector3.Lerp(Vector3.one, Vector3.one * 0.85f, t);
            }, Ease.OutCubic, unscaled: true);

            _toastPanel.gameObject.SetActive(false);
        }

        private void OnPowerSlotPressed(PowerUpKind kind)
        {
            AudioManager.Instance?.PlayUiClick();
            var power = FindAnyObjectByType<PowerUpController>();
            power?.RequestPowerUp(kind, success =>
            {
                if (success)
                {
                    HandleQueueChanged();
                    RefreshStaticLabels();
                }
            });
        }

        private void OnClaimDailyPressed()
        {
            AudioManager.Instance?.PlayUiClick();
            var save = SaveService.Instance;
            if (save == null) return;
            int claimed = save.ClaimDailyBonus();
            if (claimed > 0)
            {
                AudioManager.Instance?.PlayDiscoverySting();
                RefreshStaticLabels();
            }
        }

        private void OnRevivePressed()
        {
            AudioManager.Instance?.PlayUiClick();
            var coord = MonetizationCoordinator.Instance;
            if (coord != null && coord.IsVipActive)
            {
                GameManager.Instance?.ReviveRun();
                return;
            }

            coord?.RequestRewarded("revive_run", success =>
            {
                if (success) GameManager.Instance?.ReviveRun();
            });
        }

        private void OpenVipModal()
        {
            AudioManager.Instance?.PlayUiClick();
            _vipPanel.gameObject.SetActive(true);
            RefreshStaticLabels();
        }

        private void OnSubscribeVipPressed()
        {
            AudioManager.Instance?.PlayUiClick();
            MonetizationCoordinator.Instance?.PurchaseMonthlyVip((success, message) =>
            {
                _vipStatusText.text = message;
                RefreshStaticLabels();
            });
        }

        private void OnRestoreVipPressed()
        {
            AudioManager.Instance?.PlayUiClick();
            MonetizationCoordinator.Instance?.RestorePurchases((success, message) =>
            {
                _vipStatusText.text = message;
                RefreshStaticLabels();
            });
        }

        private void RefreshStaticLabels()
        {
            var save = SaveService.Instance;
            var gm = GameManager.Instance;
            bool vip = save != null && save.Data.isVipActive;
            int coins = save != null ? save.Data.coins : 0;
            int highestLvl = save != null ? save.Data.highestUnlockedLevel : 1;

            if (_homeCoinsText != null) _homeCoinsText.text = $"{coins} COINS";
            if (_hudCoinsText != null) _hudCoinsText.text = $"{coins} COINS";

            if (_dailyBtn != null && _dailyBtnLabel != null)
            {
                bool canDaily = save != null && save.CanClaimDailyBonus();
                _dailyBtn.interactable = canDaily;
                _dailyBtnLabel.text = canDaily ? "DAILY +100" : "CLAIMED";
            }

            if (gm != null && gm.CampaignLevels.Count > 0)
            {
                int idx = Mathf.Clamp(highestLvl - 1, 0, gm.CampaignLevels.Count - 1);
                var lvl = gm.CampaignLevels[idx];
                if (_homePlayBtnLabel != null) _homePlayBtnLabel.text = $"PLAY LEVEL {lvl.levelNumber}";
                if (_homeLevelObjectiveText != null)
                    _homeLevelObjectiveText.text = $"LEVEL {lvl.levelNumber}: {lvl.levelTitle.ToUpperInvariant()}  •  {lvl.objectiveSummary}";
            }

            string costLabel = vip ? "VIP" : (coins >= PowerUpController.CoinCostPerUse ? "100" : "AD");
            for (int i = 0; i < _powerCostLabels.Length; i++)
            {
                if (_powerCostLabels[i] != null)
                    _powerCostLabels[i].text = costLabel;
            }

            if (_musicSlider != null && AudioManager.Instance != null)
                _musicSlider.SetValueWithoutNotify(AudioManager.Instance.MusicVolume);
            if (_sfxSlider != null && AudioManager.Instance != null)
                _sfxSlider.SetValueWithoutNotify(AudioManager.Instance.SfxVolume);
            if (_musicMuteBtnLabel != null && AudioManager.Instance != null)
                _musicMuteBtnLabel.text = AudioManager.Instance.IsMusicMuted ? "BGM: OFF" : "BGM: ON";
            if (_hapticsBtnLabel != null && AudioManager.Instance != null)
                _hapticsBtnLabel.text = AudioManager.Instance.HapticsEnabled ? "VIBRATION / HAPTICS: ON" : "VIBRATION / HAPTICS: OFF";

            if (_vipPriceBtnLabel != null)
            {
                string price = MonetizationCoordinator.Instance != null
                    ? MonetizationCoordinator.Instance.GetMonthlyPriceLabel()
                    : "$2.99 / mo";
                _vipPriceBtnLabel.text = vip ? "VIP ACTIVE" : $"GET VIP - {price}";
            }
        }

        private IEnumerator TransitionAndRun(System.Action action)
        {
            if (_fadeGroup != null)
                yield return Ease.Tween(0.14f, t => _fadeGroup.alpha = t, Ease.OutCubic, unscaled: true);
            action?.Invoke();
            if (_fadeGroup != null)
                yield return Ease.Tween(0.16f, t => _fadeGroup.alpha = 1f - t, Ease.OutCubic, unscaled: true);
        }

        private IEnumerator AnimateHomeShowcaseRoutine()
        {
            while (true)
            {
                if (_titlePanel != null && _titlePanel.gameObject.activeInHierarchy)
                {
                    float t = Time.unscaledTime;
                    if (_homeTitlePrompt != null)
                    {
                        float a = 0.72f + 0.28f * Mathf.Sin(t * 2.8f);
                        var c = Palette.AccentGold;
                        c.a = a;
                        _homeTitlePrompt.color = c;
                    }

                    for (int i = 0; i < _floatingOrbs.Count; i++)
                    {
                        var rt = _floatingOrbs[i];
                        if (rt == null) continue;
                        Vector2 b = _floatingBasePos[i];
                        rt.anchoredPosition = b + new Vector2(Mathf.Sin(t * 0.7f + i * 1.4f) * 18f, Mathf.Cos(t * 0.9f + i) * 22f);
                        rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.5f + i) * 8f);
                    }
                }

                if (_fingerGuideRoot != null && _fingerGuideRoot.gameObject.activeInHierarchy && _fingerPointer != null)
                {
                    float t = Time.unscaledTime;
                    _fingerPointer.anchoredPosition = new Vector2(Mathf.Sin(t * 2.4f) * 165f, 22f);
                }
                yield return null;
            }
        }
    }
}
