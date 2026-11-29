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
        private RectTransform _homeTopBar;
        private UnityEngine.UI.Image _homeBackdropImg;
        private TextMeshProUGUI _homeTitlePrompt;
        private TextMeshProUGUI _homeCoinsText;
        private TextMeshProUGUI _homePlayBtnLabel;
        private RectTransform _homePlayBtnRect;
        private TextMeshProUGUI _homeLevelObjectiveText;
        private TextMeshProUGUI _dailyBtnLabel;
        private GameObject _dailyAlertDot;
        private UnityEngine.UI.Button _dailyBtn;
        private UnityEngine.UI.Button _starChestBtn;
        private TextMeshProUGUI _starChestLabel;
        private GameObject _starChestDot;
        private readonly List<RectTransform> _floatingOrbs = new List<RectTransform>();
        private readonly List<Vector2> _floatingBasePos = new List<Vector2>();
        private readonly List<float> _floatingPokeTimer = new List<float>();
        private readonly List<RectTransform> _guideStepOrbs = new List<RectTransform>();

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

            // Interactive glowing floating planets tucked in corners — pokeable!
            var planets = GameManager.CreatePlanetsThemeRuntime();
            int[] floatTiers = { 1, 3, 5, 8 };
            Vector2[] floatCoords = { new Vector2(-444f, 646f), new Vector2(444f, 642f), new Vector2(-425f, -775f), new Vector2(415f, -755f) };
            float[] floatSizes = { 98f, 106f, 130f, 162f };
            for (int i = 0; i < floatTiers.Length; i++)
            {
                var t = planets.GetTier(floatTiers[i]);
                var holder = UiKit.CreateEmptyRect(panel, $"HomeFloat_{t.displayName}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
                holder.sizeDelta = new Vector2(floatSizes[i], floatSizes[i]);
                holder.anchoredPosition = floatCoords[i];

                var glow = UiKit.CreateIconImage(holder, "FloatGlow", SpriteFactory.GetSoftGlowSprite(), Vector2.zero,
                    new Vector2(floatSizes[i] * 1.45f, floatSizes[i] * 1.45f),
                    new Color(t.primaryColor.r, t.primaryColor.g, t.primaryColor.b, 0.36f));
                glow.raycastTarget = false;

                var orb = UiKit.CreateIconImage(holder, "OrbArt", SpriteFactory.GetTierSprite("planets", t),
                    Vector2.zero, new Vector2(floatSizes[i], floatSizes[i]), new Color(1f, 1f, 1f, 0.84f));
                orb.raycastTarget = true;

                var pokeBtn = holder.gameObject.AddComponent<UnityEngine.UI.Button>();
                pokeBtn.transition = Selectable.Transition.None;
                pokeBtn.targetGraphic = orb;
                int capturedIdx = i;
                Color capturedCol = t.accentColor;
                pokeBtn.onClick.AddListener(() => OnHomePlanetPoked(panel, capturedIdx, capturedCol));

                _floatingOrbs.Add(holder);
                _floatingBasePos.Add(floatCoords[i]);
                _floatingPokeTimer.Add(-10f);
            }

            // Top Home Utility Bar — ICON-DRIVEN (starts cleanly below Top Adaptive Banner Safe Zone)
            var topUtility = UiKit.CreateNeonBorderPanel(panel, "HomeTopBar", new Vector2(0.5f, 1f),
                new Vector2(980f, 108f), Palette.UiPanel, Palette.UiBorder, 28);
            topUtility.anchoredPosition = new Vector2(0f, -142f);
            _homeTopBar = topUtility;

            // Coin icon + amount
            UiKit.CreateIconImage(topUtility, "CoinIcon", SpriteFactory.GetCoinIcon(),
                new Vector2(-405f, 0f), new Vector2(50f, 50f), Color.white);
            _homeCoinsText = UiKit.CreateTmp(topUtility, "HomeCoins", "300", 34f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(-315f, 0f), new Vector2(130f, 50f), TextAlignmentOptions.Left);

            // Daily bonus — gift icon button + pulsing notification dot
            var dailySlot = UiKit.CreateNeonBorderPanel(topUtility, "DailyBonusSlot", new Vector2(0.5f, 0.5f),
                new Vector2(106f, 82f), Palette.SuccessMint, Palette.SuccessMint, 22);
            dailySlot.anchoredPosition = new Vector2(-135f, 0f);
            _dailyBtn = dailySlot.gameObject.AddComponent<UnityEngine.UI.Button>();
            _dailyBtn.targetGraphic = dailySlot.GetComponent<UnityEngine.UI.Image>();
            _dailyBtn.onClick.AddListener(OnClaimDailyPressed);
            UiKit.CreateIconImage(dailySlot, "GiftIcon", SpriteFactory.GetGiftIcon(),
                new Vector2(0f, 10f), new Vector2(44f, 44f));
            _dailyBtnLabel = UiKit.CreateTmp(dailySlot, "DailyLbl", "+100", 17f, FontStyles.Bold, Palette.SpaceDeep,
                new Vector2(0f, -23f), new Vector2(86f, 22f));
            var dotImg = UiKit.CreateIconImage(dailySlot, "DailyAlertDot", SpriteFactory.GetCircleSprite("daily_dot", Palette.DangerRed, Palette.FeverGold),
                new Vector2(42f, 30f), new Vector2(20f, 20f));
            _dailyAlertDot = dotImg.gameObject;

            // Star Milestone Chest — claim +150 coins every 10 Adventure Stars
            var chestSlot = UiKit.CreateNeonBorderPanel(topUtility, "StarChestSlot", new Vector2(0.5f, 0.5f),
                new Vector2(124f, 82f), Palette.UiPanelElevated, Palette.AccentGold, 22);
            chestSlot.anchoredPosition = new Vector2(20f, 0f);
            _starChestBtn = chestSlot.gameObject.AddComponent<UnityEngine.UI.Button>();
            _starChestBtn.targetGraphic = chestSlot.GetComponent<UnityEngine.UI.Image>();
            _starChestBtn.onClick.AddListener(OnClaimStarChestPressed);
            UiKit.CreateIconImage(chestSlot, "ChestIcon", SpriteFactory.GetChestIcon(),
                new Vector2(0f, 13f), new Vector2(38f, 38f));
            _starChestLabel = UiKit.CreateTmp(chestSlot, "ChestLbl", "0/10", 16f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, -23f), new Vector2(108f, 22f));
            var chestDotImg = UiKit.CreateIconImage(chestSlot, "ChestAlertDot", SpriteFactory.GetCircleSprite("chest_dot", Palette.SuccessMint, Palette.FeverGold),
                new Vector2(48f, 30f), new Vector2(20f, 20f));
            _starChestDot = chestDotImg.gameObject;
            _starChestDot.SetActive(false);

            // VIP — crown icon button
            var vipSlot = UiKit.CreateNeonBorderPanel(topUtility, "HomeVipSlot", new Vector2(0.5f, 0.5f),
                new Vector2(106f, 82f), Palette.VipPurple, Palette.VipPurple, 22);
            vipSlot.anchoredPosition = new Vector2(175f, 0f);
            var vipBtn = vipSlot.gameObject.AddComponent<UnityEngine.UI.Button>();
            vipBtn.targetGraphic = vipSlot.GetComponent<UnityEngine.UI.Image>();
            vipBtn.onClick.AddListener(OpenVipModal);
            UiKit.CreateIconImage(vipSlot, "CrownIcon", SpriteFactory.GetCrownIcon(),
                new Vector2(0f, 10f), new Vector2(44f, 44f));
            UiKit.CreateTmp(vipSlot, "VipLbl", "VIP", 17f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(0f, -23f), new Vector2(80f, 22f));

            // Audio & Settings gear button on far right
            var settingsSlot = UiKit.CreateNeonBorderPanel(topUtility, "HomeSettingsSlot", new Vector2(0.5f, 0.5f),
                new Vector2(106f, 82f), Palette.UiPanelElevated, Palette.NeonCyan, 22);
            settingsSlot.anchoredPosition = new Vector2(335f, 0f);
            var settingsBtn = settingsSlot.gameObject.AddComponent<UnityEngine.UI.Button>();
            settingsBtn.targetGraphic = settingsSlot.GetComponent<UnityEngine.UI.Image>();
            settingsBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayUiClick();
                _pausePanel.gameObject.SetActive(true);
            });
            UiKit.CreateIconImage(settingsSlot, "GearIcon", SpriteFactory.GetGearIconSprite(),
                new Vector2(0f, 10f), new Vector2(42f, 42f), Palette.NeonCyan);
            UiKit.CreateTmp(settingsSlot, "SettingsLbl", "AUDIO", 15f, FontStyles.Bold, Palette.UiTextMuted,
                new Vector2(0f, -23f), new Vector2(84f, 22f));

            // Welcome Title & Tagline
            UiKit.CreateTmp(panel, "WelcomeKicker", "WELCOME EXPLORER", 26f, FontStyles.Bold, Palette.NeonCyan,
                new Vector2(0f, 625f), new Vector2(820f, 40f));
            UiKit.CreateTmp(panel, "TitleHeading", "COSMOS MERGE", 84f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(0f, 540f), new Vector2(920f, 110f));
            _homeTitlePrompt = UiKit.CreateTmp(panel, "TitleSubtitle", "Drop it, merge it, keep it rolling!",
                32f, FontStyles.Bold, Palette.AccentGold, new Vector2(0f, 455f), new Vector2(860f, 52f));

            // Animated "How To Merge" Visual Chain Card
            var guideCard = UiKit.CreateNeonBorderPanel(panel, "HowToMergeCard", new Vector2(0.5f, 0.5f),
                new Vector2(940f, 250f), Palette.UiPanel, Palette.NeonCyan, 28);
            guideCard.anchoredPosition = new Vector2(0f, 245f);

            UiKit.CreateTmp(guideCard, "GuideTitle", "MERGE TO EVOLVE",
                28f, FontStyles.Bold, Palette.NeonCyan, new Vector2(0f, 82f), new Vector2(880f, 38f));

            int[] sampleTiers = { 0, 1, 3, 8, 10 };
            float[] xs = { -350f, -175f, 0f, 175f, 350f };
            for (int i = 0; i < sampleTiers.Length; i++)
            {
                var tier = planets.GetTier(sampleTiers[i]);
                var gOrb = UiKit.CreateIconImage(guideCard, $"GuideIcon_{i}", SpriteFactory.GetTierSprite("planets", tier),
                    new Vector2(xs[i], -2f), new Vector2(96f, 96f));
                _guideStepOrbs.Add(gOrb.rectTransform);
                UiKit.CreateTmp(guideCard, $"GuideLbl_{i}", tier.displayName, 19f, FontStyles.Bold, Palette.UiTextPrimary,
                    new Vector2(xs[i], -78f), new Vector2(130f, 30f));

                if (i < sampleTiers.Length - 1)
                {
                    UiKit.CreateTmp(guideCard, $"Arrow_{i}", ">", 30f, FontStyles.Bold, Palette.AccentGold,
                        new Vector2((xs[i] + xs[i + 1]) * 0.5f, -2f), new Vector2(40f, 40f));
                }
            }
            Destroy(planets);

            // Main Hero Adventure Card + Pulsing PLAY CTA
            var heroCard = UiKit.CreateNeonBorderPanel(panel, "HeroPlayCard", new Vector2(0.5f, 0.5f),
                new Vector2(940f, 450f), Palette.UiPanel, Palette.NeonMagenta, 32);
            heroCard.anchoredPosition = new Vector2(0f, -145f);

            UiKit.CreateTmp(heroCard, "AdventureBadge", "ADVENTURE  •  30 LEVELS", 24f, FontStyles.Bold, Palette.NeonMagenta,
                new Vector2(0f, 170f), new Vector2(800f, 38f));

            _homeLevelObjectiveText = UiKit.CreateTmp(heroCard, "HomeGoal", "LEVEL 1: FIRST ORBIT  •  Target: Mars",
                30f, FontStyles.Bold, Palette.UiTextPrimary, new Vector2(0f, 115f), new Vector2(860f, 48f));

            var playBtn = UiKit.CreateActionButton(heroCard, "PlayButton", "PLAY LEVEL 1", Palette.SuccessMint, Palette.SpaceDeep,
                new Vector2(0f, 0f), new Vector2(680f, 124f), () =>
                {
                    int lvl = SaveService.Instance != null ? SaveService.Instance.Data.highestUnlockedLevel : 1;
                    StartCoroutine(TransitionAndRun(() => GameManager.Instance?.StartLevel(lvl)));
                }, 40f);
            _homePlayBtnRect = playBtn.GetComponent<RectTransform>();
            _homePlayBtnLabel = playBtn.GetComponentInChildren<TextMeshProUGUI>();
            UiKit.CreateIconImage(_homePlayBtnRect, "PlayArrow", SpriteFactory.GetPlayArrowIcon(),
                new Vector2(-260f, 0f), new Vector2(46f, 46f), Palette.SpaceDeep);

            var endlessBtn = UiKit.CreateActionButton(heroCard, "EndlessModeBtn", "ENDLESS MODE", Palette.JarTrim, Palette.UiTextPrimary,
                new Vector2(0f, -142f), new Vector2(680f, 88f), () =>
                {
                    StartCoroutine(TransitionAndRun(() => GameManager.Instance?.StartEndless()));
                }, 30f);
            UiKit.CreateIconImage(endlessBtn.GetComponent<RectTransform>(), "InfinityIcon", SpriteFactory.GetInfinityIcon(),
                new Vector2(-260f, 0f), new Vector2(40f, 40f));

            // Bottom Navigation Row — ICON + ONE-WORD LABEL
            var navConfigs = new (string name, Sprite icon, Color iconTint, string label, Color border, System.Action action)[]
            {
                ("OpenMapBtn", SpriteFactory.GetMapIcon(), Palette.NeonCyan, "LEVELS", Palette.NeonCyan, () => _modals?.OpenLevelMap()),
                ("OpenAtlasBtn", SpriteFactory.GetTelescopeIcon(), Palette.AccentGold, "ATLAS", Palette.AccentGold, () => _modals?.OpenCosmicAtlas()),
                ("OpenRanksBtn", SpriteFactory.GetTrophyIcon(), Color.white, "RANKS", Palette.SuccessMint, () => _modals?.OpenHallOfFame()),
                ("OpenVipMainBtn", SpriteFactory.GetCrownIcon(), Color.white, "VIP", Palette.VipPurple, OpenVipModal),
            };
            float[] navX = { -366f, -122f, 122f, 366f };
            for (int i = 0; i < navConfigs.Length; i++)
            {
                var nc = navConfigs[i];
                var navSlot = UiKit.CreateNeonBorderPanel(panel, nc.name, new Vector2(0.5f, 0.5f),
                    new Vector2(210f, 130f), Palette.UiPanelElevated, nc.border, 24);
                navSlot.anchoredPosition = new Vector2(navX[i], -520f);
                var navBtn = navSlot.gameObject.AddComponent<UnityEngine.UI.Button>();
                navBtn.targetGraphic = navSlot.GetComponent<UnityEngine.UI.Image>();
                int ci = i;
                navBtn.onClick.AddListener(() => { AudioManager.Instance?.PlayUiClick(); navConfigs[ci].action?.Invoke(); });
                UiKit.CreateIconImage(navSlot, $"NavIcon_{i}", nc.icon,
                    new Vector2(0f, 18f), new Vector2(54f, 54f), nc.iconTint);
                UiKit.CreateTmp(navSlot, $"NavLbl_{i}", nc.label, 22f, FontStyles.Bold, Palette.UiTextPrimary,
                    new Vector2(0f, -32f), new Vector2(180f, 28f));
            }

            return panel;
        }

        private RectTransform BuildHudPanel(RectTransform root)
        {
            var panel = UiKit.CreateEmptyRect(root, "HudPanel", Vector2.zero, Vector2.one);

            // 1. Compact Status Bar: Level + Score + Mode + Pause (positioned below Top Banner Safe Zone)
            var topBar = UiKit.CreateNeonBorderPanel(panel, "TopStatusStrip", new Vector2(0.5f, 1f),
                new Vector2(1020f, 88f), Palette.SpaceVioletDeep, Palette.UiBorder, 24);
            topBar.anchoredPosition = new Vector2(0f, -138f);
            _hudTopStrip = topBar;

            // Left: Level number (or ∞ icon for Endless)
            var lvlCrest = UiKit.CreateNeonBorderPanel(topBar, "LevelCrest", new Vector2(0.5f, 0.5f),
                new Vector2(140f, 76f), Palette.UiPanelElevated, Palette.NeonCyan, 20);
            lvlCrest.anchoredPosition = new Vector2(-410f, 0f);
            _hudLvlStarImg = UiKit.CreateIconImage(lvlCrest, "LvlStar", SpriteFactory.GetStarSprite(),
                new Vector2(-36f, 0f), new Vector2(34f, 34f), Palette.NeonCyan);
            _hudEndlessInfImg = UiKit.CreateIconImage(lvlCrest, "EndlessInf", SpriteFactory.GetInfinityIcon(),
                Vector2.zero, new Vector2(46f, 46f), Palette.NeonCyan);
            _hudEndlessInfImg.gameObject.SetActive(false);
            _hudPrimaryLabel = UiKit.CreateTmp(lvlCrest, "LevelCaption", "3", 36f, FontStyles.Bold, Palette.NeonCyan,
                new Vector2(18f, 0f), new Vector2(70f, 44f));
            _hudDropsText = UiKit.CreateTmp(lvlCrest, "HudDrops", "", 1f, FontStyles.Bold, Palette.UiTextMuted,
                new Vector2(0f, -40f), new Vector2(1f, 1f));

            // Center: Score + mini target icon + Cosmic Fever badge
            var scoreCrest = UiKit.CreateNeonBorderPanel(topBar, "PointsCrest", new Vector2(0.5f, 0.5f),
                new Vector2(310f, 80f), Palette.UiPanel, Palette.AccentGold, 22);
            scoreCrest.anchoredPosition = new Vector2(-155f, 0f);
            _hudGoalLabel = UiKit.CreateTmp(scoreCrest, "PointsCaption", "", 1f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 0f), new Vector2(1f, 1f));
            _hudPrimaryValue = UiKit.CreateTmp(scoreCrest, "ScoreValue", "0", 42f, FontStyles.Bold, Color.white,
                new Vector2(-24f, 0f), new Vector2(184f, 52f));
            _hudGoalIcon = UiKit.CreateIconImage(scoreCrest, "GoalIcon", SpriteFactory.GetStarSprite(), new Vector2(102f, 11f), new Vector2(36f, 36f));
            _hudGoalValue = UiKit.CreateTmp(scoreCrest, "GoalVal", "0/1", 18f, FontStyles.Bold, Palette.SuccessMint,
                new Vector2(102f, -16f), new Vector2(90f, 22f));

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
            var timerPill = UiKit.CreateNeonBorderPanel(topBar, "TimerPill", new Vector2(0.5f, 0.5f),
                new Vector2(226f, 76f), Palette.UiPanelElevated, Palette.NeonMagenta, 20);
            timerPill.anchoredPosition = new Vector2(122f, 0f);
            _hudModeIcon = UiKit.CreateIconImage(timerPill, "TimerClockIcon", SpriteFactory.GetClockIcon(),
                new Vector2(-74f, 0f), new Vector2(32f, 32f), Palette.NeonCyan);
            _hudTimerText = UiKit.CreateTmp(timerPill, "HudTimer", "RELAXED", 24f, FontStyles.Bold, Palette.NeonCyan,
                new Vector2(20f, 0f), new Vector2(150f, 44f));
            _hudCoinsText = UiKit.CreateTmp(timerPill, "HudCoins", "", 1f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, -40f), new Vector2(1f, 1f));

            UiKit.CreateActionButton(topBar, "PauseButton", "II", Palette.UiPanelElevated, Palette.UiTextPrimary,
                new Vector2(442f, 0f), new Vector2(82f, 76f), () => GameManager.Instance?.PauseRun(), 30f);

            // 2. Power-Up Cards — Galaxy Drop 3D Glossy Capsule Style (icon + cost badge)
            var powerDock = UiKit.CreateEmptyRect(panel, "PowerUpDock", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            powerDock.pivot = new Vector2(0.5f, 1f);
            powerDock.sizeDelta = new Vector2(1020f, 84f);
            powerDock.anchoredPosition = new Vector2(0f, -242f);
            _hudPowerDock = powerDock;

            var powerConfigs = new (PowerUpKind kind, string resPath, Color fill, Color border, float yLift)[]
            {
                (PowerUpKind.BlackHoleClear, "Cosmic/Power_BlackHole", Palette.Hex("#1A1846"), Palette.NeonCyan, 0f),
                (PowerUpKind.MeteorStrike, "Cosmic/Power_Meteor", Palette.Hex("#3D1A12"), Palette.WarnAmber, 4f),
                (PowerUpKind.GravityShake, "Cosmic/Power_Shake", Palette.Hex("#0F2D3D"), Palette.Hex("#22D3EE"), 0f),
                (PowerUpKind.CosmicUpgrade, "Cosmic/Power_Upgrade", Palette.Hex("#36154D"), Palette.NeonMagenta, 4f)
            };

            float[] slotX = { -372f, -124f, 124f, 372f };
            for (int i = 0; i < 4; i++)
            {
                var cfg = powerConfigs[i];
                var slot = UiKit.CreateNeonBorderPanel(powerDock, $"PowerSlot_{i}", new Vector2(0.5f, 0.5f),
                    new Vector2(230f, 82f), cfg.fill, cfg.border, 22);
                slot.anchoredPosition = new Vector2(slotX[i], cfg.yLift);
                _powerSlotRects[i] = slot;

                // Subtle top edge sheen hairline (3D glass look without clouding icon)
                var gloss = UiKit.CreateRoundedPanel(slot, "InnerGloss", new Vector2(0.5f, 0.5f),
                    new Vector2(204f, 12f), new Color(1f, 1f, 1f, 0.09f), 6);
                gloss.anchoredPosition = new Vector2(0f, 28f);
                gloss.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

                var btn = slot.gameObject.AddComponent<UnityEngine.UI.Button>();
                btn.targetGraphic = slot.GetComponent<UnityEngine.UI.Image>();
                int captured = i;
                btn.onClick.AddListener(() => OnPowerSlotPressed(powerConfigs[captured].kind));

                var sp = Resources.Load<Sprite>(cfg.resPath) ?? SpriteFactory.GetGlowingRingSprite(cfg.border);
                UiKit.CreateIconImage(slot, "PowerAura", SpriteFactory.GetSoftGlowSprite(), new Vector2(-28f, 2f), new Vector2(86f, 86f),
                    new Color(cfg.border.r, cfg.border.g, cfg.border.b, 0.42f));
                UiKit.CreateIconImage(slot, "PowerIcon", sp, new Vector2(-28f, 2f), new Vector2(68f, 68f));

                var badge = UiKit.CreateRoundedPanel(slot, "CostBadge", new Vector2(0.5f, 0.5f), new Vector2(84f, 32f), cfg.border, 14);
                badge.anchoredPosition = new Vector2(64f, -14f);
                badge.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
                _powerCostLabels[i] = UiKit.CreateTmp(badge, "PowerCost", "100", 20f, FontStyles.Bold, Palette.SpaceDeep,
                    Vector2.zero, new Vector2(76f, 28f));
            }

            // 3. Queue Strip — Interactive Swap button on Cyan Ring + clean Goal counter
            var queueBar = UiKit.CreateNeonBorderPanel(panel, "QueueAndGoalStrip", new Vector2(0.5f, 1f),
                new Vector2(1020f, 80f), Palette.UiPanel, Palette.UiBorder, 24);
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
                    swapBtn.onClick.AddListener(OnSwapQueuePressed);

                    // Interactive double-arrow Swap icon between slot 0 & slot 1
                    var swapBadge = UiKit.CreateRoundedPanel(queueBar, "SwapBadge", new Vector2(0.5f, 0.5f),
                        new Vector2(40f, 40f), Palette.UiPanelElevated, 20);
                    swapBadge.anchoredPosition = new Vector2((qX[0] + qX[1]) * 0.5f, 0f);
                    var swapBadgeBtn = swapBadge.gameObject.AddComponent<UnityEngine.UI.Button>();
                    swapBadgeBtn.targetGraphic = swapBadge.GetComponent<UnityEngine.UI.Image>();
                    swapBadgeBtn.onClick.AddListener(OnSwapQueuePressed);
                    UiKit.CreateIconImage(swapBadge, "SwapArrows", SpriteFactory.GetSwapIcon(),
                        Vector2.zero, new Vector2(26f, 26f), Palette.NeonCyan);
                }

                _queueImages[i] = UiKit.CreateIconImage(queueBar, $"QueueOrb_{i}", null,
                    new Vector2(qX[i], 0f), new Vector2(qSize[i], qSize[i]));
            }

            // Emergency Rescue Booster Pill (shows in queue gap only when Drops <= 3 or Rush Timer <= 15s)
            var emergPill = UiKit.CreateNeonBorderPanel(queueBar, "EmergencyBoostBtn", new Vector2(0.5f, 0.5f),
                new Vector2(174f, 58f), Palette.SuccessMint, Palette.FeverGold, 20);
            emergPill.anchoredPosition = new Vector2(-56f, 0f);
            var emergBtn = emergPill.gameObject.AddComponent<UnityEngine.UI.Button>();
            emergBtn.targetGraphic = emergPill.GetComponent<UnityEngine.UI.Image>();
            emergBtn.onClick.AddListener(OnEmergencyBoosterPressed);
            _emergencyBtnLabel = UiKit.CreateTmp(emergPill, "EmergTxt", "+5 DROPS", 20f, FontStyles.Bold, Palette.SpaceDeep,
                Vector2.zero, new Vector2(160f, 46f));
            _emergencyBtnGo = emergPill.gameObject;
            _emergencyBtnGo.SetActive(false);

            // Goal icon + concise progress ("0/1", "1/1 • 1/2", or "BEST 1200")
            _hudBannerGoalIcon = UiKit.CreateIconImage(queueBar, "BannerGoalIcon", SpriteFactory.GetStarSprite(),
                new Vector2(78f, 0f), new Vector2(64f, 64f));
            _hudBannerGoalText = UiKit.CreateTmp(queueBar, "BannerGoalTxt", "0/1", 30f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(248f, 0f), new Vector2(256f, 56f), TextAlignmentOptions.Left);

            // 4. Bottom: compact Gear icon button (clean gameplay)
            var gearCircle = UiKit.CreateNeonBorderPanel(panel, "BottomSettingsBtn", new Vector2(1f, 0f),
                new Vector2(96f, 96f), Palette.UiPanelElevated, Palette.NeonCyan, 48);
            gearCircle.anchoredPosition = new Vector2(-36f, 36f);
            var gearBtn = gearCircle.gameObject.AddComponent<UnityEngine.UI.Button>();
            gearBtn.targetGraphic = gearCircle.GetComponent<UnityEngine.UI.Image>();
            gearBtn.onClick.AddListener(() => GameManager.Instance?.PauseRun());
            UiKit.CreateIconImage(gearCircle, "GearIcon", SpriteFactory.GetGearIconSprite(), Vector2.zero, new Vector2(50f, 50f), Palette.NeonCyan);

            _bottomThemeLabel = UiKit.CreateTmp(gearCircle, "ThemeLblHidden", "", 1f, FontStyles.Normal, Color.clear,
                Vector2.zero, new Vector2(1f, 1f));

            // 5. Evolution Bar — Auto-fades gracefully during gameplay; tap any orb to inspect!
            var evoBar = UiKit.CreateNeonBorderPanel(panel, "BottomEvolutionBar", new Vector2(0.5f, 0f),
                new Vector2(1020f, 82f), Palette.SpaceVioletDeep, Palette.UiBorder, 24);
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
            _evoInspectPill = UiKit.CreateNeonBorderPanel(panel, "EvoInspectPill", new Vector2(0.5f, 0f),
                new Vector2(460f, 52f), Palette.UiPanelElevated, Palette.AccentGold, 22);
            _evoInspectPill.anchoredPosition = new Vector2(0f, 244f);
            _evoInspectText = UiKit.CreateTmp(_evoInspectPill, "EvoInspectTxt", "Saturn  •  512 PTS", 22f, FontStyles.Bold, Palette.AccentGold,
                Vector2.zero, new Vector2(430f, 40f));
            _evoInspectPill.gameObject.SetActive(false);

            // 6. First-Drop Animated Finger Tutorial + Ghost Match Prompt
            _fingerGuideRoot = UiKit.CreateEmptyRect(panel, "FingerTutorialHint", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _fingerGuideRoot.sizeDelta = new Vector2(540f, 170f);
            _fingerGuideRoot.anchoredPosition = new Vector2(0f, 40f);
            var hintPill = UiKit.CreateNeonBorderPanel(_fingerGuideRoot, "HintBg", new Vector2(0.5f, 0.5f),
                new Vector2(360f, 56f), Palette.UiPanelElevated, Palette.NeonCyan, 22);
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
            var toast = UiKit.CreateNeonBorderPanel(root, "DiscoveryToast", new Vector2(0.5f, 1f),
                new Vector2(920f, 82f), Palette.UiPanelElevated, Palette.AccentGold, 22);
            toast.anchoredPosition = new Vector2(0f, -418f);
            toast.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            _toastIconImg = UiKit.CreateIconImage(toast, "ToastIcon", null, new Vector2(-390f, 0f), new Vector2(64f, 64f));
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
            var panel = UiKit.CreatePanel(root, "PauseModal", Vector2.zero, Vector2.one, Palette.ScrimDark);
            var card = UiKit.CreateNeonBorderPanel(panel, "PauseCard", new Vector2(0.5f, 0.5f),
                new Vector2(880f, 1140f), Palette.SpaceVioletDeep, Palette.NeonCyan, 32);

            UiKit.CreateIconImage(card, "SettingsGearBig", SpriteFactory.GetGearIconSprite(),
                new Vector2(0f, 490f), new Vector2(56f, 56f), Palette.NeonCyan);
            UiKit.CreateTmp(card, "PauseHeading", "SETTINGS", 42f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(0f, 435f), new Vector2(760f, 54f));

            // Music: icon + toggle + slider
            UiKit.CreateIconImage(card, "MusicIcon", SpriteFactory.GetMusicNoteIcon(),
                new Vector2(-360f, 365f), new Vector2(44f, 44f), Palette.SuccessMint);
            var musicBtn = UiKit.CreateActionButton(card, "MusicToggleBtn", "ON", Palette.SuccessMint, Palette.SpaceDeep,
                new Vector2(-260f, 365f), new Vector2(130f, 56f), () =>
                {
                    AudioManager.Instance?.ToggleMusicMuted();
                    AudioManager.Instance?.PlayUiClick();
                    RefreshStaticLabels();
                }, 22f);
            _musicMuteBtnLabel = musicBtn.GetComponentInChildren<TextMeshProUGUI>();
            _musicSlider = UiKit.CreateSlider(card, "MusicSlider", new Vector2(90f, 365f), new Vector2(460f, 26f),
                v => AudioManager.Instance?.SetMusicVolume(v));

            // SFX: icon + slider
            UiKit.CreateIconImage(card, "SfxIcon", SpriteFactory.GetSpeakerIcon(),
                new Vector2(-360f, 275f), new Vector2(44f, 44f), Palette.NeonCyan);
            _sfxSlider = UiKit.CreateSlider(card, "SfxSlider", new Vector2(40f, 275f), new Vector2(540f, 26f),
                v => AudioManager.Instance?.SetSfxVolume(v));

            // Haptics: icon + toggle
            UiKit.CreateIconImage(card, "HapticsIcon", SpriteFactory.GetVibrationIcon(),
                new Vector2(-290f, 180f), new Vector2(44f, 44f), Palette.NeonCyan);
            var hapBtn = UiKit.CreateActionButton(card, "HapticsToggleBtn", "ON",
                Palette.UiPanelElevated, Palette.NeonCyan, new Vector2(50f, 180f), new Vector2(500f, 64f), () =>
                {
                    if (AudioManager.Instance == null) return;
                    AudioManager.Instance.SetHapticsEnabled(!AudioManager.Instance.HapticsEnabled);
                    AudioManager.Instance.PlayUiClick();
                    RefreshStaticLabels();
                }, 24f);
            _hapticsBtnLabel = hapBtn.GetComponentInChildren<TextMeshProUGUI>();

            // Theme Switcher with preview orb icons, active border highlight, and Lock indicator
            UiKit.CreateTmp(card, "ThemePickLabel", "WORLD THEME", 24f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 102f), new Vector2(680f, 34f));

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
                    new Vector2(220f, 92f), Palette.UiPanelElevated, td.accent, 22);
                slot.anchoredPosition = new Vector2(td.x, 26f);
                _themeCardBorders[i] = slot.GetComponent<UnityEngine.UI.Image>();

                var tBtn = slot.gameObject.AddComponent<UnityEngine.UI.Button>();
                tBtn.targetGraphic = _themeCardBorders[i];
                string capturedId = td.id;
                tBtn.onClick.AddListener(() => SwitchThemeFromSettings(capturedId));

                Sprite previewSp = Resources.Load<Sprite>(td.iconPath) ?? SpriteFactory.GetStarSprite();
                UiKit.CreateIconImage(slot, "ThemeOrb", previewSp, new Vector2(-68f, 0f), new Vector2(46f, 46f));
                UiKit.CreateTmp(slot, "ThemeLbl", td.label, 19f, FontStyles.Bold, Palette.UiTextPrimary,
                    new Vector2(26f, 0f), new Vector2(126f, 40f), TextAlignmentOptions.Left);

                var lockImg = UiKit.CreateIconImage(slot, "ThemeLock", SpriteFactory.GetLockIcon(),
                    new Vector2(82f, 24f), new Vector2(26f, 26f), Palette.AccentGold);
                _themeLockIcons[i] = lockImg.gameObject;
                _themeLockIcons[i].SetActive(false);
            }

            // VIP with crown icon
            var vipSettingsBtn = UiKit.CreateActionButton(card, "SettingsVipBtn", "GO VIP",
                Palette.VipPurple, Palette.AccentGold, new Vector2(0f, -80f), new Vector2(560f, 80f), () =>
                {
                    _pausePanel.gameObject.SetActive(false);
                    OpenVipModal();
                }, 28f);
            UiKit.CreateIconImage(vipSettingsBtn.GetComponent<RectTransform>(), "VipCrown", SpriteFactory.GetCrownIcon(),
                new Vector2(-210f, 0f), new Vector2(40f, 40f));

            // Continue CTA with ▶ icon (120px hero height)
            var resumeBtn = UiKit.CreateActionButton(card, "ResumeButton", "CONTINUE", Palette.SuccessMint, Palette.SpaceDeep,
                new Vector2(0f, -208f), new Vector2(560f, 110f), () =>
                {
                    _pausePanel.gameObject.SetActive(false);
                    if (GameManager.Instance != null && GameManager.Instance.State == GameState.Paused)
                        GameManager.Instance.ResumeRun();
                }, 34f);
            UiKit.CreateIconImage(resumeBtn.GetComponent<RectTransform>(), "ResumeArrow", SpriteFactory.GetPlayArrowIcon(),
                new Vector2(-210f, 0f), new Vector2(36f, 36f), Palette.SpaceDeep);

            // Restart with refresh icon
            var restartBtn = UiKit.CreateActionButton(card, "PauseRestartButton", "RESTART", Palette.JarTrim, Palette.UiTextPrimary,
                new Vector2(-150f, -340f), new Vector2(265f, 84f), () =>
                {
                    _pausePanel.gameObject.SetActive(false);
                    GameManager.Instance?.RestartRun();
                }, 25f);
            UiKit.CreateIconImage(restartBtn.GetComponent<RectTransform>(), "RestartIcon", SpriteFactory.GetRefreshIcon(),
                new Vector2(-94f, 0f), new Vector2(30f, 30f));

            // Home with house icon
            var homeBtn = UiKit.CreateActionButton(card, "PauseHomeButton", "HOME", Palette.UiPanelElevated, Palette.UiTextPrimary,
                new Vector2(150f, -340f), new Vector2(265f, 84f), () =>
                {
                    _pausePanel.gameObject.SetActive(false);
                    GameManager.Instance?.ReturnToTitle();
                }, 25f);
            UiKit.CreateIconImage(homeBtn.GetComponent<RectTransform>(), "HomeIcon", SpriteFactory.GetHomeIcon(),
                new Vector2(-88f, 0f), new Vector2(30f, 30f));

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
                "- All 30 Adventure Levels & Worlds Unlocked\n" +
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
                float iconSize = Mathf.Lerp(44f, 66f, (float)i / Mathf.Max(1, theme.tiers.Count - 1));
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
            int claimed = save.ClaimDailyBonus();
            if (claimed > 0)
            {
                AudioManager.Instance?.PlayDiscoverySting();
                RefreshStaticLabels();
            }
        }

        private void OnClaimStarChestPressed()
        {
            AudioManager.Instance?.PlayUiClick();
            var save = SaveService.Instance;
            if (save == null) return;
            int claimed = save.ClaimStarChest();
            if (claimed > 0)
            {
                AudioManager.Instance?.PlayDiscoverySting();
                if (_toastRoutine != null) StopCoroutine(_toastRoutine);
                _toastRoutine = StartCoroutine(ShowToastRoutine(
                    SpriteFactory.GetChestIcon(),
                    $"STAR CHEST OPENED (+{claimed} C)",
                    "Every 10 Adventure Stars unlocks bonus cosmic Coins!"));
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

            if (_homeCoinsText != null) _homeCoinsText.text = coins.ToString();
            if (_hudCoinsText != null) _hudCoinsText.text = "";

            if (_dailyBtn != null && _dailyBtnLabel != null)
            {
                bool canDaily = save != null && save.CanClaimDailyBonus();
                _dailyBtn.interactable = canDaily;
                _dailyBtnLabel.text = canDaily ? "+100" : "OK";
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

        private void OnHomePlanetPoked(RectTransform panel, int orbIndex, Color accent)
        {
            if (orbIndex >= 0 && orbIndex < _floatingPokeTimer.Count)
                _floatingPokeTimer[orbIndex] = Time.unscaledTime;
            if (orbIndex >= 0 && orbIndex < _floatingOrbs.Count && _floatingOrbs[orbIndex] != null)
                SpawnUiTapRipple(panel, _floatingOrbs[orbIndex].anchoredPosition, accent);
            AudioManager.Instance?.PlayPlanetPoke(orbIndex + 2);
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

                    if (_homeTitlePrompt != null)
                    {
                        float a = 0.72f + 0.28f * Mathf.Sin(t * 2.8f);
                        var c = Palette.AccentGold;
                        c.a = a;
                        _homeTitlePrompt.color = c;
                    }

                    if (_homePlayBtnRect != null)
                    {
                        float ctaScale = 1.0f + Mathf.Sin(t * 3.2f) * 0.025f;
                        _homePlayBtnRect.localScale = new Vector3(ctaScale, ctaScale, 1f);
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

                    for (int i = 0; i < _guideStepOrbs.Count; i++)
                    {
                        var grt = _guideStepOrbs[i];
                        if (grt == null) continue;
                        float wave = 1.0f + 0.07f * Mathf.Max(0f, Mathf.Sin(t * 3.2f - i * 0.85f));
                        grt.localScale = new Vector3(wave, wave, 1f);
                    }

                    for (int i = 0; i < _floatingOrbs.Count; i++)
                    {
                        var rt = _floatingOrbs[i];
                        if (rt == null) continue;
                        Vector2 b = _floatingBasePos[i];
                        rt.anchoredPosition = b + new Vector2(Mathf.Sin(t * 0.7f + i * 1.4f) * 18f, Mathf.Cos(t * 0.9f + i) * 22f);

                        float age = t - _floatingPokeTimer[i];
                        if (age >= 0f && age < 0.45f)
                        {
                            float p = age / 0.45f;
                            float bounce = 1f + Mathf.Sin(p * Mathf.PI) * 0.34f;
                            rt.localScale = new Vector3(bounce, bounce, 1f);
                            rt.localRotation = Quaternion.Euler(0f, 0f, p * 360f);
                        }
                        else
                        {
                            rt.localScale = Vector3.one;
                            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.5f + i) * 8f);
                        }
                    }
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
