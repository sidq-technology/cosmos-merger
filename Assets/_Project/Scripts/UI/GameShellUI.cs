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
        private HomeHubView _homeHub;

        // Home dashboard refs
        private RectTransform _homeTopBar;
        private UnityEngine.UI.Image _homeBackdropImg;
        private TextMeshProUGUI _homeCoinsText;
        private TextMeshProUGUI _dailyBtnLabel;
        private GameObject _dailyAlertDot;
        private UnityEngine.UI.Button _dailyBtn;
        private UnityEngine.UI.Button _starChestBtn;
        private TextMeshProUGUI _starChestLabel;
        private GameObject _starChestDot;
        private Coroutine _coinsAnimRoutine;

        // Warp transition overlay refs
        private RectTransform _warpOverlay;
        private CanvasGroup _warpGroup;
        private UnityEngine.UI.Image _warpOrbImg;
        private TextMeshProUGUI _warpTitleText;
        private TextMeshProUGUI _warpSubText;
        private RectTransform _warpProgressFill;

        // HUD refs
        private RectTransform _hudTopStrip;
        private RectTransform _hudPowerDock;
        private RectTransform _hudQueueStrip;
        private readonly RectTransform[] _powerSlotRects = new RectTransform[4];
        private DropController _cachedDropper;
        private UnityEngine.UI.Image _hudLvlStarImg;
        private UnityEngine.UI.Image _hudEndlessInfImg;
        private UnityEngine.UI.Image _hudModeIcon;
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
        private GameObject _hudFeverBadge;
        private readonly UnityEngine.UI.Image[] _feverSegments = new UnityEngine.UI.Image[3];
        private GameObject _emergencyBtnGo;
        private TextMeshProUGUI _emergencyBtnLabel;
        private CanvasGroup _evoBarGroup;
        private float _evoWakeUntilTime;
        private RectTransform _evoInspectPill;
        private TextMeshProUGUI _evoInspectText;
        private float _evoInspectHideAt;
        private readonly UnityEngine.UI.Image[] _queueImages = new UnityEngine.UI.Image[3];
        private readonly TextMeshProUGUI[] _powerCostLabels = new TextMeshProUGUI[4];
        private RectTransform _evolutionRow;
        private TextMeshProUGUI _bottomThemeLabel;
        private readonly UnityEngine.UI.Image[] _themeCardBorders = new UnityEngine.UI.Image[3];
        private readonly GameObject[] _themeLockIcons = new GameObject[3];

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
                GameManager.Instance.OnFeverChanged += HandleFeverChanged;
                GameManager.Instance.OnComboChanged += HandleComboChanged;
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
                GameManager.Instance.OnFeverChanged -= HandleFeverChanged;
                GameManager.Instance.OnComboChanged -= HandleComboChanged;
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
            _warpOverlay = BuildWarpOverlay(root);
        }

        private RectTransform BuildTitlePanel(RectTransform root)
        {
            var panel = UiKit.CreatePanel(root, "TitlePanel", Vector2.zero, Vector2.one, Palette.SpaceVioletDeep);

            // Living cosmic / theme art backdrop with interactive tap ripple catcher
            var bgRt = UiKit.CreateEmptyRect(panel, "SpaceHeroBackdrop", Vector2.zero, Vector2.one);
            _homeBackdropImg = bgRt.gameObject.AddComponent<UnityEngine.UI.Image>();
            _homeBackdropImg.sprite = Resources.Load<Sprite>("Cosmic/SpaceBackdrop");
            _homeBackdropImg.color = _homeBackdropImg.sprite != null ? new Color(1f, 1f, 1f, 0.94f) : Palette.SpaceVioletDeep;
            _homeBackdropImg.preserveAspect = false;
            _homeBackdropImg.raycastTarget = true;
            var bgTapTrigger = bgRt.gameObject.AddComponent<EventTrigger>();
            var tapEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            tapEntry.callback.AddListener(ev => OnTitleBackgroundTapped(panel, (PointerEventData)ev));
            bgTapTrigger.triggers.Add(tapEntry);

            // 5-Tab Prototype Hub Viewport & Floating Bottom Glass Nav Dock
            _homeHub = new HomeHubView(
                panel,
                LaunchLevelWithWarp,
                LaunchEndlessWithWarp,
                SpawnUiTapRipple,
                cb => MonetizationCoordinator.Instance?.PurchaseMonthlyVip(cb),
                cb => MonetizationCoordinator.Instance?.RestorePurchases(cb));

            // Sleek Floating Top Home HUD (cleanly below Top Adaptive Banner Safe Zone)
            var topUtility = UiKit.CreateEmptyRect(panel, "HomeTopBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            topUtility.sizeDelta = new Vector2(990f, 112f);
            topUtility.anchoredPosition = new Vector2(0f, -142f);
            _homeTopBar = topUtility;

            // Left: Glassmorphic Coin Pill + Quick VIP '+' circle button
            var coinPill = UiKit.CreateGlassPanel(topUtility, "CoinGlassPill", new Vector2(0.5f, 0.5f),
                new Vector2(316f, 82f),
                new Color(0.08f, 0.13f, 0.27f, 0.86f),
                new Color(0.04f, 0.06f, 0.16f, 0.92f),
                new Color(0.58f, 0.77f, 1f, 0.24f),
                new Color(1f, 1f, 1f, 0.30f),
                41, withShadow: true, shadowAlpha: 0.44f);
            coinPill.anchoredPosition = new Vector2(-328f, 0f);
            UiKit.CreateIconImage(coinPill, "CoinIcon", SpriteFactory.GetCoinIcon(),
                new Vector2(-106f, 0f), new Vector2(58f, 58f), Color.white);
            _homeCoinsText = UiKit.CreateTmp(coinPill, "HomeCoins", "300", 36f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(-2f, 0f), new Vector2(142f, 48f), TextAlignmentOptions.Left);

            var plusSlot = UiKit.CreateGlassCircleButton(coinPill, "CoinPlusBtn", new Vector2(114f, 0f), 58f,
                SpriteFactory.GetPlusIcon(), Palette.SpaceDeep, new Vector2(34f, 34f),
                () => { AudioManager.Instance?.PlayUiClick(); _homeHub?.SwitchTab("vip"); });
            plusSlot.GetComponent<UnityEngine.UI.Image>().sprite = SpriteFactory.GetGlassPanelSprite(
                "coin_plus_green", new Color(0.20f, 0.83f, 0.60f, 0.96f), new Color(0.06f, 0.73f, 0.51f, 0.96f),
                new Color(0.65f, 1f, 0.85f, 0.50f), new Color(1f, 1f, 1f, 0.55f), 26);

            // Right: 3 Circular Glass Utility Buttons (Daily Gift, Star Quest Chest, Settings)
            _dailyBtn = UiKit.CreateGlassCircleButton(topUtility, "DailyBonusSlot", new Vector2(168f, 2f), 98f,
                SpriteFactory.GetGiftIcon(), Palette.SuccessMint, new Vector2(56f, 56f),
                OnClaimDailyPressed);
            var dailyRt = _dailyBtn.GetComponent<RectTransform>();
            var dailyBadge = UiKit.CreateGlassPanel(dailyRt, "DailyBadge", new Vector2(0.5f, 0.5f),
                new Vector2(82f, 30f), new Color(0.02f, 0.42f, 0.30f, 0.96f), new Color(0.01f, 0.24f, 0.17f, 0.98f),
                Palette.SuccessMint, new Color(0.75f, 1f, 0.90f, 0.55f), 14);
            dailyBadge.anchoredPosition = new Vector2(0f, -42f);
            _dailyBtnLabel = UiKit.CreateTmp(dailyBadge, "DailyLbl", "+100", 16f, FontStyles.Bold, Color.white,
                Vector2.zero, new Vector2(78f, 24f));
            var dotImg = UiKit.CreateIconImage(dailyRt, "DailyAlertDot", SpriteFactory.GetCircleSprite("daily_dot", Palette.DangerRed, Palette.FeverGold),
                new Vector2(36f, 36f), new Vector2(20f, 20f));
            _dailyAlertDot = dotImg.gameObject;

            _starChestBtn = UiKit.CreateGlassCircleButton(topUtility, "StarChestSlot", new Vector2(292f, 2f), 98f,
                SpriteFactory.GetChestIcon(), Palette.AccentGold, new Vector2(56f, 56f),
                OnClaimStarChestPressed);
            var chestRt = _starChestBtn.GetComponent<RectTransform>();
            var chestBadge = UiKit.CreateGlassPanel(chestRt, "ChestBadge", new Vector2(0.5f, 0.5f),
                new Vector2(90f, 30f), new Color(0.16f, 0.14f, 0.08f, 0.95f), new Color(0.07f, 0.06f, 0.04f, 0.96f),
                Palette.AccentGold, new Color(1f, 0.9f, 0.5f, 0.45f), 14);
            chestBadge.anchoredPosition = new Vector2(0f, -42f);
            _starChestLabel = UiKit.CreateTmp(chestBadge, "ChestLbl", "0/10*", 15f, FontStyles.Bold, Palette.AccentGold,
                Vector2.zero, new Vector2(84f, 24f));
            var chestDotImg = UiKit.CreateIconImage(chestRt, "ChestAlertDot", SpriteFactory.GetCircleSprite("chest_dot", Palette.SuccessMint, Palette.FeverGold),
                new Vector2(36f, 36f), new Vector2(20f, 20f));
            _starChestDot = chestDotImg.gameObject;
            _starChestDot.SetActive(false);

            UiKit.CreateGlassCircleButton(topUtility, "HomeSettingsSlot", new Vector2(416f, 2f), 98f,
                SpriteFactory.GetGearIconSprite(), Palette.NeonCyan, new Vector2(56f, 56f),
                () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    ShowModalPanel(_pausePanel);
                });

            return panel;
        }

        private RectTransform BuildHudPanel(RectTransform root)
        {
            var panel = UiKit.CreateEmptyRect(root, "HudPanel", Vector2.zero, Vector2.one);

            // 1. Compact Glass Status Bar: Level + Score + Mode + Pause (positioned below Top Banner Safe Zone)
            var topBar = UiKit.CreateGlassPanel(panel, "TopStatusStrip", new Vector2(0.5f, 1f),
                new Vector2(1020f, 88f),
                new Color(0.08f, 0.13f, 0.28f, 0.84f),
                new Color(0.04f, 0.06f, 0.15f, 0.92f),
                new Color(0.58f, 0.77f, 1f, 0.24f),
                new Color(1f, 1f, 1f, 0.34f),
                26, withShadow: true, shadowAlpha: 0.44f);
            topBar.anchoredPosition = new Vector2(0f, -138f);
            _hudTopStrip = topBar;

            // Left: Level number (or ∞ icon for Endless)
            var lvlCrest = UiKit.CreateGlassPanel(topBar, "LevelCrest", new Vector2(0.5f, 0.5f),
                new Vector2(140f, 74f),
                new Color(0.06f, 0.20f, 0.34f, 0.86f),
                new Color(0.03f, 0.10f, 0.20f, 0.94f),
                new Color(0.22f, 0.74f, 0.97f, 0.42f),
                new Color(0.65f, 0.94f, 1f, 0.45f), 20);
            lvlCrest.anchoredPosition = new Vector2(-410f, 0f);
            _hudLvlStarImg = UiKit.CreateIconImage(lvlCrest, "LvlStar", SpriteFactory.GetStarSprite(),
                new Vector2(-34f, 0f), new Vector2(42f, 42f), Palette.NeonCyan);
            _hudEndlessInfImg = UiKit.CreateIconImage(lvlCrest, "EndlessInf", SpriteFactory.GetInfinityIcon(),
                Vector2.zero, new Vector2(54f, 54f), Palette.NeonCyan);
            _hudEndlessInfImg.gameObject.SetActive(false);
            _hudPrimaryLabel = UiKit.CreateTmp(lvlCrest, "LevelCaption", "3", 36f, FontStyles.Bold, Palette.NeonCyan,
                new Vector2(20f, 0f), new Vector2(70f, 44f));
            _hudDropsText = UiKit.CreateTmp(lvlCrest, "HudDrops", "", 1f, FontStyles.Bold, Palette.UiTextMuted,
                new Vector2(0f, -40f), new Vector2(1f, 1f));

            // Center: Score + mini target icon + Cosmic Fever badge
            var scoreCrest = UiKit.CreateGlassPanel(topBar, "PointsCrest", new Vector2(0.5f, 0.5f),
                new Vector2(310f, 78f),
                new Color(0.11f, 0.14f, 0.28f, 0.88f),
                new Color(0.05f, 0.07f, 0.16f, 0.95f),
                new Color(0.98f, 0.75f, 0.14f, 0.42f),
                new Color(1f, 0.92f, 0.65f, 0.45f), 22);
            scoreCrest.anchoredPosition = new Vector2(-155f, 0f);
            _hudGoalLabel = UiKit.CreateTmp(scoreCrest, "PointsCaption", "", 1f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 0f), new Vector2(1f, 1f));
            _hudPrimaryValue = UiKit.CreateTmp(scoreCrest, "ScoreValue", "0", 42f, FontStyles.Bold, Color.white,
                new Vector2(-28f, 0f), new Vector2(180f, 52f));
            _hudGoalIcon = UiKit.CreateIconImage(scoreCrest, "GoalIcon", SpriteFactory.GetStarSprite(), new Vector2(102f, 12f), new Vector2(44f, 44f));
            _hudGoalValue = UiKit.CreateTmp(scoreCrest, "GoalVal", "0/1", 18f, FontStyles.Bold, Palette.SuccessMint,
                new Vector2(102f, -19f), new Vector2(90f, 22f));

            // Combo -> Cosmic Fever 3-segment meter + 2X badge (cleanly below gold border)
            var feverGauge = UiKit.CreateRoundedPanel(scoreCrest, "FeverGaugeBar", new Vector2(0.5f, 0.5f), new Vector2(144f, 12f), Palette.SpaceDeep, 6);
            feverGauge.anchoredPosition = new Vector2(0f, -47f);
            float[] segX = { -44f, 0f, 44f };
            for (int s = 0; s < 3; s++)
            {
                var seg = UiKit.CreateRoundedPanel(feverGauge, $"FeverSeg_{s}", new Vector2(0.5f, 0.5f), new Vector2(40f, 8f),
                    new Color(1f, 1f, 1f, 0.14f), 4);
                seg.anchoredPosition = new Vector2(segX[s], 0f);
                _feverSegments[s] = seg.GetComponent<UnityEngine.UI.Image>();
            }

            var feverPill = UiKit.CreateRoundedPanel(scoreCrest, "FeverBadge", new Vector2(0.5f, 0.5f), new Vector2(142f, 28f), Palette.FeverPink, 14);
            feverPill.anchoredPosition = new Vector2(0f, -47f);
            UiKit.CreateTmp(feverPill, "FeverTxt", "2X FEVER!", 18f, FontStyles.Bold, Palette.SpaceDeep, Vector2.zero, new Vector2(134f, 24f));
            _hudFeverBadge = feverPill.gameObject;
            _hudFeverBadge.SetActive(false);

            // Right: Context-Aware Mode Pill (Timer Countdown OR Remaining Drops OR Relaxed/Endless)
            var timerPill = UiKit.CreateGlassPanel(topBar, "TimerPill", new Vector2(0.5f, 0.5f),
                new Vector2(226f, 74f),
                new Color(0.14f, 0.11f, 0.28f, 0.86f),
                new Color(0.06f, 0.05f, 0.16f, 0.94f),
                new Color(0.91f, 0.47f, 0.98f, 0.42f),
                new Color(1f, 0.82f, 1f, 0.45f), 20);
            timerPill.anchoredPosition = new Vector2(122f, 0f);
            _hudModeIcon = UiKit.CreateIconImage(timerPill, "TimerClockIcon", SpriteFactory.GetClockIcon(),
                new Vector2(-74f, 0f), new Vector2(40f, 40f), Palette.NeonCyan);
            _hudTimerText = UiKit.CreateTmp(timerPill, "HudTimer", "RELAXED", 24f, FontStyles.Bold, Palette.NeonCyan,
                new Vector2(20f, 0f), new Vector2(150f, 44f));
            _hudCoinsText = UiKit.CreateTmp(timerPill, "HudCoins", "", 1f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, -40f), new Vector2(1f, 1f));

            UiKit.CreateGlassButton(topBar, "PauseButton", "II",
                new Color(0.13f, 0.20f, 0.38f, 0.92f),
                new Color(0.06f, 0.09f, 0.20f, 0.96f),
                new Color(0.58f, 0.77f, 1f, 0.32f), Palette.UiTextPrimary,
                new Vector2(442f, 0f), new Vector2(82f, 74f), () => GameManager.Instance?.PauseRun(), 30f, 22);

            // 2. Power-Up Cards — Smooth 3D Glass Capsule Style (icon + cost badge + spring press)
            var powerDock = UiKit.CreateEmptyRect(panel, "PowerUpDock", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            powerDock.pivot = new Vector2(0.5f, 1f);
            powerDock.sizeDelta = new Vector2(1020f, 84f);
            powerDock.anchoredPosition = new Vector2(0f, -242f);
            _hudPowerDock = powerDock;

            var powerConfigs = new (PowerUpKind kind, string resPath, Color fillTop, Color fillBot, Color border, float yLift)[]
            {
                (PowerUpKind.BlackHoleClear, "Cosmic/Power_BlackHole", new Color(0.12f, 0.14f, 0.36f, 0.88f), new Color(0.05f, 0.06f, 0.19f, 0.94f), Palette.NeonCyan, 0f),
                (PowerUpKind.MeteorStrike, "Cosmic/Power_Meteor", new Color(0.28f, 0.12f, 0.09f, 0.88f), new Color(0.12f, 0.05f, 0.04f, 0.94f), Palette.WarnAmber, 4f),
                (PowerUpKind.GravityShake, "Cosmic/Power_Shake", new Color(0.07f, 0.22f, 0.32f, 0.88f), new Color(0.03f, 0.10f, 0.17f, 0.94f), Palette.Hex("#22D3EE"), 0f),
                (PowerUpKind.CosmicUpgrade, "Cosmic/Power_Upgrade", new Color(0.24f, 0.10f, 0.35f, 0.88f), new Color(0.11f, 0.04f, 0.18f, 0.94f), Palette.NeonMagenta, 4f)
            };

            float[] slotX = { -372f, -124f, 124f, 372f };
            for (int i = 0; i < 4; i++)
            {
                var cfg = powerConfigs[i];
                var slot = UiKit.CreateGlassPanel(powerDock, $"PowerSlot_{i}", new Vector2(0.5f, 0.5f),
                    new Vector2(230f, 82f), cfg.fillTop, cfg.fillBot, cfg.border, new Color(1f, 1f, 1f, 0.42f), 24,
                    withShadow: true, shadowAlpha: 0.38f);
                slot.anchoredPosition = new Vector2(slotX[i], cfg.yLift);
                _powerSlotRects[i] = slot;

                var btn = slot.gameObject.AddComponent<UnityEngine.UI.Button>();
                btn.targetGraphic = slot.GetComponent<UnityEngine.UI.Image>();
                UiKit.AttachSpringPress(slot.gameObject, 0.93f);
                int captured = i;
                btn.onClick.AddListener(() => OnPowerSlotPressed(powerConfigs[captured].kind));

                var sp = Resources.Load<Sprite>(cfg.resPath) ?? SpriteFactory.GetGlowingRingSprite(cfg.border);
                UiKit.CreateIconImage(slot, "PowerAura", SpriteFactory.GetSoftGlowSprite(), new Vector2(-34f, 1f), new Vector2(94f, 94f),
                    new Color(cfg.border.r, cfg.border.g, cfg.border.b, 0.44f));
                UiKit.CreateIconImage(slot, "PowerIcon", sp, new Vector2(-34f, 1f), new Vector2(76f, 76f));

                var badge = UiKit.CreateRoundedPanel(slot, "CostBadge", new Vector2(0.5f, 0.5f), new Vector2(84f, 32f), cfg.border, 14);
                badge.anchoredPosition = new Vector2(64f, -14f);
                badge.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
                _powerCostLabels[i] = UiKit.CreateTmp(badge, "PowerCost", "100", 20f, FontStyles.Bold, Palette.SpaceDeep,
                    Vector2.zero, new Vector2(76f, 28f));
            }

            // 3. Queue Strip — Interactive Swap button on Cyan Ring + clean Goal counter
            var queueBar = UiKit.CreateGlassPanel(panel, "QueueAndGoalStrip", new Vector2(0.5f, 1f),
                new Vector2(1020f, 80f),
                new Color(0.08f, 0.13f, 0.27f, 0.84f),
                new Color(0.04f, 0.06f, 0.15f, 0.92f),
                new Color(0.58f, 0.77f, 1f, 0.22f),
                new Color(1f, 1f, 1f, 0.30f),
                24, withShadow: true, shadowAlpha: 0.40f);
            queueBar.anchoredPosition = new Vector2(0f, -334f);
            _hudQueueStrip = queueBar;

            float[] qX = { -402f, -280f, -184f };
            float[] qSize = { 74f, 58f, 46f };
            for (int i = 0; i < 3; i++)
            {
                if (i == 0)
                {
                    var swapRing = UiKit.CreateIconImage(queueBar, "ActiveCyanRing", SpriteFactory.GetGlowingRingSprite(Palette.NeonCyan),
                        new Vector2(qX[i], 0f), new Vector2(88f, 88f));
                    swapRing.raycastTarget = true;
                    var swapBtn = swapRing.gameObject.AddComponent<UnityEngine.UI.Button>();
                    swapBtn.transition = Selectable.Transition.None;
                    UiKit.AttachSpringPress(swapRing.gameObject, 0.92f);
                    swapBtn.onClick.AddListener(OnSwapQueuePressed);

                    // Interactive double-arrow Swap icon between slot 0 & slot 1
                    var swapBadge = UiKit.CreateRoundedPanel(queueBar, "SwapBadge", new Vector2(0.5f, 0.5f),
                        new Vector2(44f, 44f), Palette.UiPanelElevated, 22);
                    swapBadge.anchoredPosition = new Vector2((qX[0] + qX[1]) * 0.5f, 0f);
                    var swapBadgeBtn = swapBadge.gameObject.AddComponent<UnityEngine.UI.Button>();
                    swapBadgeBtn.targetGraphic = swapBadge.GetComponent<UnityEngine.UI.Image>();
                    UiKit.AttachSpringPress(swapBadge.gameObject, 0.90f);
                    swapBadgeBtn.onClick.AddListener(OnSwapQueuePressed);
                    UiKit.CreateIconImage(swapBadge, "SwapArrows", SpriteFactory.GetSwapIcon(),
                        Vector2.zero, new Vector2(32f, 32f), Palette.NeonCyan);
                }

                _queueImages[i] = UiKit.CreateIconImage(queueBar, $"QueueOrb_{i}", null,
                    new Vector2(qX[i], 0f), new Vector2(qSize[i], qSize[i]));
            }

            // Emergency Rescue Booster Pill (shows in queue gap only when Drops <= 3 or Rush Timer <= 15s)
            var emergPill = UiKit.CreateGlassPanel(queueBar, "EmergencyBoostBtn", new Vector2(0.5f, 0.5f),
                new Vector2(174f, 58f), Palette.Hex("#34D399"), Palette.Hex("#059669"),
                Palette.FeverGold, new Color(1f, 1f, 1f, 0.55f), 20);
            emergPill.anchoredPosition = new Vector2(-56f, 0f);
            var emergBtn = emergPill.gameObject.AddComponent<UnityEngine.UI.Button>();
            emergBtn.targetGraphic = emergPill.GetComponent<UnityEngine.UI.Image>();
            UiKit.AttachSpringPress(emergPill.gameObject, 0.93f);
            emergBtn.onClick.AddListener(OnEmergencyBoosterPressed);
            _emergencyBtnLabel = UiKit.CreateTmp(emergPill, "EmergTxt", "+5 DROPS", 20f, FontStyles.Bold, Palette.SpaceDeep,
                Vector2.zero, new Vector2(160f, 46f));
            _emergencyBtnGo = emergPill.gameObject;
            _emergencyBtnGo.SetActive(false);

            // Goal icon + concise progress ("0/1", "1/1 • 1/2", or "BEST 1200")
            _hudBannerGoalIcon = UiKit.CreateIconImage(queueBar, "BannerGoalIcon", SpriteFactory.GetStarSprite(),
                new Vector2(78f, 0f), new Vector2(72f, 72f));
            _hudBannerGoalText = UiKit.CreateTmp(queueBar, "BannerGoalTxt", "0/1", 30f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(248f, 0f), new Vector2(256f, 56f), TextAlignmentOptions.Left);

            // 4. Bottom: Smooth Glass Gear Circle Button (clean gameplay)
            var gearCircle = UiKit.CreateGlassCircleButton(panel, "BottomSettingsBtn", new Vector2(456f, -876f), 102f,
                SpriteFactory.GetGearIconSprite(), Palette.NeonCyan, new Vector2(58f, 58f),
                () => GameManager.Instance?.PauseRun());
            var gearRt = gearCircle.GetComponent<RectTransform>();
            gearRt.anchorMin = new Vector2(1f, 0f);
            gearRt.anchorMax = new Vector2(1f, 0f);
            gearRt.pivot = new Vector2(1f, 0f);
            gearRt.anchoredPosition = new Vector2(-36f, 36f);

            _bottomThemeLabel = UiKit.CreateTmp(gearRt, "ThemeLblHidden", "", 1f, FontStyles.Normal, Color.clear,
                Vector2.zero, new Vector2(1f, 1f));

            // 5. Evolution Bar — Glass Capsule (Auto-fades gracefully during gameplay; tap any orb to inspect!)
            var evoBar = UiKit.CreateGlassPanel(panel, "BottomEvolutionBar", new Vector2(0.5f, 0f),
                new Vector2(1020f, 82f),
                new Color(0.08f, 0.13f, 0.27f, 0.84f),
                new Color(0.04f, 0.06f, 0.15f, 0.92f),
                new Color(0.58f, 0.77f, 1f, 0.22f),
                new Color(1f, 1f, 1f, 0.30f),
                24, withShadow: true, shadowAlpha: 0.36f);
            evoBar.anchoredPosition = new Vector2(0f, 148f);
            _evoBarGroup = evoBar.gameObject.AddComponent<CanvasGroup>();
            _evoBarGroup.alpha = 0.92f;
            _evoWakeUntilTime = Time.unscaledTime + 4.0f;

            _evolutionRow = UiKit.CreateEmptyRect(evoBar, "EvolutionRow", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _evolutionRow.sizeDelta = new Vector2(970f, 74f);
            _evolutionRow.anchoredPosition = Vector2.zero;
            var hlg = _evolutionRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 12f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            // Floating inspect tooltip pill when player taps an Evolution orb
            _evoInspectPill = UiKit.CreateGlassPanel(panel, "EvoInspectPill", new Vector2(0.5f, 0f),
                new Vector2(460f, 52f),
                new Color(0.07f, 0.11f, 0.24f, 0.95f),
                new Color(0.03f, 0.06f, 0.14f, 0.98f),
                Palette.AccentGold, new Color(1f, 0.90f, 0.55f, 0.55f), 22, withShadow: true, shadowAlpha: 0.42f);
            _evoInspectPill.anchoredPosition = new Vector2(0f, 244f);
            _evoInspectText = UiKit.CreateTmp(_evoInspectPill, "EvoInspectTxt", "Saturn  •  512 PTS", 22f, FontStyles.Bold, Palette.AccentGold,
                Vector2.zero, new Vector2(430f, 40f));
            _evoInspectPill.gameObject.SetActive(false);

            // 6. First-Drop Animated Finger Tutorial + Ghost Match Prompt
            _fingerGuideRoot = UiKit.CreateEmptyRect(panel, "FingerTutorialHint", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _fingerGuideRoot.sizeDelta = new Vector2(540f, 170f);
            _fingerGuideRoot.anchoredPosition = new Vector2(0f, 40f);
            var hintPill = UiKit.CreateGlassPanel(_fingerGuideRoot, "HintBg", new Vector2(0.5f, 0.5f),
                new Vector2(360f, 56f),
                new Color(0.08f, 0.15f, 0.32f, 0.90f),
                new Color(0.04f, 0.08f, 0.18f, 0.95f),
                Palette.NeonCyan, new Color(0.65f, 0.95f, 1f, 0.50f), 22);
            hintPill.anchoredPosition = new Vector2(0f, -55f);
            hintPill.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            UiKit.CreateTmp(hintPill, "HintTxt", "DRAG TO MERGE!", 22f, FontStyles.Bold, Palette.UiTextPrimary,
                Vector2.zero, new Vector2(330f, 40f));

            var fingerImg = UiKit.CreateIconImage(_fingerGuideRoot, "FingerRing", SpriteFactory.GetGlowingRingSprite(Palette.AccentGold),
                new Vector2(0f, 22f), new Vector2(72f, 72f));
            _fingerPointer = fingerImg.rectTransform;
            UiKit.CreateIconImage(_fingerPointer, "FingerHand", SpriteFactory.GetHandPointerIcon(),
                new Vector2(6f, -14f), new Vector2(56f, 56f), Color.white);
            _fingerGuideRoot.gameObject.SetActive(false);

            return panel;
        }

        private RectTransform BuildToastPanel(RectTransform root)
        {
            var toast = UiKit.CreateGlassPanel(root, "DiscoveryToast", new Vector2(0.5f, 1f),
                new Vector2(920f, 82f),
                new Color(0.10f, 0.15f, 0.30f, 0.92f),
                new Color(0.04f, 0.07f, 0.16f, 0.96f),
                Palette.AccentGold, new Color(1f, 0.92f, 0.58f, 0.55f), 24, withShadow: true, shadowAlpha: 0.45f);
            toast.anchoredPosition = new Vector2(0f, -418f);
            toast.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            _toastIconImg = UiKit.CreateIconImage(toast, "ToastIcon", null, new Vector2(-390f, 0f), new Vector2(72f, 72f));
            _toastTitleText = UiKit.CreateTmp(toast, "ToastTitle", "DISCOVERED: EARTH", 23f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(42f, 19f), new Vector2(740f, 30f), TextAlignmentOptions.Left);
            _toastFactText = UiKit.CreateTmp(toast, "ToastFact", "Fact text", 18f, FontStyles.Normal, Palette.UiTextPrimary,
                new Vector2(42f, -15f), new Vector2(740f, 42f), TextAlignmentOptions.Left);
            _toastFactText.textWrappingMode = TextWrappingModes.Normal;

            toast.gameObject.SetActive(false);
            return toast;
        }

        private RectTransform BuildPausePanel(RectTransform root)
        {
            var panel = UiKit.CreatePanel(root, "PauseModal", Vector2.zero, Vector2.one, new Color(0.01f, 0.02f, 0.07f, 0.80f));
            var card = UiKit.CreateGlassPanel(panel, "PauseCard", new Vector2(0.5f, 0.5f),
                new Vector2(890f, 1140f),
                new Color(0.09f, 0.14f, 0.30f, 0.92f),
                new Color(0.035f, 0.055f, 0.145f, 0.96f),
                new Color(0.22f, 0.74f, 0.97f, 0.40f),
                new Color(0.70f, 0.95f, 1f, 0.48f), 38, withShadow: true, shadowAlpha: 0.55f);

            var iconTile = UiKit.CreateGlassPanel(card, "SettingsIconTile", new Vector2(0.5f, 0.5f), new Vector2(96f, 96f),
                new Color(0.08f, 0.24f, 0.40f, 0.90f), new Color(0.04f, 0.12f, 0.24f, 0.96f),
                Palette.NeonCyan, new Color(0.75f, 0.96f, 1f, 0.55f), 26);
            iconTile.anchoredPosition = new Vector2(0f, 495f);
            UiKit.CreateIconImage(iconTile, "SettingsGearBig", SpriteFactory.GetGearIconSprite(),
                Vector2.zero, new Vector2(58f, 58f), Palette.NeonCyan);
            UiKit.CreateTmp(card, "PauseHeading", "SETTINGS", 42f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(0f, 422f), new Vector2(760f, 54f));

            // Music: glass row + toggle + slider
            var musicRow = UiKit.CreateGlassPanel(card, "MusicRowGlass", new Vector2(0.5f, 0.5f), new Vector2(800f, 78f),
                new Color(0.06f, 0.10f, 0.22f, 0.76f), new Color(0.03f, 0.05f, 0.14f, 0.84f),
                new Color(0.58f, 0.77f, 1f, 0.16f), new Color(1f, 1f, 1f, 0.22f), 22);
            musicRow.anchoredPosition = new Vector2(0f, 345f);
            UiKit.CreateIconImage(musicRow, "MusicIcon", SpriteFactory.GetMusicNoteIcon(),
                new Vector2(-345f, 0f), new Vector2(50f, 50f), Palette.SuccessMint);
            var musicBtn = UiKit.CreateGlassButton(musicRow, "MusicToggleBtn", "ON",
                Palette.Hex("#34D399"), Palette.Hex("#059669"), new Color(0.65f, 1f, 0.85f, 0.5f), Palette.SpaceDeep,
                new Vector2(-245f, 0f), new Vector2(126f, 54f), () =>
                {
                    AudioManager.Instance?.ToggleMusicMuted();
                    AudioManager.Instance?.PlayUiClick();
                    RefreshStaticLabels();
                }, 22f, 18);
            _musicMuteBtnLabel = musicBtn.GetComponentInChildren<TextMeshProUGUI>();
            _musicSlider = UiKit.CreateSlider(musicRow, "MusicSlider", new Vector2(95f, 0f), new Vector2(450f, 26f),
                v => AudioManager.Instance?.SetMusicVolume(v));

            // SFX: glass row + slider
            var sfxRow = UiKit.CreateGlassPanel(card, "SfxRowGlass", new Vector2(0.5f, 0.5f), new Vector2(800f, 78f),
                new Color(0.06f, 0.10f, 0.22f, 0.76f), new Color(0.03f, 0.05f, 0.14f, 0.84f),
                new Color(0.58f, 0.77f, 1f, 0.16f), new Color(1f, 1f, 1f, 0.22f), 22);
            sfxRow.anchoredPosition = new Vector2(0f, 255f);
            UiKit.CreateIconImage(sfxRow, "SfxIcon", SpriteFactory.GetSpeakerIcon(),
                new Vector2(-345f, 0f), new Vector2(50f, 50f), Palette.NeonCyan);
            _sfxSlider = UiKit.CreateSlider(sfxRow, "SfxSlider", new Vector2(52f, 0f), new Vector2(536f, 26f),
                v => AudioManager.Instance?.SetSfxVolume(v));

            // Haptics: glass row + toggle
            var hapRow = UiKit.CreateGlassPanel(card, "HapticsRowGlass", new Vector2(0.5f, 0.5f), new Vector2(800f, 78f),
                new Color(0.06f, 0.10f, 0.22f, 0.76f), new Color(0.03f, 0.05f, 0.14f, 0.84f),
                new Color(0.58f, 0.77f, 1f, 0.16f), new Color(1f, 1f, 1f, 0.22f), 22);
            hapRow.anchoredPosition = new Vector2(0f, 165f);
            UiKit.CreateIconImage(hapRow, "HapticsIcon", SpriteFactory.GetVibrationIcon(),
                new Vector2(-345f, 0f), new Vector2(50f, 50f), Palette.NeonCyan);
            UiKit.CreateTmp(hapRow, "HapticsLbl", "HAPTIC FEEDBACK", 22f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(-130f, 0f), new Vector2(300f, 40f), TextAlignmentOptions.Left);
            var hapBtn = UiKit.CreateGlassButton(hapRow, "HapticsToggleBtn", "ON",
                new Color(0.11f, 0.20f, 0.38f, 0.90f), new Color(0.05f, 0.09f, 0.20f, 0.94f),
                Palette.NeonCyan, Palette.NeonCyan,
                new Vector2(215f, 0f), new Vector2(230f, 54f), () =>
                {
                    if (AudioManager.Instance == null) return;
                    AudioManager.Instance.SetHapticsEnabled(!AudioManager.Instance.HapticsEnabled);
                    AudioManager.Instance.PlayUiClick();
                    RefreshStaticLabels();
                }, 23f, 18);
            _hapticsBtnLabel = hapBtn.GetComponentInChildren<TextMeshProUGUI>();

            // Theme Switcher with neon highlight outer rim + sleek inner glass surface
            UiKit.CreateTmp(card, "ThemePickLabel", "WORLD THEME", 23f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 94f), new Vector2(680f, 32f));

            var themeDefs = new (string id, string label, string iconPath, Color accent, float x)[]
            {
                ("planets", "PLANETS", "Cosmic/planet_5", Palette.NeonCyan, -245f),
                ("fruits", "FRUITS", "Cosmic/Fruits/fruit_2", Palette.SuccessMint, 0f),
                ("ocean", "OCEAN", "Cosmic/Ocean/ocean_6", Palette.IceBlue, 245f)
            };
            for (int i = 0; i < themeDefs.Length; i++)
            {
                var td = themeDefs[i];
                var slot = UiKit.CreateNeonBorderPanel(card, $"Switch_{td.id}", new Vector2(0.5f, 0.5f),
                    new Vector2(224f, 94f), new Color(0.05f, 0.08f, 0.18f, 0.94f), td.accent, 22);
                slot.anchoredPosition = new Vector2(td.x, 22f);
                _themeCardBorders[i] = slot.GetComponent<UnityEngine.UI.Image>();
                UiKit.CreateGlassPanel(slot, "InnerGlass", new Vector2(0.5f, 0.5f), new Vector2(216f, 86f),
                    new Color(0.12f, 0.18f, 0.36f, 0.65f), new Color(0.04f, 0.06f, 0.15f, 0.85f),
                    new Color(1f, 1f, 1f, 0.10f), new Color(1f, 1f, 1f, 0.25f), 20);

                var tBtn = slot.gameObject.AddComponent<UnityEngine.UI.Button>();
                tBtn.targetGraphic = _themeCardBorders[i];
                UiKit.AttachSpringPress(slot.gameObject, 0.94f);
                string capturedId = td.id;
                tBtn.onClick.AddListener(() => SwitchThemeFromSettings(capturedId));

                Sprite previewSp = Resources.Load<Sprite>(td.iconPath) ?? SpriteFactory.GetStarSprite();
                UiKit.CreateIconImage(slot, "ThemeOrb", previewSp, new Vector2(-66f, 0f), new Vector2(56f, 56f));
                UiKit.CreateTmp(slot, "ThemeLbl", td.label, 19f, FontStyles.Bold, Palette.UiTextPrimary,
                    new Vector2(28f, 0f), new Vector2(124f, 40f), TextAlignmentOptions.Left);

                var lockImg = UiKit.CreateIconImage(slot, "ThemeLock", SpriteFactory.GetLockIcon(),
                    new Vector2(82f, 24f), new Vector2(30f, 30f), Palette.AccentGold);
                _themeLockIcons[i] = lockImg.gameObject;
                _themeLockIcons[i].SetActive(false);
            }

            // VIP with crown icon
            var vipSettingsBtn = UiKit.CreateTactile3DButton(card, "SettingsVipBtn", "GO VIP",
                Palette.Hex("#A855F7"), Palette.Hex("#6B21A8"), Palette.Hex("#4C1D95"),
                new Color(0.85f, 0.70f, 1f, 0.5f), Palette.FeverGold,
                new Vector2(0f, -84f), new Vector2(620f, 78f), () =>
                {
                    _pausePanel.gameObject.SetActive(false);
                    OpenVipModal();
                }, 28f, withSheen: false);
            UiKit.CreateIconImage(vipSettingsBtn.GetComponent<RectTransform>(), "VipCrown", SpriteFactory.GetCrownIcon(),
                new Vector2(-220f, 0f), new Vector2(46f, 46f));

            // Continue 3D Tactile CTA
            var resumeBtn = UiKit.CreateTactile3DButton(card, "ResumeButton", "CONTINUE",
                Palette.Hex("#34D399"), Palette.Hex("#059669"), Palette.Hex("#047857"),
                new Color(0.43f, 0.95f, 0.75f, 0.65f), Palette.SpaceDeep,
                new Vector2(0f, -210f), new Vector2(620f, 108f), () =>
                {
                    _pausePanel.gameObject.SetActive(false);
                    if (GameManager.Instance != null && GameManager.Instance.State == GameState.Paused)
                        GameManager.Instance.ResumeRun();
                }, 34f, withSheen: false);
            UiKit.CreateIconImage(resumeBtn.GetComponent<RectTransform>(), "ResumeArrow", SpriteFactory.GetPlayArrowIcon(),
                new Vector2(-220f, 0f), new Vector2(44f, 44f), Palette.SpaceDeep);

            // Restart & Home smooth glass buttons
            var restartBtn = UiKit.CreateGlassButton(card, "PauseRestartButton", "RESTART",
                new Color(0.16f, 0.25f, 0.46f, 0.90f), new Color(0.08f, 0.13f, 0.28f, 0.95f),
                new Color(0.58f, 0.77f, 1f, 0.30f), Palette.UiTextPrimary,
                new Vector2(-162f, -352f), new Vector2(294f, 84f), () =>
                {
                    _pausePanel.gameObject.SetActive(false);
                    GameManager.Instance?.RestartRun();
                }, 25f, 24);
            UiKit.CreateIconImage(restartBtn.GetComponent<RectTransform>(), "RestartIcon", SpriteFactory.GetRefreshIcon(),
                new Vector2(-100f, 0f), new Vector2(36f, 36f));

            var homeBtn = UiKit.CreateGlassButton(card, "PauseHomeButton", "HOME",
                new Color(0.12f, 0.18f, 0.35f, 0.90f), new Color(0.05f, 0.08f, 0.18f, 0.95f),
                new Color(0.58f, 0.77f, 1f, 0.24f), Palette.UiTextPrimary,
                new Vector2(162f, -352f), new Vector2(294f, 84f), () =>
                {
                    _pausePanel.gameObject.SetActive(false);
                    GameManager.Instance?.ReturnToTitle();
                }, 25f, 24);
            UiKit.CreateIconImage(homeBtn.GetComponent<RectTransform>(), "HomeIcon", SpriteFactory.GetHomeIcon(),
                new Vector2(-94f, 0f), new Vector2(36f, 36f));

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
            var panel = UiKit.CreatePanel(root, "GameOverModal", Vector2.zero, Vector2.one, new Color(0.01f, 0.02f, 0.07f, 0.80f));
            var card = UiKit.CreateGlassPanel(panel, "EndedCard", new Vector2(0.5f, 0.5f),
                new Vector2(860f, 900f),
                new Color(0.11f, 0.12f, 0.28f, 0.92f),
                new Color(0.04f, 0.05f, 0.14f, 0.96f),
                new Color(1.0f, 0.30f, 0.43f, 0.48f),
                new Color(1f, 0.72f, 0.78f, 0.50f), 38, withShadow: true, shadowAlpha: 0.55f);

            var tagPill = UiKit.CreateGlassPanel(card, "EndKicker", new Vector2(0.5f, 0.5f), new Vector2(240f, 38f),
                new Color(0.32f, 0.08f, 0.14f, 0.85f), new Color(0.18f, 0.04f, 0.08f, 0.92f),
                Palette.DangerRed, new Color(1f, 0.7f, 0.75f, 0.4f), 18);
            tagPill.anchoredPosition = new Vector2(0f, 386f);
            UiKit.CreateTmp(tagPill, "TagTxt", "RUN SUMMARY", 18f, FontStyles.Bold, Palette.DangerRed, Vector2.zero, new Vector2(220f, 30f));

            _endedHeadingText = UiKit.CreateTmp(card, "EndedHeading", "JAR FULL!", 54f, FontStyles.Bold, Palette.DangerRed,
                new Vector2(0f, 316f), new Vector2(720f, 70f));

            _endedNewBestBadge = UiKit.CreateTmp(card, "NewBestBadge", "NEW HIGH SCORE!", 26f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 246f), new Vector2(540f, 40f));

            var statsGlass = UiKit.CreateGlassPanel(card, "EndedStatsBox", new Vector2(0.5f, 0.5f), new Vector2(720f, 160f),
                new Color(0.05f, 0.08f, 0.18f, 0.82f), new Color(0.025f, 0.045f, 0.11f, 0.90f),
                new Color(0.58f, 0.77f, 1f, 0.20f), new Color(1f, 1f, 1f, 0.25f), 26);
            statsGlass.anchoredPosition = new Vector2(0f, 138f);
            _endedScoreText = UiKit.CreateTmp(statsGlass, "EndedScore", "POINTS: 0", 44f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(0f, 26f), new Vector2(680f, 56f));
            _endedBestText = UiKit.CreateTmp(statsGlass, "EndedBest", "BEST: 0", 28f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, -34f), new Vector2(680f, 42f));

            _reviveButton = UiKit.CreateGlassButton(card, "ReviveButton", "REVIVE (WATCH AD)",
                Palette.FeverGold, Palette.WarnAmber, Palette.AccentGold, Palette.SpaceDeep,
                new Vector2(0f, -26f), new Vector2(620f, 106f), OnRevivePressed, 30f, 28);
            _reviveBtnLabel = _reviveButton.GetComponentInChildren<TextMeshProUGUI>();

            UiKit.CreateTactile3DButton(card, "PlayAgainButton", "PLAY AGAIN",
                Palette.Hex("#34D399"), Palette.Hex("#059669"), Palette.Hex("#047857"),
                new Color(0.43f, 0.95f, 0.75f, 0.65f), Palette.SpaceDeep,
                new Vector2(0f, -166f), new Vector2(620f, 108f), () =>
                {
                    StartCoroutine(TransitionAndRun(() => GameManager.Instance?.RestartRun()));
                }, 32f, withSheen: false);

            UiKit.CreateGlassButton(card, "EndedHomeButton", "HOME SCREEN",
                new Color(0.12f, 0.18f, 0.35f, 0.90f), new Color(0.05f, 0.08f, 0.18f, 0.95f),
                new Color(0.58f, 0.77f, 1f, 0.26f), Palette.UiTextPrimary,
                new Vector2(0f, -312f), new Vector2(420f, 84f), () => GameManager.Instance?.ReturnToTitle(), 26f, 24);

            panel.gameObject.SetActive(false);
            return panel;
        }

        private RectTransform BuildLevelCompletePanel(RectTransform root)
        {
            var panel = UiKit.CreatePanel(root, "LevelCompleteModal", Vector2.zero, Vector2.one, new Color(0.01f, 0.02f, 0.07f, 0.80f));
            var card = UiKit.CreateGlassPanel(panel, "LevelWinCard", new Vector2(0.5f, 0.5f),
                new Vector2(880f, 940f),
                new Color(0.09f, 0.14f, 0.30f, 0.92f),
                new Color(0.035f, 0.055f, 0.145f, 0.96f),
                new Color(0.98f, 0.75f, 0.14f, 0.48f),
                new Color(1f, 0.92f, 0.60f, 0.55f), 38, withShadow: true, shadowAlpha: 0.55f);

            var pill = UiKit.CreateGlassPanel(card, "WinBadge", new Vector2(0.5f, 0.5f), new Vector2(280f, 38f),
                new Color(0.04f, 0.32f, 0.24f, 0.88f), new Color(0.02f, 0.18f, 0.14f, 0.94f),
                Palette.SuccessMint, new Color(0.65f, 1f, 0.88f, 0.5f), 18);
            pill.anchoredPosition = new Vector2(0f, 405f);
            UiKit.CreateTmp(pill, "WinBadgeTxt", "MISSION ACCOMPLISHED", 18f, FontStyles.Bold, Palette.SuccessMint, Vector2.zero, new Vector2(260f, 30f));

            _winBannerText = UiKit.CreateTmp(card, "WinBanner", "LEVEL COMPLETE!", 52f, FontStyles.Bold, Palette.SuccessMint,
                new Vector2(0f, 338f), new Vector2(780f, 70f));

            _winTitleText = UiKit.CreateTmp(card, "WinSub", "LEVEL 1: FIRST ORBIT", 28f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(0f, 270f), new Vector2(740f, 42f));

            float[] starX = { -155f, 0f, 155f };
            for (int i = 0; i < 3; i++)
            {
                _winStarImages[i] = UiKit.CreateIconImage(card, $"WinStar_{i}", SpriteFactory.GetStarSprite(),
                    new Vector2(starX[i], 150f), new Vector2(130f, 130f));
            }

            var rewardPill = UiKit.CreateGlassPanel(card, "WinRewardPill", new Vector2(0.5f, 0.5f), new Vector2(540f, 64f),
                new Color(0.18f, 0.15f, 0.07f, 0.86f), new Color(0.08f, 0.06f, 0.03f, 0.94f),
                Palette.AccentGold, new Color(1f, 0.92f, 0.6f, 0.45f), 26);
            rewardPill.anchoredPosition = new Vector2(0f, 22f);
            _winRewardText = UiKit.CreateTmp(rewardPill, "WinCoins", "+50 COINS EARNED!", 34f, FontStyles.Bold, Palette.AccentGold,
                Vector2.zero, new Vector2(510f, 52f));

            _winFactText = UiKit.CreateTmp(card, "WinFact", "", 23f, FontStyles.Normal, Palette.UiTextMuted,
                new Vector2(0f, -68f), new Vector2(740f, 88f));
            _winFactText.textWrappingMode = TextWrappingModes.Normal;

            var nextBtn = UiKit.CreateTactile3DButton(card, "NextLevelBtn", "NEXT LEVEL",
                Palette.Hex("#34D399"), Palette.Hex("#059669"), Palette.Hex("#047857"),
                new Color(0.43f, 0.95f, 0.75f, 0.65f), Palette.SpaceDeep,
                new Vector2(0f, -196f), new Vector2(620f, 114f), () =>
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
                }, 36f, withSheen: false);
            _winNextBtnLabel = nextBtn.GetComponentInChildren<TextMeshProUGUI>();

            UiKit.CreateGlassButton(card, "WinHomeBtn", "HOME MENU",
                new Color(0.12f, 0.18f, 0.35f, 0.90f), new Color(0.05f, 0.08f, 0.18f, 0.95f),
                new Color(0.58f, 0.77f, 1f, 0.26f), Palette.UiTextPrimary,
                new Vector2(0f, -342f), new Vector2(390f, 84f), () => GameManager.Instance?.ReturnToTitle(), 26f, 24);

            panel.gameObject.SetActive(false);
            return panel;
        }

        private RectTransform BuildVipPanel(RectTransform root)
        {
            var panel = UiKit.CreatePanel(root, "VipModal", Vector2.zero, Vector2.one, new Color(0.01f, 0.02f, 0.07f, 0.80f));
            var card = UiKit.CreateGlassPanel(panel, "VipCard", new Vector2(0.5f, 0.5f),
                new Vector2(880f, 960f),
                new Color(0.12f, 0.11f, 0.28f, 0.94f),
                new Color(0.04f, 0.05f, 0.14f, 0.97f),
                new Color(0.98f, 0.75f, 0.14f, 0.48f),
                new Color(1f, 0.92f, 0.65f, 0.55f), 38, withShadow: true, shadowAlpha: 0.55f);

            var crownTile = UiKit.CreateGlassPanel(card, "VipModalCrown", new Vector2(0.5f, 0.5f), new Vector2(116f, 116f),
                Palette.FeverGold, Palette.WarnAmber, Palette.AccentGold, Color.white, 30);
            crownTile.anchoredPosition = new Vector2(0f, 386f);
            UiKit.CreateIconImage(crownTile, "Crown", SpriteFactory.GetCrownIcon(), Vector2.zero, new Vector2(72f, 72f), Palette.SpaceDeep);

            UiKit.CreateTmp(card, "VipTitle", "COSMOS VIP PASS", 48f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 290f), new Vector2(740f, 64f));

            _vipStatusText = UiKit.CreateTmp(card, "VipStatus", "Unlock the complete family arcade experience!", 25f, FontStyles.Normal, Palette.UiTextPrimary,
                new Vector2(0f, 224f), new Vector2(740f, 44f));

            var perksBox = UiKit.CreateGlassPanel(card, "VipPerksGlass", new Vector2(0.5f, 0.5f), new Vector2(760f, 265f),
                new Color(0.05f, 0.08f, 0.18f, 0.80f), new Color(0.03f, 0.04f, 0.11f, 0.90f),
                new Color(0.58f, 0.77f, 1f, 0.18f), new Color(1f, 1f, 1f, 0.24f), 26);
            perksBox.anchoredPosition = new Vector2(0f, 52f);
            UiKit.CreateTmp(perksBox, "VipPerks",
                "•  Zero Forced Ads (Interrupt-Free Play)\n" +
                "•  Unlimited Power-Ups (No Coin Cost!)\n" +
                "•  All 30 Adventure Levels & Worlds Unlocked\n" +
                "•  Instant Revive Without Ads",
                26f, FontStyles.Normal, Palette.UiTextPrimary,
                new Vector2(24f, 0f), new Vector2(690f, 235f), TextAlignmentOptions.Left);

            var subBtn = UiKit.CreateTactile3DButton(card, "SubscribeVipButton", "GET VIP - $2.99 / MO",
                Palette.FeverGold, Palette.WarnAmber, Palette.Hex("#B45309"), Palette.AccentGold, Palette.SpaceDeep,
                new Vector2(0f, -148f), new Vector2(620f, 110f), OnSubscribeVipPressed, 32f, withSheen: false);
            _vipPriceBtnLabel = subBtn.GetComponentInChildren<TextMeshProUGUI>();

            UiKit.CreateGlassButton(card, "RestoreVipButton", "RESTORE PURCHASES",
                new Color(0.12f, 0.18f, 0.35f, 0.88f), new Color(0.05f, 0.08f, 0.18f, 0.94f),
                new Color(0.58f, 0.77f, 1f, 0.22f), Palette.UiTextMuted,
                new Vector2(0f, -278f), new Vector2(460f, 76f), OnRestoreVipPressed, 23f, 22);

            UiKit.CreateGlassButton(card, "CloseVipButton", "CLOSE",
                new Color(0.10f, 0.14f, 0.28f, 0.88f), new Color(0.04f, 0.06f, 0.14f, 0.94f),
                new Color(0.58f, 0.77f, 1f, 0.22f), Palette.UiTextPrimary,
                new Vector2(0f, -382f), new Vector2(290f, 76f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    _vipPanel.gameObject.SetActive(false);
                }, 25f, 22);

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

        private RectTransform BuildWarpOverlay(RectTransform root)
        {
            var panel = UiKit.CreatePanel(root, "WarpLaunchOverlay", Vector2.zero, Vector2.one,
                new Color(0.015f, 0.028f, 0.08f, 0.96f));
            panel.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            _warpGroup = panel.gameObject.AddComponent<CanvasGroup>();
            _warpGroup.alpha = 0f;

            UiKit.CreateIconImage(panel, "WarpGlow", SpriteFactory.GetSoftGlowSprite(),
                new Vector2(0f, 110f), new Vector2(380f, 380f), new Color(0.22f, 0.74f, 0.97f, 0.36f));
            UiKit.CreateIconImage(panel, "WarpRingOuter", SpriteFactory.GetThinOrbitRingSprite(),
                new Vector2(0f, 110f), new Vector2(280f, 280f), new Color(0.22f, 0.74f, 0.97f, 0.35f));
            _warpOrbImg = UiKit.CreateIconImage(panel, "WarpOrb", SpriteFactory.GetStarSprite(),
                new Vector2(0f, 110f), new Vector2(184f, 184f), Color.white);

            UiKit.CreateTmp(panel, "WarpKicker", "ENGAGING WARP DRIVE...", 22f, FontStyles.Bold, Palette.NeonCyan,
                new Vector2(0f, -75f), new Vector2(680f, 34f));
            _warpTitleText = UiKit.CreateTmp(panel, "WarpTitle", "LEVEL 1", 46f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(0f, -134f), new Vector2(780f, 58f));
            _warpSubText = UiKit.CreateTmp(panel, "WarpSub", "TARGET: MARS", 26f, FontStyles.Bold, Palette.UiTextMuted,
                new Vector2(0f, -184f), new Vector2(780f, 38f));

            var track = UiKit.CreateRoundedPanel(panel, "WarpBarTrack", new Vector2(0.5f, 0.5f),
                new Vector2(480f, 14f), new Color(0.08f, 0.14f, 0.28f, 0.95f), 7);
            track.anchoredPosition = new Vector2(0f, -248f);
            _warpProgressFill = UiKit.CreateRoundedPanel(track, "WarpBarFill", new Vector2(0f, 0.5f),
                new Vector2(0f, 14f), Palette.SuccessMint, 7);
            _warpProgressFill.pivot = new Vector2(0f, 0.5f);
            _warpProgressFill.anchoredPosition = Vector2.zero;

            panel.gameObject.SetActive(false);
            return panel;
        }

        private void LaunchLevelWithWarp(int levelNum, string title, string sub, Sprite orbSprite)
        {
            StartCoroutine(LaunchWithWarpRoutine(title, sub, orbSprite, () => GameManager.Instance?.StartLevel(levelNum)));
        }

        private void LaunchEndlessWithWarp(string themeId, string title, string sub, Sprite orbSprite)
        {
            StartCoroutine(LaunchWithWarpRoutine(title, sub, orbSprite, () => GameManager.Instance?.StartEndless(themeId)));
        }

        private IEnumerator LaunchWithWarpRoutine(string title, string sub, Sprite orbSprite, System.Action action)
        {
            if (_warpOverlay == null || _warpGroup == null)
            {
                yield return TransitionAndRun(action);
                yield break;
            }

            _warpTitleText.text = string.IsNullOrEmpty(title) ? "COSMOS MERGE" : title;
            _warpSubText.text = string.IsNullOrEmpty(sub) ? "DEEP SPACE LAUNCH" : sub;
            _warpOrbImg.sprite = orbSprite != null ? orbSprite : SpriteFactory.GetStarSprite();
            _warpProgressFill.sizeDelta = new Vector2(0f, 14f);
            _warpOverlay.gameObject.SetActive(true);
            _warpOverlay.SetAsLastSibling();

            yield return Ease.Tween(0.14f, t => _warpGroup.alpha = t, Ease.OutCubic, unscaled: true);
            yield return Ease.Tween(0.36f, t =>
            {
                _warpProgressFill.sizeDelta = new Vector2(480f * t, 14f);
                _warpOrbImg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -t * 28f);
                float pulse = 1f + Mathf.Sin(t * Mathf.PI) * 0.08f;
                _warpOrbImg.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
            }, Ease.OutCubic, unscaled: true);

            action?.Invoke();

            yield return Ease.Tween(0.16f, t => _warpGroup.alpha = 1f - t, Ease.OutCubic, unscaled: true);
            _warpOverlay.gameObject.SetActive(false);
        }

        private void ShowModalPanel(RectTransform modalPanel)
        {
            if (modalPanel == null) return;
            modalPanel.gameObject.SetActive(true);
            if (!gameObject.activeInHierarchy) return;
            StartCoroutine(AnimateModalInRoutine(modalPanel));
        }

        private IEnumerator AnimateModalInRoutine(RectTransform modalPanel)
        {
            var cg = modalPanel.GetComponent<CanvasGroup>();
            if (cg == null) cg = modalPanel.gameObject.AddComponent<CanvasGroup>();
            RectTransform card = null;
            for (int i = modalPanel.childCount - 1; i >= 0; i--)
            {
                var ch = modalPanel.GetChild(i) as RectTransform;
                if (ch != null && !ch.name.EndsWith("_Shadow")) { card = ch; break; }
            }
            cg.alpha = 0.78f;
            if (card != null) card.localScale = Vector3.one * 0.94f;
            yield return Ease.Tween(0.18f, t =>
            {
                cg.alpha = Mathf.Lerp(0.78f, 1f, t);
                if (card != null)
                {
                    float s = Mathf.LerpUnclamped(0.94f, 1f, Ease.OutBack(t));
                    card.localScale = new Vector3(s, s, 1f);
                }
            }, Ease.OutCubic, unscaled: true);
            cg.alpha = 1f;
            if (card != null) card.localScale = Vector3.one;
        }

        private void HandleStateChanged(GameState state)
        {
            _titlePanel.gameObject.SetActive(state == GameState.Title);
            _hudPanel.gameObject.SetActive(state != GameState.Title);
            if (state == GameState.Paused) ShowModalPanel(_pausePanel); else _pausePanel.gameObject.SetActive(false);
            if (state == GameState.Ended) ShowModalPanel(_endedPanel); else _endedPanel.gameObject.SetActive(false);
            if (state == GameState.LevelComplete) ShowModalPanel(_levelWinPanel); else _levelWinPanel.gameObject.SetActive(false);

            if (state != GameState.Title)
                _modals?.CloseAllSilent();
            else
                _homeHub?.RefreshAll();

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

                MonetizationCoordinator.Instance?.TryShowInterstitialOnLevelComplete();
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
            if (GameManager.Instance != null && GameManager.Instance.Mode == GameMode.Endless)
            {
                if (_hudGoalValue != null) _hudGoalValue.text = "";
                if (_hudBannerGoalText != null) _hudBannerGoalText.text = $"BEST {best}";
            }

            if (_scoreAnimRoutine != null) StopCoroutine(_scoreAnimRoutine);
            if (score <= _displayedScore || Mathf.Abs(score - _displayedScore) > 400)
            {
                _displayedScore = score;
                if (_hudPrimaryValue != null) _hudPrimaryValue.text = score.ToString();
            }
            else
            {
                _scoreAnimRoutine = StartCoroutine(AnimateScoreRoutine(_displayedScore, score));
            }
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
                _queueImages[i].color = new Color(1f, 1f, 1f, i == 0 ? 1f : (i == 1 ? 0.82f : 0.60f));
            }
        }

        private void HandleFeverChanged(bool active)
        {
            if (_hudFeverBadge != null)
                _hudFeverBadge.SetActive(active);
            var gm = GameManager.Instance;
            HandleComboChanged(gm != null ? gm.ComboCount : 0, active);
        }

        private void HandleComboChanged(int comboCount, bool feverActive)
        {
            for (int i = 0; i < _feverSegments.Length; i++)
            {
                if (_feverSegments[i] == null) continue;
                bool lit = feverActive || comboCount >= (i + 1);
                if (!lit)
                    _feverSegments[i].color = new Color(1f, 1f, 1f, 0.14f);
                else if (feverActive)
                    _feverSegments[i].color = Palette.FeverGold;
                else if (comboCount >= 2)
                    _feverSegments[i].color = Palette.WarnAmber;
                else
                    _feverSegments[i].color = Palette.NeonCyan;
            }
        }

        private void OnSwapQueuePressed()
        {
            if (GameManager.Instance != null && GameManager.Instance.TrySwapHeldWithNext())
                StartCoroutine(PulseQueueSwapRoutine());
        }

        private IEnumerator PulseQueueSwapRoutine()
        {
            if (_queueImages[0] == null) yield break;
            var rt = _queueImages[0].rectTransform;
            yield return Ease.Tween(0.18f, t =>
            {
                float s = 1f + Mathf.Sin(t * Mathf.PI) * 0.24f;
                rt.localScale = new Vector3(s, s, 1f);
            }, Ease.OutBack, unscaled: true);
            rt.localScale = Vector3.one;
        }

        private void HandleTimerChanged(float secondsRemaining)
        {
            if (_hudTimerText == null) return;
            var gm = GameManager.Instance;
            if (gm == null) return;

            if (gm.HasActiveTimer)
            {
                if (_hudModeIcon != null) _hudModeIcon.sprite = SpriteFactory.GetClockIcon();
                int totalSec = Mathf.CeilToInt(secondsRemaining);
                int mins = totalSec / 60;
                int secs = totalSec % 60;
                _hudTimerText.text = $"{mins:00}:{secs:00}";
                _hudTimerText.color = totalSec <= 10 ? Palette.DangerRed : (totalSec <= 25 ? Palette.WarnAmber : Palette.SuccessMint);
                if (_hudModeIcon != null) _hudModeIcon.color = _hudTimerText.color;
            }
            else if (gm.Mode == GameMode.AdventureLevel && gm.DropsRemaining >= 0)
            {
                if (_hudModeIcon != null) _hudModeIcon.sprite = SpriteFactory.GetDropOrbIcon();
                int left = gm.DropsRemaining;
                _hudTimerText.text = $"{left} DROPS";
                _hudTimerText.color = left <= 3 ? Palette.DangerRed : (left <= 6 ? Palette.WarnAmber : Palette.NeonCyan);
                if (_hudModeIcon != null) _hudModeIcon.color = _hudTimerText.color;
            }
            else
            {
                if (_hudModeIcon != null)
                {
                    _hudModeIcon.sprite = SpriteFactory.GetClockIcon();
                    _hudModeIcon.color = Palette.NeonCyan;
                }
                _hudTimerText.text = gm.Mode == GameMode.Endless ? "ENDLESS" : "RELAXED";
                _hudTimerText.color = Palette.NeonCyan;
            }

            RefreshEmergencyBoosterButton();
        }

        private void HandleLevelProgressChanged()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.ActiveTheme == null) return;

            if (gm.Mode == GameMode.AdventureLevel && gm.ActiveLevel != null)
            {
                var lvl = gm.ActiveLevel;
                if (_hudLvlStarImg != null) _hudLvlStarImg.gameObject.SetActive(true);
                if (_hudEndlessInfImg != null) _hudEndlessInfImg.gameObject.SetActive(false);
                _hudPrimaryLabel.text = lvl.levelNumber.ToString();
                _hudGoalLabel.text = "";

                if (lvl.objectiveKind == ObjectiveKind.MeltCryoIce)
                {
                    var iceSp = SpriteFactory.GetIceCrystalIcon();
                    _hudGoalIcon.sprite = iceSp;
                    _hudGoalIcon.color = Palette.IceBlue;
                    _hudGoalValue.text = $"{gm.LevelTargetsReached}/{lvl.targetCount}";
                    if (_hudBannerGoalIcon != null)
                    {
                        _hudBannerGoalIcon.sprite = iceSp;
                        _hudBannerGoalIcon.color = Palette.IceBlue;
                    }
                    if (_hudBannerGoalText != null)
                        _hudBannerGoalText.text = $"ICE {gm.LevelTargetsReached}/{lvl.targetCount}";
                }
                else
                {
                    var tier = gm.ActiveTheme.GetTier(lvl.targetTierIndex);
                    Sprite sp = SpriteFactory.GetTierSprite(gm.ActiveTheme.themeId, tier);
                    _hudGoalIcon.sprite = sp;
                    _hudGoalIcon.color = Color.white;
                    bool dual = lvl.objectiveKind == ObjectiveKind.DualTarget && lvl.secondaryTierIndex >= 0;
                    _hudGoalValue.text = dual
                        ? $"{gm.LevelTargetsReached}/{lvl.targetCount}+"
                        : $"{gm.LevelTargetsReached}/{lvl.targetCount}";

                    if (_hudBannerGoalIcon != null)
                    {
                        _hudBannerGoalIcon.sprite = sp;
                        _hudBannerGoalIcon.color = Color.white;
                    }
                    if (_hudBannerGoalText != null)
                    {
                        _hudBannerGoalText.text = dual
                            ? $"{gm.LevelTargetsReached}/{lvl.targetCount}  •  {gm.SecondaryTargetsReached}/{lvl.secondaryTargetCount}"
                            : $"{gm.LevelTargetsReached}/{lvl.targetCount}";
                    }
                }
                _hudDropsText.text = "";
            }
            else
            {
                if (_hudLvlStarImg != null) _hudLvlStarImg.gameObject.SetActive(false);
                if (_hudEndlessInfImg != null) _hudEndlessInfImg.gameObject.SetActive(true);
                _hudPrimaryLabel.text = "";
                _hudGoalLabel.text = "";
                _hudGoalValue.text = "";
                _hudGoalIcon.sprite = SpriteFactory.GetStarSprite();
                _hudGoalIcon.color = Palette.AccentGold;
                _hudDropsText.text = "";

                if (_hudBannerGoalIcon != null)
                {
                    var topTier = gm.ActiveTheme.GetTier(gm.ActiveTheme.MaxTierIndex);
                    _hudBannerGoalIcon.sprite = SpriteFactory.GetTierSprite(gm.ActiveTheme.themeId, topTier);
                    _hudBannerGoalIcon.color = Color.white;
                }
                if (_hudBannerGoalText != null)
                    _hudBannerGoalText.text = $"BEST {gm.BestScore}";
            }

            if (_bottomThemeLabel != null)
                _bottomThemeLabel.text = "";

            HandleTimerChanged(gm.LevelTimeRemaining);
        }

        private void RefreshEmergencyBoosterButton()
        {
            if (_emergencyBtnGo == null || _emergencyBtnLabel == null) return;
            var gm = GameManager.Instance;
            bool show = gm != null && gm.HasEmergencyBoosterAvailable;
            _emergencyBtnGo.SetActive(show);
            if (!show) return;

            var save = SaveService.Instance;
            bool vip = save != null && save.Data.isVipActive;
            int coins = save != null ? save.Data.coins : 0;
            string actionTxt = gm.HasActiveTimer ? "+20s" : "+5 DROPS";
            string costTxt = vip ? "VIP" : (coins >= 60 ? "60C" : "AD");
            _emergencyBtnLabel.text = $"{actionTxt} ({costTxt})";
        }

        private void OnEmergencyBoosterPressed()
        {
            var gm = GameManager.Instance;
            if (gm == null || !gm.HasEmergencyBoosterAvailable) return;
            AudioManager.Instance?.PlayUiClick();

            var save = SaveService.Instance;
            if (save != null && (save.Data.isVipActive || save.SpendCoins(60)))
            {
                gm.TryEmergencyExtension();
                RefreshStaticLabels();
                return;
            }

            MonetizationCoordinator.Instance?.RequestRewarded("emergency_boost", granted =>
            {
                if (granted)
                {
                    gm.TryEmergencyExtension();
                    RefreshStaticLabels();
                }
            });
        }

        private void HandleThemeChanged(ThemeConfig theme)
        {
            if (theme == null) return;
            if (_homeBackdropImg != null)
            {
                string path = theme.themeId == "fruits" ? "Cosmic/FruitsBackdrop"
                    : (theme.themeId == "ocean" ? "Cosmic/OceanBackdrop" : "Cosmic/SpaceBackdrop");
                var sp = Resources.Load<Sprite>(path) ?? Resources.Load<Sprite>("Cosmic/SpaceBackdrop");
                if (sp != null) _homeBackdropImg.sprite = sp;
            }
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

            // Large, easily visible & interactive evolution strip below the jar
            for (int i = 0; i < theme.tiers.Count; i++)
            {
                var tier = theme.tiers[i];
                float iconSize = Mathf.Lerp(50f, 70f, (float)i / Mathf.Max(1, theme.tiers.Count - 1));
                var img = UiKit.CreateIconImage(_evolutionRow, $"Evo_{tier.displayName}",
                    SpriteFactory.GetTierSprite(theme.themeId, tier), Vector2.zero, new Vector2(iconSize, iconSize));
                img.raycastTarget = true;
                var le = img.rectTransform.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = iconSize;
                le.preferredHeight = iconSize;

                var btn = img.gameObject.AddComponent<UnityEngine.UI.Button>();
                btn.transition = Selectable.Transition.None;
                var capturedTier = tier;
                btn.onClick.AddListener(() => OnEvolutionOrbTapped(capturedTier));
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(_evolutionRow);
            _evoWakeUntilTime = Time.unscaledTime + 4.0f;
        }

        private void OnEvolutionOrbTapped(MergeTierData tier)
        {
            if (tier == null) return;
            AudioManager.Instance?.PlayPlanetPoke(tier.tierIndex);
            _evoWakeUntilTime = Time.unscaledTime + 3.5f;
            if (_evoInspectPill != null && _evoInspectText != null)
            {
                _evoInspectText.text = $"#{tier.tierIndex + 1} {tier.displayName.ToUpperInvariant()}  •  {tier.scoreValue} PTS";
                _evoInspectPill.gameObject.SetActive(true);
                _evoInspectHideAt = Time.unscaledTime + 2.4f;
            }
        }

        private void HandleTierDiscovered(MergeTierData tier, bool isFirstEver)
        {
            if (tier == null || GameManager.Instance == null) return;
            _evoWakeUntilTime = Time.unscaledTime + 3.8f;
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ShowToastRoutine(
                SpriteFactory.GetTierSprite(GameManager.Instance.ActiveTheme.themeId, tier),
                (isFirstEver ? "NEW: " : "MERGED: ") + tier.displayName.ToUpperInvariant(),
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
            int prevCoins = save.Data.coins;
            int claimed = save.ClaimDailyBonus();
            if (claimed > 0)
            {
                AudioManager.Instance?.PlayDiscoverySting();
                if (_dailyBtn != null)
                {
                    var rt = _dailyBtn.GetComponent<RectTransform>();
                    SpawnUiTapRipple(_titlePanel, rt.anchoredPosition + new Vector2(0f, _homeTopBar != null ? _homeTopBar.anchoredPosition.y + 820f : 720f), Palette.SuccessMint);
                    SpawnCoinFloatParticle(rt, $"+{claimed} C");
                }
                AnimateHomeCoinsRoll(prevCoins, save.Data.coins);
                RefreshStaticLabels();
            }
        }

        private void OnClaimStarChestPressed()
        {
            AudioManager.Instance?.PlayUiClick();
            var save = SaveService.Instance;
            if (save == null) return;
            int prevCoins = save.Data.coins;
            int claimed = save.ClaimStarChest();
            if (claimed > 0)
            {
                AudioManager.Instance?.PlayDiscoverySting();
                if (_starChestBtn != null)
                    SpawnCoinFloatParticle(_starChestBtn.GetComponent<RectTransform>(), $"+{claimed} C");
                if (_toastRoutine != null) StopCoroutine(_toastRoutine);
                _toastRoutine = StartCoroutine(ShowToastRoutine(
                    SpriteFactory.GetChestIcon(),
                    $"STAR CHEST OPENED (+{claimed} C)",
                    "Every 10 Adventure Stars unlocks bonus cosmic Coins!"));
                AnimateHomeCoinsRoll(prevCoins, save.Data.coins);
                RefreshStaticLabels();
            }
        }

        private void SpawnCoinFloatParticle(RectTransform originRt, string label)
        {
            if (originRt == null || !gameObject.activeInHierarchy) return;
            StartCoroutine(CoinFloatRoutine(originRt, label));
        }

        private IEnumerator CoinFloatRoutine(RectTransform originRt, string label)
        {
            var floatTxt = UiKit.CreateTmp(originRt, "CoinGainPop", label, 30f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 10f), new Vector2(180f, 44f));
            var rt = floatTxt.rectTransform;
            yield return Ease.Tween(0.85f, p =>
            {
                rt.anchoredPosition = new Vector2(0f, Mathf.Lerp(10f, 118f, Ease.OutCubic(p)));
                float s = p < 0.25f ? Mathf.Lerp(0.75f, 1.25f, p / 0.25f) : 1.15f;
                rt.localScale = new Vector3(s, s, 1f);
                var c = Palette.AccentGold;
                c.a = p > 0.65f ? Mathf.Clamp01(1f - (p - 0.65f) / 0.35f) : 1f;
                floatTxt.color = c;
            }, Ease.OutCubic, unscaled: true);
            Destroy(floatTxt.gameObject);
        }

        private void AnimateHomeCoinsRoll(int from, int to)
        {
            if (_coinsAnimRoutine != null) StopCoroutine(_coinsAnimRoutine);
            _coinsAnimRoutine = StartCoroutine(AnimateHomeCoinsRoutine(from, to));
        }

        private IEnumerator AnimateHomeCoinsRoutine(int from, int to)
        {
            yield return Ease.Tween(0.45f, p =>
            {
                int val = Mathf.RoundToInt(Mathf.Lerp(from, to, p));
                if (_homeCoinsText != null) _homeCoinsText.text = val.ToString();
            }, Ease.OutCubic, unscaled: true);
            if (_homeCoinsText != null) _homeCoinsText.text = to.ToString();
            _coinsAnimRoutine = null;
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
            if (_titlePanel != null && _titlePanel.gameObject.activeInHierarchy &&
                (_pausePanel == null || !_pausePanel.gameObject.activeSelf))
            {
                _homeHub?.SwitchTab("vip");
            }
            else
            {
                ShowModalPanel(_vipPanel);
            }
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

            if (_homeCoinsText != null && _coinsAnimRoutine == null)
                _homeCoinsText.text = coins.ToString();
            if (_hudCoinsText != null) _hudCoinsText.text = "";

            if (_dailyBtn != null && _dailyBtnLabel != null)
            {
                bool canDaily = save != null && save.CanClaimDailyBonus();
                _dailyBtn.interactable = canDaily;
                _dailyBtnLabel.text = canDaily ? "+100" : "DONE";
                if (_dailyAlertDot != null) _dailyAlertDot.SetActive(canDaily);
            }

            if (_starChestBtn != null && _starChestLabel != null && save != null)
            {
                int stars = save.GetTotalCampaignStars();
                int target = save.NextChestStarTarget();
                bool ready = save.CanClaimStarChest();
                _starChestBtn.interactable = ready;
                _starChestLabel.text = ready ? $"+{SaveService.StarChestCoinReward}!" : $"{stars}/{target}*";
                _starChestLabel.color = ready ? Palette.SuccessMint : Palette.AccentGold;
                if (_starChestDot != null) _starChestDot.SetActive(ready);
            }

            RefreshEmergencyBoosterButton();
            RefreshTopAdSafeOffsets(vip);
            _homeHub?.RefreshAll();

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
                _musicMuteBtnLabel.text = AudioManager.Instance.IsMusicMuted ? "OFF" : "ON";
            if (_hapticsBtnLabel != null && AudioManager.Instance != null)
                _hapticsBtnLabel.text = AudioManager.Instance.HapticsEnabled ? "ON" : "OFF";

            string[] themeOrder = { "planets", "fruits", "ocean" };
            Color[] themeColors = { Palette.NeonCyan, Palette.SuccessMint, Palette.IceBlue };
            string activeId = gm != null && gm.ActiveTheme != null ? gm.ActiveTheme.themeId : "planets";
            for (int i = 0; i < 3; i++)
            {
                if (_themeCardBorders[i] != null)
                {
                    bool selected = themeOrder[i] == activeId;
                    _themeCardBorders[i].color = selected
                        ? themeColors[i]
                        : new Color(Palette.UiBorder.r, Palette.UiBorder.g, Palette.UiBorder.b, 0.55f);
                }
                if (_themeLockIcons[i] != null)
                {
                    bool locked = save != null && !save.IsThemeUnlocked(themeOrder[i]);
                    _themeLockIcons[i].SetActive(locked);
                }
            }

            if (_vipPriceBtnLabel != null)
            {
                string price = MonetizationCoordinator.Instance != null
                    ? MonetizationCoordinator.Instance.GetMonthlyPriceLabel()
                    : "$2.99 / mo";
                _vipPriceBtnLabel.text = vip ? "VIP ACTIVE" : $"GET VIP - {price}";
            }
        }

        private void RefreshTopAdSafeOffsets(bool isVip)
        {
            MonetizationCoordinator.Instance?.SetTopBannerVisible(!isVip);
            _homeHub?.SetViewportTopOffset(isVip);
            if (isVip)
            {
                if (_homeTopBar != null) _homeTopBar.anchoredPosition = new Vector2(0f, -82f);
                if (_hudTopStrip != null) _hudTopStrip.anchoredPosition = new Vector2(0f, -16f);
                if (_hudPowerDock != null) _hudPowerDock.anchoredPosition = new Vector2(0f, -122f);
                if (_hudQueueStrip != null) _hudQueueStrip.anchoredPosition = new Vector2(0f, -226f);
                if (_toastPanel != null) _toastPanel.anchoredPosition = new Vector2(0f, -326f);
            }
            else
            {
                if (_homeTopBar != null) _homeTopBar.anchoredPosition = new Vector2(0f, -142f);
                if (_hudTopStrip != null) _hudTopStrip.anchoredPosition = new Vector2(0f, -138f);
                if (_hudPowerDock != null) _hudPowerDock.anchoredPosition = new Vector2(0f, -242f);
                if (_hudQueueStrip != null) _hudQueueStrip.anchoredPosition = new Vector2(0f, -334f);
                if (_toastPanel != null) _toastPanel.anchoredPosition = new Vector2(0f, -418f);
            }
        }

        private void OnTitleBackgroundTapped(RectTransform panel, PointerEventData ev)
        {
            if (_canvas == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(panel, ev.position, _canvas.worldCamera, out var localPt);
            SpawnUiTapRipple(panel, localPt, Palette.NeonCyan);
            AudioManager.Instance?.PlayPlanetPoke(Random.Range(0, 8));
        }

        private void SpawnUiTapRipple(RectTransform parent, Vector2 localPos, Color tint)
        {
            if (parent != null && gameObject.activeInHierarchy)
                StartCoroutine(UiRippleRoutine(parent, localPos, tint));
        }

        private IEnumerator UiRippleRoutine(RectTransform parent, Vector2 localPos, Color tint)
        {
            var ring = UiKit.CreateIconImage(parent, "UiTapRipple", SpriteFactory.GetGlowingRingSprite(tint),
                localPos, new Vector2(44f, 44f), tint);
            var rt = ring.rectTransform;
            yield return Ease.Tween(0.36f, t =>
            {
                float s = Mathf.Lerp(0.4f, 2.8f, t);
                rt.localScale = new Vector3(s, s, 1f);
                var c = tint;
                c.a = Mathf.Clamp01(1f - t);
                ring.color = c;
            }, Ease.OutCubic, unscaled: true);
            Destroy(ring.gameObject);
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
                float t = Time.unscaledTime;
                if (_titlePanel != null && _titlePanel.gameObject.activeInHierarchy)
                {
                    if (_homeBackdropImg != null)
                    {
                        float bgScale = 1.04f + Mathf.Sin(t * 0.25f) * 0.025f;
                        _homeBackdropImg.rectTransform.localScale = new Vector3(bgScale, bgScale, 1f);
                        _homeBackdropImg.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(t * 0.18f) * 14f, Mathf.Cos(t * 0.14f) * 12f);
                    }

                    if (_dailyAlertDot != null && _dailyAlertDot.activeSelf)
                    {
                        float ds = 0.88f + 0.24f * Mathf.Sin(t * 5.2f);
                        _dailyAlertDot.transform.localScale = new Vector3(ds, ds, 1f);
                    }
                    if (_starChestDot != null && _starChestDot.activeSelf)
                    {
                        float cs = 0.88f + 0.24f * Mathf.Sin(t * 5.2f + 1.2f);
                        _starChestDot.transform.localScale = new Vector3(cs, cs, 1f);
                    }

                    _homeHub?.UpdateAnimations(t);
                }

                // Gameplay HUD dynamic updates: Evolution Bar auto-fade & inspect pill timeout
                if (_hudPanel != null && _hudPanel.gameObject.activeInHierarchy)
                {
                    if (_evoBarGroup != null)
                    {
                        float targetAlpha = t < _evoWakeUntilTime ? 0.94f : 0.28f;
                        _evoBarGroup.alpha = Mathf.Lerp(_evoBarGroup.alpha, targetAlpha, Time.unscaledDeltaTime * 3.5f);
                    }

                    if (_evoInspectPill != null && _evoInspectPill.gameObject.activeSelf && t >= _evoInspectHideAt)
                        _evoInspectPill.gameObject.SetActive(false);

                    if (_fingerGuideRoot != null && _fingerGuideRoot.gameObject.activeInHierarchy && _fingerPointer != null)
                    {
                        if (_cachedDropper == null) _cachedDropper = FindAnyObjectByType<DropController>();
                        float targetCanvasX = 0f;
                        if (_cachedDropper != null && GameManager.Instance != null && GameManager.Instance.jarHalfWidth > 0.1f)
                            targetCanvasX = (_cachedDropper.GetSuggestedTutorialX() / GameManager.Instance.jarHalfWidth) * 320f;
                        float sweep = Mathf.Lerp(-220f, targetCanvasX, 0.5f + 0.5f * Mathf.Sin(t * 2.2f));
                        _fingerPointer.anchoredPosition = new Vector2(sweep, 22f);
                    }

                    // 15s idle smart power-up hint: gentle pulse on BlackHole (0) & Upgrade (3) instead of surprise popup ads
                    if (_cachedDropper == null) _cachedDropper = FindAnyObjectByType<DropController>();
                    bool idleHint = _cachedDropper != null && _cachedDropper.IsPlayerIdleHintActive;
                    for (int i = 0; i < _powerSlotRects.Length; i++)
                    {
                        var prt = _powerSlotRects[i];
                        if (prt == null) continue;
                        if (idleHint && (i == 0 || i == 3))
                        {
                            float s = 1f + 0.055f * Mathf.Max(0f, Mathf.Sin(t * 5.2f - i * 0.6f));
                            prt.localScale = new Vector3(s, s, 1f);
                        }
                        else
                        {
                            prt.localScale = Vector3.one;
                        }
                    }
                }

                yield return null;
            }
        }
    }
}
