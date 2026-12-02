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
        private RectTransform _consentPanel;
        private RectTransform _howToPlayPanel;
        private RectTransform _exitConfirmPanel;
        private RectTransform _toastPanel;
        private RectTransform _fingerGuideRoot;
        private RectTransform _fingerPointer;

        private AtlasAndMapModals _modals;
        private HomeHubView _homeHub;
        private RectTransform _splashPanel;
        private RectTransform _splashOrbRing;
        private RectTransform _splashProgFill;
        private bool _splashDismissed;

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
        private RectTransform _hudBannerSecHolder;
        private UnityEngine.UI.Image _hudBannerSecIcon;
        private TextMeshProUGUI _hudBannerGoalText;
        private GameObject _thirdQueueSlotGo;
        private GameObject _hudFeverBadge;
        private readonly UnityEngine.UI.Image[] _feverSegments = new UnityEngine.UI.Image[3];
        private GameObject _emergencyBtnGo;
        private TextMeshProUGUI _emergencyBtnLabel;
        private readonly UnityEngine.UI.Image[] _queueImages = new UnityEngine.UI.Image[3];
        private readonly UnityEngine.UI.Image[] _powerCostBadges = new UnityEngine.UI.Image[4];
        private readonly TextMeshProUGUI[] _powerCostLabels = new TextMeshProUGUI[4];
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
        private TextMeshProUGUI _winScoreText;
        private TextMeshProUGUI _winRewardText;
        private TextMeshProUGUI _winFactText;
        private UnityEngine.UI.Image _winFactOrbImg;
        private TextMeshProUGUI _winNextBtnLabel;
        private readonly UnityEngine.UI.Image[] _winStarImages = new UnityEngine.UI.Image[3];

        // VIP & Settings
        private TextMeshProUGUI _vipStatusText;
        private TextMeshProUGUI _vipPriceBtnLabel;
        private UnityEngine.UI.Slider _musicSlider;
        private UnityEngine.UI.Slider _sfxSlider;
        private TextMeshProUGUI _sfxPercentText;
        private UnityEngine.UI.Image _musicToggleTrack;
        private RectTransform _musicToggleKnob;
        private UnityEngine.UI.Image _hapticsToggleTrack;
        private RectTransform _hapticsToggleKnob;
        private UnityEngine.UI.Image _motionToggleTrack;
        private RectTransform _motionToggleKnob;
        private UnityEngine.UI.Image _tierBadgeToggleTrack;
        private RectTransform _tierBadgeToggleKnob;
        private UnityEngine.UI.Image _largeTextToggleTrack;
        private RectTransform _largeTextToggleKnob;
        private TextMeshProUGUI _pauseHeadingText;
        private TextMeshProUGUI _pauseSubText;
        private GameObject _pauseResumeBtn;
        private GameObject _pauseHomeDoneBtn;
        private GameObject _pauseRestartBtn;
        private GameObject _pauseHomeBtn;
        private GameObject _pauseRestoreBtn;
        private GameObject _pauseSupportBtn;
        private readonly UnityEngine.UI.Image[] _bgmTrackImgs = new UnityEngine.UI.Image[3];
        private readonly TextMeshProUGUI[] _bgmTrackLabels = new TextMeshProUGUI[3];
        private TextMeshProUGUI _musicMuteBtnLabel;
        private TextMeshProUGUI _hapticsBtnLabel;

        // Consent & Age Gate / Reset Data
        private UnityEngine.UI.Image _age13ToggleTrack;
        private RectTransform _age13ToggleKnob;
        private bool _age13Confirmed = true;
        private TextMeshProUGUI _resetDataBtnLabel;
        private float _resetArmedUntil = -10f;

        private Coroutine _toastRoutine;
        private Coroutine _scoreAnimRoutine;
        private int _displayedScore;
        private InputAction _androidBackAction;
        private int _lastBackFrame = -1;

        private void Awake()
        {
            EnsureEventSystem();
            BuildCanvasHierarchy();
            _androidBackAction = new InputAction("AndroidBack", InputActionType.Button);
            _androidBackAction.AddBinding("<Keyboard>/escape");
            _androidBackAction.AddBinding("*/{Back}");
            _androidBackAction.AddBinding("*/{Cancel}");
            _androidBackAction.performed += _ => HandleBackPressed();
            _androidBackAction.Enable();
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
            StartCoroutine(RunSplashRoutine());
        }

        private void OnDestroy()
        {
            UnbindEvents();
            if (_androidBackAction != null)
            {
                _androidBackAction.Disable();
                _androidBackAction.Dispose();
                _androidBackAction = null;
            }
        }

        private void Update()
        {
            // Fallback poll in case a virtual keyboard/platform bypasses action callbacks
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                HandleBackPressed();
        }

        public void HandleBackPressed()
        {
            if (Time.frameCount == _lastBackFrame) return;
            _lastBackFrame = Time.frameCount;

            if (_consentPanel != null && _consentPanel.gameObject.activeSelf)
            {
                if (_exitConfirmPanel != null) _exitConfirmPanel.gameObject.SetActive(true);
                return;
            }
            if (_exitConfirmPanel != null && _exitConfirmPanel.gameObject.activeSelf)
            {
                AudioManager.Instance?.PlayUiClick();
                _exitConfirmPanel.gameObject.SetActive(false);
                return;
            }
            if (_howToPlayPanel != null && _howToPlayPanel.gameObject.activeSelf)
            {
                AudioManager.Instance?.PlayUiClick();
                _howToPlayPanel.gameObject.SetActive(false);
                return;
            }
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
                AudioManager.Instance?.PlayUiClick();
                _pausePanel.gameObject.SetActive(false);
                if (GameManager.Instance != null && GameManager.Instance.State == GameState.Paused)
                    GameManager.Instance.ResumeRun();
                return;
            }
            if (GameManager.Instance != null && GameManager.Instance.State == GameState.Playing)
            {
                GameManager.Instance.PauseRun();
                return;
            }
            if (GameManager.Instance != null && GameManager.Instance.State == GameState.Title && _exitConfirmPanel != null)
            {
                AudioManager.Instance?.PlayUiClick();
                _exitConfirmPanel.gameObject.SetActive(true);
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
            _hudPanel.gameObject.AddComponent<SafeAreaFitter>();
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
            _howToPlayPanel = BuildHowToPlayPanel(root);
            _consentPanel = BuildConsentPanel(root);
            _exitConfirmPanel = BuildExitConfirmPanel(root);
            _splashPanel = BuildSplashPanel(root);
            _fadeGroup = BuildFadeOverlay(root);
            _warpOverlay = BuildWarpOverlay(root);
        }

        private RectTransform BuildSplashPanel(RectTransform root)
        {
            var panel = UiKit.CreatePanel(root, "SplashPanel", Vector2.zero, Vector2.one, Palette.SpaceDeep);

            var bgRt = UiKit.CreateEmptyRect(panel, "SplashSpaceBackdrop", Vector2.zero, Vector2.one);
            var bgImg = bgRt.gameObject.AddComponent<UnityEngine.UI.Image>();
            bgImg.sprite = Resources.Load<Sprite>("Cosmic/SpaceBackdrop");
            bgImg.color = bgImg.sprite != null ? new Color(1f, 1f, 1f, 0.96f) : Palette.SpaceDeep;
            bgImg.preserveAspect = false;
            bgImg.raycastTarget = true;

            // Tap anywhere to launch immediately
            var btn = panel.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.transition = UnityEngine.UI.Selectable.Transition.None;
            btn.onClick.AddListener(() => _splashDismissed = true);

            // Top Studio Pill ("SIDQ COSMIC ENGINE")
            var studioPill = UiKit.CreateGlassPanel(panel, "SplashStudioPill", new Vector2(0.5f, 1f),
                new Vector2(390f, 52f),
                new Color(0.08f, 0.13f, 0.28f, 0.85f), new Color(0.04f, 0.07f, 0.16f, 0.92f),
                new Color(0.22f, 0.74f, 0.97f, 0.34f), new Color(1f, 1f, 1f, 0.25f), 26);
            studioPill.anchoredPosition = new Vector2(0f, -154f);
            UiKit.CreateTmp(studioPill, "StudioText", "SIDQ COSMIC ENGINE", 20f, FontStyles.Bold, Palette.IceBlue,
                Vector2.zero, new Vector2(360f, 36f));

            // Center 360px Dual-Ring Orbiting Emblem w/ 3-World Realistic Orbs around Sun Core
            var emblem = UiKit.CreateEmptyRect(panel, "SplashEmblem", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            emblem.anchoredPosition = new Vector2(0f, 200f);
            emblem.sizeDelta = new Vector2(380f, 380f);

            UiKit.CreateIconImage(emblem, "OuterRing", SpriteFactory.GetGlowingRingSprite(new Color(0.22f, 0.74f, 0.97f, 0.42f)),
                Vector2.zero, new Vector2(360f, 360f), new Color(0.22f, 0.74f, 0.97f, 0.45f));
            UiKit.CreateIconImage(emblem, "InnerRing", SpriteFactory.GetGlowingRingSprite(new Color(0.98f, 0.75f, 0.14f, 0.48f)),
                Vector2.zero, new Vector2(276f, 276f), new Color(0.98f, 0.75f, 0.14f, 0.45f));

            _splashOrbRing = UiKit.CreateEmptyRect(emblem, "SplashOrbRing", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _splashOrbRing.sizeDelta = new Vector2(360f, 360f);
            UiKit.CreateIconImage(_splashOrbRing, "OrbitSpace", SpriteFactory.GetTierSprite(8, "planets"),
                new Vector2(0f, 174f), new Vector2(68f, 68f), Color.white);
            UiKit.CreateIconImage(_splashOrbRing, "OrbitFruits", SpriteFactory.GetTierSprite(10, "fruits"),
                new Vector2(-150f, -88f), new Vector2(64f, 64f), Color.white);
            UiKit.CreateIconImage(_splashOrbRing, "OrbitOcean", SpriteFactory.GetTierSprite(10, "ocean"),
                new Vector2(150f, -88f), new Vector2(64f, 64f), Color.white);

            UiKit.CreateIconImage(emblem, "CoreSunGlow", SpriteFactory.GetGlowSprite(Palette.AccentGold),
                Vector2.zero, new Vector2(210f, 210f), new Color(0.98f, 0.75f, 0.14f, 0.42f));
            UiKit.CreateIconImage(emblem, "CoreSun", SpriteFactory.GetTierSprite(10, "planets"),
                Vector2.zero, new Vector2(154f, 154f), Color.white);

            // Stacked Two-Tone Logo Crest ("COSMOS" / "MERGE")
            var cShadow = UiKit.CreateTmp(panel, "SplashCosmosShadow", "COSMOS", 96f, FontStyles.Bold, new Color(0f, 0f, 0f, 0.48f),
                new Vector2(0f, -104f), new Vector2(820f, 110f));
            cShadow.raycastTarget = false;
            var cText = UiKit.CreateTmp(panel, "SplashCosmos", "COSMOS", 96f, FontStyles.Bold, Palette.IceBlue,
                new Vector2(0f, -98f), new Vector2(820f, 110f));
            cText.raycastTarget = false;

            var mShadow = UiKit.CreateTmp(panel, "SplashMergeShadow", "MERGE", 90f, FontStyles.Bold, new Color(0f, 0f, 0f, 0.52f),
                new Vector2(0f, -198f), new Vector2(820f, 104f));
            mShadow.raycastTarget = false;
            var mText = UiKit.CreateTmp(panel, "SplashMerge", "MERGE", 90f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, -192f), new Vector2(820f, 104f));
            mText.raycastTarget = false;

            var subPill = UiKit.CreateGlassPanel(panel, "SplashSubPill", new Vector2(0.5f, 0.5f),
                new Vector2(460f, 54f),
                new Color(0.08f, 0.13f, 0.28f, 0.85f), new Color(0.04f, 0.07f, 0.16f, 0.92f),
                new Color(0.58f, 0.77f, 1f, 0.26f), new Color(1f, 1f, 1f, 0.22f), 27);
            subPill.anchoredPosition = new Vector2(0f, -296f);
            UiKit.CreateTmp(subPill, "SubText", "3 WORLDS  •  33 DISCOVERIES", 22f, FontStyles.Bold, Palette.UiTextSecondary,
                Vector2.zero, new Vector2(430f, 38f));

            // Bottom Progress Bar + Prompt
            var track = UiKit.CreateGlassPanel(panel, "SplashProgTrack", new Vector2(0.5f, 0f),
                new Vector2(640f, 20f),
                new Color(0.06f, 0.10f, 0.22f, 0.92f), new Color(0.03f, 0.06f, 0.14f, 0.96f),
                new Color(0.58f, 0.77f, 1f, 0.26f), new Color(1f, 1f, 1f, 0.14f), 10);
            track.anchoredPosition = new Vector2(0f, 210f);
            _splashProgFill = UiKit.CreateEmptyRect(track, "SplashProgFill", new Vector2(0f, 0f), new Vector2(0f, 1f));
            _splashProgFill.pivot = new Vector2(0f, 0.5f);
            _splashProgFill.anchoredPosition = Vector2.zero;
            _splashProgFill.sizeDelta = new Vector2(64f, 0f);
            var fillImg = _splashProgFill.gameObject.AddComponent<UnityEngine.UI.Image>();
            fillImg.sprite = SpriteFactory.GetGlassPanelSprite("splash_prog_fill",
                Palette.NeonCyan, Palette.MintTop, new Color(0.75f, 0.96f, 1f, 0.5f), Color.white, 10);
            fillImg.type = UnityEngine.UI.Image.Type.Sliced;

            var prompt = UiKit.CreateTmp(panel, "SplashPrompt", "TAP ANYWHERE TO LAUNCH", 24f, FontStyles.Bold, Palette.IceBlue,
                new Vector2(0f, 140f), new Vector2(560f, 44f));
            prompt.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            prompt.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            prompt.rectTransform.anchoredPosition = new Vector2(0f, 142f);

            return panel;
        }

        private IEnumerator RunSplashRoutine()
        {
            if (_splashPanel == null) yield break;
            float elapsed = 0f;
            const float duration = 2.15f;
            while (elapsed < duration && !_splashDismissed)
            {
                elapsed += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(elapsed / duration);
                if (_splashProgFill != null)
                    _splashProgFill.sizeDelta = new Vector2(Mathf.Lerp(40f, 640f, Ease.OutCubic(p)), 0f);
                yield return null;
            }

            if (_splashProgFill != null)
                _splashProgFill.sizeDelta = new Vector2(640f, 0f);

            var cg = _splashPanel.gameObject.AddComponent<CanvasGroup>();
            yield return Ease.Tween(0.28f, t => cg.alpha = 1f - t, Ease.OutCubic, unscaled: true);
            _splashPanel.gameObject.SetActive(false);

            if (SaveService.Instance != null && !SaveService.Instance.Data.hasAcceptedPrivacyAndAgeGate &&
                GameManager.Instance != null && GameManager.Instance.State == GameState.Title &&
                _consentPanel != null)
            {
                ShowModalPanel(_consentPanel);
            }
        }

        private void SelectHomeTheme(string themeId)
        {
            AudioManager.Instance?.PlayUiClick();
            GameManager.Instance?.SelectTheme(themeId);
            RefreshStaticLabels();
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

            var safeTitle = UiKit.CreateEmptyRect(panel, "HomeSafeLayer", Vector2.zero, Vector2.one);
            safeTitle.gameObject.AddComponent<SafeAreaFitter>();

            // HomeHubView (HomeScreen.tsx layout) + external Modal triggers
            _homeHub = new HomeHubView(
                safeTitle,
                LaunchLevelWithWarp,
                LaunchEndlessWithWarp,
                SpawnUiTapRipple,
                () => { AudioManager.Instance?.PlayUiClick(); _modals?.OpenLevelMap(); },
                () => { AudioManager.Instance?.PlayUiClick(); _modals?.OpenAtlas(); },
                () => { AudioManager.Instance?.PlayUiClick(); _modals?.OpenHallOfFame(); },
                OpenVipModal,
                SelectHomeTheme);

            // Sleek Floating Top Home HUD (HomeScreen.tsx: Coin pill left; Gift, Chest, VIP pill, Settings right)
            var topUtility = UiKit.CreateEmptyRect(safeTitle, "HomeTopBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            topUtility.sizeDelta = new Vector2(1000f, 112f);
            topUtility.anchoredPosition = new Vector2(0f, -138f);
            _homeTopBar = topUtility;

            // Left: Glassmorphic Coin Pill + '+' VIP shortcut (widened to balance top-bar rhythm)
            var coinPill = UiKit.CreateGlassPanel(topUtility, "CoinGlassPill", new Vector2(0.5f, 0.5f),
                new Vector2(312f, 88f),
                new Color(0.08f, 0.13f, 0.27f, 0.88f),
                new Color(0.04f, 0.06f, 0.16f, 0.94f),
                Palette.GlassStrokeSubtle,
                Palette.GlassSpecularSubtle,
                44, withShadow: true, shadowAlpha: 0.40f);
            coinPill.anchoredPosition = new Vector2(-336f, 0f);
            UiKit.CreateIconImage(coinPill, "CoinIcon", SpriteFactory.GetCoinIcon(),
                new Vector2(-104f, 0f), new Vector2(54f, 54f), Color.white);
            _homeCoinsText = UiKit.CreateTmp(coinPill, "HomeCoins", "300", 36f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(-6f, 0f), new Vector2(132f, 46f), TextAlignmentOptions.Left);

            var plusSlot = UiKit.CreateGlassCircleButton(coinPill, "CoinPlusBtn", new Vector2(106f, 0f), 54f,
                SpriteFactory.GetPlusIcon(), Palette.SpaceDeep, new Vector2(32f, 32f),
                OpenVipModal);
            plusSlot.GetComponent<UnityEngine.UI.Image>().sprite = SpriteFactory.GetGlassPanelSprite(
                "coin_plus_green", Palette.MintTop, Palette.MintBot,
                new Color(0.65f, 1f, 0.85f, 0.50f), Palette.GlassSpecularSubtle, 27);

            // Right: Daily Gift, Star Chest, Compact VIP Pill, Neutral Settings Gear
            _dailyBtn = UiKit.CreateGlassCircleButton(topUtility, "DailyBonusSlot", new Vector2(24f, 12f), 84f,
                SpriteFactory.GetGiftIcon(), Palette.SuccessMint, new Vector2(46f, 46f),
                OnClaimDailyPressed);
            var dailyRt = _dailyBtn.GetComponent<RectTransform>();
            var dailyBadge = UiKit.CreateGlassPanel(dailyRt, "DailyBadge", new Vector2(0.5f, 0.5f),
                new Vector2(92f, 30f), new Color(0.02f, 0.44f, 0.32f, 0.98f), new Color(0.01f, 0.24f, 0.17f, 0.98f),
                new Color(0.08f, 0.78f, 0.54f, 0.65f), Palette.GlassSpecularSubtle, 15);
            dailyBadge.anchoredPosition = new Vector2(0f, -35f);
            _dailyBtnLabel = UiKit.CreateTmp(dailyBadge, "DailyLbl", "+100", 22f, FontStyles.Bold, Color.white,
                Vector2.zero, new Vector2(86f, 26f));
            UiKit.CreateTmp(dailyRt, "DailyCaption", Loc.Get("home.daily"), 22f, FontStyles.Bold, Palette.UiTextSecondary,
                new Vector2(0f, -64f), new Vector2(114f, 28f));
            var dotImg = UiKit.CreateIconImage(dailyRt, "DailyAlertDot", SpriteFactory.GetCircleSprite("daily_dot", Palette.SuccessMint, Palette.MintTop),
                new Vector2(28f, 28f), new Vector2(16f, 16f));
            _dailyAlertDot = dotImg.gameObject;

            _starChestBtn = UiKit.CreateGlassCircleButton(topUtility, "StarChestSlot", new Vector2(148f, 12f), 84f,
                SpriteFactory.GetChestIcon(), Palette.AccentGold, new Vector2(46f, 46f),
                OnClaimStarChestPressed);
            var chestRt = _starChestBtn.GetComponent<RectTransform>();
            var chestBadge = UiKit.CreateGlassPanel(chestRt, "ChestBadge", new Vector2(0.5f, 0.5f),
                new Vector2(94f, 30f), new Color(0.18f, 0.15f, 0.08f, 0.98f), new Color(0.08f, 0.06f, 0.03f, 0.98f),
                new Color(0.98f, 0.75f, 0.14f, 0.55f), Palette.GlassSpecularSubtle, 15);
            chestBadge.anchoredPosition = new Vector2(0f, -35f);
            _starChestLabel = UiKit.CreateTmp(chestBadge, "ChestLbl", "0/10", 22f, FontStyles.Bold, Palette.AccentGold,
                Vector2.zero, new Vector2(88f, 26f));
            UiKit.CreateTmp(chestRt, "ChestCaption", Loc.Get("home.chest"), 22f, FontStyles.Bold, Palette.UiTextSecondary,
                new Vector2(0f, -64f), new Vector2(114f, 28f));
            var chestDotImg = UiKit.CreateIconImage(chestRt, "ChestAlertDot", SpriteFactory.GetCircleSprite("chest_dot", Palette.AccentGold, Palette.GoldTop),
                new Vector2(28f, 28f), new Vector2(16f, 16f));
            _starChestDot = chestDotImg.gameObject;
            _starChestDot.SetActive(false);

            // Compact VIP Pill button in top bar (gold/violet reserved for VIP)
            var topVipBtn = UiKit.CreateGlassButton(topUtility, "HomeVipTopBtn", "",
                Palette.VipTop, Palette.VipBot, new Color(0.98f, 0.75f, 0.14f, 0.45f), Palette.UiTextPrimary,
                new Vector2(294f, 8f), new Vector2(132f, 78f), OpenVipModal, 24f, 24);
            var topVipRt = topVipBtn.GetComponent<RectTransform>();
            UiKit.CreateIconImage(topVipRt, "TopVipCrown", SpriteFactory.GetCrownIcon(),
                new Vector2(-34f, 0f), new Vector2(38f, 38f), Palette.AccentGold);
            UiKit.CreateTmp(topVipRt, "TopVipTxt", Loc.Get("home.nav_vip"), 26f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(20f, 0f), new Vector2(72f, 36f));

            var homeSettingsBtn = UiKit.CreateGlassCircleButton(topUtility, "HomeSettingsSlot", new Vector2(434f, 12f), 84f,
                SpriteFactory.GetGearIconSprite(), Palette.UiTextSecondary, new Vector2(46f, 46f),
                () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    ShowModalPanel(_pausePanel);
                });
            UiKit.CreateTmp(homeSettingsBtn.GetComponent<RectTransform>(), "SettingsCaption", Loc.Get("home.settings"), 22f, FontStyles.Bold, Palette.UiTextSecondary,
                new Vector2(0f, -64f), new Vector2(128f, 28f));

            return panel;
        }

        private RectTransform BuildHudPanel(RectTransform root)
        {
            var panel = UiKit.CreateEmptyRect(root, "HudPanel", Vector2.zero, Vector2.one);

            // 1. Compact Glass Status Bar: Level + Score + Mode + Pause (neutral framing, single Pause/Settings button)
            var topBar = UiKit.CreateGlassPanel(panel, "TopStatusStrip", new Vector2(0.5f, 1f),
                new Vector2(1000f, 88f),
                new Color(0.08f, 0.13f, 0.28f, 0.88f),
                new Color(0.04f, 0.06f, 0.15f, 0.94f),
                Palette.GlassStrokeSubtle,
                Palette.GlassSpecularSubtle,
                28, withShadow: true, shadowAlpha: 0.38f);
            topBar.anchoredPosition = new Vector2(0f, -132f);
            _hudTopStrip = topBar;

            // Left: Level number (or infinity icon for Endless)
            var lvlCrest = UiKit.CreateGlassPanel(topBar, "LevelCrest", new Vector2(0.5f, 0.5f),
                new Vector2(148f, 72f),
                new Color(0.06f, 0.20f, 0.34f, 0.88f),
                new Color(0.03f, 0.10f, 0.20f, 0.95f),
                Palette.GlassStrokeFocus,
                Palette.GlassSpecularSubtle, 22);
            lvlCrest.anchoredPosition = new Vector2(-404f, 0f);
            _hudLvlStarImg = UiKit.CreateIconImage(lvlCrest, "LvlStar", SpriteFactory.GetStarSprite(),
                new Vector2(-34f, 0f), new Vector2(44f, 44f), Palette.NeonCyan);
            _hudEndlessInfImg = UiKit.CreateIconImage(lvlCrest, "EndlessInf", SpriteFactory.GetInfinityIcon(),
                Vector2.zero, new Vector2(54f, 54f), Palette.NeonCyan);
            _hudEndlessInfImg.gameObject.SetActive(false);
            _hudPrimaryLabel = UiKit.CreateTmp(lvlCrest, "LevelCaption", "3", 36f, FontStyles.Bold, Palette.NeonCyan,
                new Vector2(22f, 0f), new Vector2(72f, 44f));
            _hudDropsText = UiKit.CreateTmp(lvlCrest, "HudDrops", "", 1f, FontStyles.Bold, Palette.UiTextMuted,
                new Vector2(0f, -40f), new Vector2(1f, 1f));

            // Center: Hero Score + Cosmic Fever meter (cleanly dedicated to score without cramped micro target counter)
            var scoreCrest = UiKit.CreateGlassPanel(topBar, "PointsCrest", new Vector2(0.5f, 0.5f),
                new Vector2(304f, 72f),
                new Color(0.10f, 0.14f, 0.28f, 0.88f),
                new Color(0.05f, 0.07f, 0.16f, 0.95f),
                Palette.GlassStrokeSubtle,
                Palette.GlassSpecularSubtle, 22);
            scoreCrest.anchoredPosition = new Vector2(-158f, 0f);
            _hudGoalLabel = UiKit.CreateTmp(scoreCrest, "PointsCaption", "", 1f, FontStyles.Bold, Palette.AccentGold,
                Vector2.zero, new Vector2(1f, 1f));
            _hudPrimaryValue = UiKit.CreateTmp(scoreCrest, "ScoreValue", "0", 40f, FontStyles.Bold, Color.white,
                new Vector2(0f, 8f), new Vector2(276f, 44f));
            _hudGoalIcon = UiKit.CreateIconImage(scoreCrest, "GoalIcon", SpriteFactory.GetStarSprite(), Vector2.zero, Vector2.one, Color.clear);
            _hudGoalIcon.gameObject.SetActive(false);
            _hudGoalValue = UiKit.CreateTmp(scoreCrest, "GoalVal", "", 1f, FontStyles.Bold, Color.clear, Vector2.zero, Vector2.one);

            // Combo -> Cosmic Fever 3-segment meter + 2X badge neatly nested inside Score Crest
            var feverGauge = UiKit.CreateRoundedPanel(scoreCrest, "FeverGaugeBar", new Vector2(0.5f, 0.5f), new Vector2(148f, 10f), Palette.SpaceDeep, 5);
            feverGauge.anchoredPosition = new Vector2(0f, -22f);
            float[] segX = { -46f, 0f, 46f };
            for (int s = 0; s < 3; s++)
            {
                var seg = UiKit.CreateRoundedPanel(feverGauge, $"FeverSeg_{s}", new Vector2(0.5f, 0.5f), new Vector2(42f, 6f),
                    new Color(1f, 1f, 1f, 0.16f), 3);
                seg.anchoredPosition = new Vector2(segX[s], 0f);
                _feverSegments[s] = seg.GetComponent<UnityEngine.UI.Image>();
            }

            var feverPill = UiKit.CreateRoundedPanel(scoreCrest, "FeverBadge", new Vector2(0.5f, 0.5f), new Vector2(146f, 24f), Palette.AccentGold, 12);
            feverPill.anchoredPosition = new Vector2(0f, -22f);
            UiKit.CreateTmp(feverPill, "FeverTxt", "2X FEVER!", 18f, FontStyles.Bold, Palette.SpaceDeep, Vector2.zero, new Vector2(138f, 24f));
            _hudFeverBadge = feverPill.gameObject;
            _hudFeverBadge.SetActive(false);

            // Right: Context-Aware Mode Pill (Timer Countdown OR Remaining Drops OR Relaxed/Endless)
            var timerPill = UiKit.CreateGlassPanel(topBar, "TimerPill", new Vector2(0.5f, 0.5f),
                new Vector2(236f, 72f),
                new Color(0.10f, 0.14f, 0.28f, 0.88f),
                new Color(0.05f, 0.07f, 0.16f, 0.95f),
                Palette.GlassStrokeSubtle,
                Palette.GlassSpecularSubtle, 22);
            timerPill.anchoredPosition = new Vector2(130f, 0f);
            _hudModeIcon = UiKit.CreateIconImage(timerPill, "TimerClockIcon", SpriteFactory.GetClockIcon(),
                new Vector2(-82f, 0f), new Vector2(38f, 38f), Palette.UiTextSecondary);
            _hudTimerText = UiKit.CreateTmp(timerPill, "HudTimer", Loc.Get("hud.relaxed"), 27f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(20f, 0f), new Vector2(160f, 44f));
            _hudCoinsText = UiKit.CreateTmp(timerPill, "HudCoins", "", 1f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, -40f), new Vector2(1f, 1f));

            var pauseBtn = UiKit.CreateGlassButton(topBar, "PauseButton", "",
                new Color(0.13f, 0.20f, 0.38f, 0.92f),
                new Color(0.06f, 0.09f, 0.20f, 0.96f),
                Palette.GlassStrokeSubtle, Palette.UiTextPrimary,
                new Vector2(434f, 0f), new Vector2(92f, 72f), () => GameManager.Instance?.PauseRun(), 32f, 22);
            UiKit.CreateIconImage(pauseBtn.GetComponent<RectTransform>(), "PauseIcon", SpriteFactory.GetPauseIcon(),
                Vector2.zero, new Vector2(36f, 36f), Palette.UiTextPrimary);

            // 2. Queue & Prominent Goal Strip (zero-overlap layout even when Emergency Rescue appears)
            var queueBar = UiKit.CreateGlassPanel(panel, "QueueAndGoalStrip", new Vector2(0.5f, 1f),
                new Vector2(1000f, 92f),
                new Color(0.08f, 0.13f, 0.27f, 0.88f),
                new Color(0.04f, 0.06f, 0.15f, 0.94f),
                Palette.GlassStrokeSubtle,
                Palette.GlassSpecularSubtle,
                26, withShadow: true, shadowAlpha: 0.36f);
            queueBar.anchoredPosition = new Vector2(0f, -228f);
            _hudQueueStrip = queueBar;

            float[] qX = { -420f, -296f, -214f };
            float[] qSize = { 74f, 58f, 44f };
            for (int i = 0; i < 3; i++)
            {
                if (i == 0)
                {
                    var swapRing = UiKit.CreateIconImage(queueBar, "ActiveCyanRing", SpriteFactory.GetGlowingRingSprite(Palette.NeonCyan),
                        new Vector2(qX[i], 0f), new Vector2(86f, 86f));
                    swapRing.raycastTarget = true;
                    var swapBtn = swapRing.gameObject.AddComponent<UnityEngine.UI.Button>();
                    swapBtn.transition = Selectable.Transition.None;
                    UiKit.AttachSpringPress(swapRing.gameObject, 0.92f);
                    swapBtn.onClick.AddListener(OnSwapQueuePressed);

                    var swapBadge = UiKit.CreateRoundedPanel(queueBar, "SwapBadge", new Vector2(0.5f, 0.5f),
                        new Vector2(42f, 42f), Palette.UiPanelElevated, 21);
                    swapBadge.anchoredPosition = new Vector2((qX[0] + qX[1]) * 0.5f, 0f);
                    var swapBadgeBtn = swapBadge.gameObject.AddComponent<UnityEngine.UI.Button>();
                    swapBadgeBtn.targetGraphic = swapBadge.GetComponent<UnityEngine.UI.Image>();
                    UiKit.AttachSpringPress(swapBadge.gameObject, 0.90f);
                    swapBadgeBtn.onClick.AddListener(OnSwapQueuePressed);
                    UiKit.CreateIconImage(swapBadge, "SwapArrows", SpriteFactory.GetSwapIcon(),
                        Vector2.zero, new Vector2(28f, 28f), Palette.NeonCyan);
                }

                _queueImages[i] = UiKit.CreateIconImage(queueBar, $"QueueOrb_{i}", null,
                    new Vector2(qX[i], 0f), new Vector2(qSize[i], qSize[i]));
                if (i == 2) _thirdQueueSlotGo = _queueImages[i].gameObject;
            }

            // Emergency Rescue Booster Pill (x=-126, right edge -52 => +36px clear separation from GoalIcon at +18!)
            var emergPill = UiKit.CreateGlassPanel(queueBar, "EmergencyBoostBtn", new Vector2(0.5f, 0.5f),
                new Vector2(148f, 58f), Palette.CyanTop, Palette.CyanBot,
                Palette.GlassStrokeFocus, Palette.GlassSpecularSubtle, 20);
            emergPill.anchoredPosition = new Vector2(-126f, 0f);
            var emergBtn = emergPill.gameObject.AddComponent<UnityEngine.UI.Button>();
            emergBtn.targetGraphic = emergPill.GetComponent<UnityEngine.UI.Image>();
            UiKit.AttachSpringPress(emergPill.gameObject, 0.93f);
            emergBtn.onClick.AddListener(OnEmergencyBoosterPressed);
            _emergencyBtnLabel = UiKit.CreateTmp(emergPill, "EmergTxt", Loc.Get("hud.emerg.drops"), 22f, FontStyles.Bold, Palette.SpaceDeep,
                Vector2.zero, new Vector2(138f, 44f));
            _emergencyBtnLabel.enableAutoSizing = true;
            _emergencyBtnLabel.fontSizeMin = 18f;
            _emergencyBtnLabel.fontSizeMax = 22f;
            _emergencyBtnGo = emergPill.gameObject;
            _emergencyBtnGo.SetActive(false);

            // Prominent Named Goal & Companion Dual-Target Icon + Readout (30pt readable display)
            _hudBannerGoalIcon = UiKit.CreateIconImage(queueBar, "BannerGoalIcon", SpriteFactory.GetStarSprite(),
                new Vector2(18f, 0f), new Vector2(68f, 68f));
            _hudBannerSecHolder = UiKit.CreateRoundedPanel(queueBar, "BannerSecBadge", new Vector2(0.5f, 0.5f),
                new Vector2(44f, 44f), new Color(0.05f, 0.08f, 0.18f, 0.96f), 22);
            _hudBannerSecHolder.anchoredPosition = new Vector2(46f, -18f);
            _hudBannerSecIcon = UiKit.CreateIconImage(_hudBannerSecHolder, "BannerSecIcon", SpriteFactory.GetStarSprite(),
                Vector2.zero, new Vector2(36f, 36f));
            _hudBannerSecHolder.gameObject.SetActive(false);

            _hudBannerGoalText = UiKit.CreateTmp(queueBar, "BannerGoalTxt", "Mars 0/1", 30f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(278f, 0f), new Vector2(390f, 62f), TextAlignmentOptions.Left);
            _hudBannerGoalText.enableAutoSizing = true;
            _hudBannerGoalText.fontSizeMin = 24f;
            _hudBannerGoalText.fontSizeMax = 30f;
            _hudBannerGoalText.textWrappingMode = TextWrappingModes.NoWrap;
            _hudBannerGoalText.overflowMode = TextOverflowModes.Ellipsis;

            // 3. Thumb-Reachable Bottom Power-Up Dock (neutral unified glass chrome; clear 22pt labels)
            var powerDock = UiKit.CreateEmptyRect(panel, "BottomPowerDock", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
            powerDock.pivot = new Vector2(0.5f, 0f);
            powerDock.sizeDelta = new Vector2(1000f, 104f);
            powerDock.anchoredPosition = new Vector2(0f, 24f);
            _hudPowerDock = powerDock;

            Color pFillTop = new Color(0.09f, 0.14f, 0.28f, 0.90f);
            Color pFillBot = new Color(0.04f, 0.07f, 0.17f, 0.95f);
            var powerConfigs = new (PowerUpKind kind, string label, string resPath)[]
            {
                (PowerUpKind.BlackHoleClear, Loc.Get("hud.power.clear"), "Cosmic/Power_BlackHole"),
                (PowerUpKind.MeteorStrike, Loc.Get("hud.power.meteor"), "Cosmic/Power_Meteor"),
                (PowerUpKind.GravityShake, Loc.Get("hud.power.shake"), "Cosmic/Power_Shake"),
                (PowerUpKind.CosmicUpgrade, Loc.Get("hud.power.upgrade"), "Cosmic/Power_Upgrade")
            };

            float[] slotX = { -372f, -124f, 124f, 372f };
            for (int i = 0; i < 4; i++)
            {
                var cfg = powerConfigs[i];
                var slot = UiKit.CreateGlassPanel(powerDock, $"PowerSlot_{i}", new Vector2(0.5f, 0.5f),
                    new Vector2(236f, 100f), pFillTop, pFillBot, Palette.GlassStrokeSubtle, Palette.GlassSpecularSubtle, 24,
                    withShadow: true, shadowAlpha: 0.36f);
                slot.anchoredPosition = new Vector2(slotX[i], 0f);
                _powerSlotRects[i] = slot;

                var btn = slot.gameObject.AddComponent<UnityEngine.UI.Button>();
                btn.targetGraphic = slot.GetComponent<UnityEngine.UI.Image>();
                UiKit.AttachSpringPress(slot.gameObject, 0.93f);
                int captured = i;
                btn.onClick.AddListener(() => OnPowerSlotPressed(powerConfigs[captured].kind));

                var sp = Resources.Load<Sprite>(cfg.resPath) ?? SpriteFactory.GetGlowingRingSprite(Palette.NeonCyan);
                UiKit.CreateIconImage(slot, "PowerIcon", sp, new Vector2(-68f, 0f), new Vector2(58f, 58f));

                var badge = UiKit.CreateRoundedPanel(slot, "CostBadge", new Vector2(0.5f, 0.5f), new Vector2(124f, 34f), Palette.NeonCyan, 16);
                badge.anchoredPosition = new Vector2(44f, 22f);
                var badgeImg = badge.GetComponent<UnityEngine.UI.Image>();
                badgeImg.raycastTarget = false;
                _powerCostBadges[i] = badgeImg;
                _powerCostLabels[i] = UiKit.CreateTmp(badge, "PowerCost", "100", 22f, FontStyles.Bold, Palette.SpaceDeep,
                    Vector2.zero, new Vector2(116f, 28f));
                _powerCostLabels[i].enableAutoSizing = true;
                _powerCostLabels[i].fontSizeMin = 18f;
                _powerCostLabels[i].fontSizeMax = 22f;
                _powerCostLabels[i].textWrappingMode = TextWrappingModes.NoWrap;

                UiKit.CreateTmp(slot, "PowerLbl", cfg.label, 22f, FontStyles.Bold, Palette.UiTextPrimary,
                    new Vector2(44f, -20f), new Vector2(124f, 30f));
            }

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
            var panel = UiKit.CreatePanel(root, "PauseModal", Vector2.zero, Vector2.one, new Color(0.01f, 0.02f, 0.06f, 0.91f));
            var card = UiKit.CreateGlassPanel(panel, "PauseCard", new Vector2(0.5f, 0.5f),
                new Vector2(920f, 1480f),
                new Color(0.08f, 0.13f, 0.28f, 0.98f),
                new Color(0.03f, 0.05f, 0.13f, 0.99f),
                Palette.GlassStrokeFocus,
                Palette.GlassSpecularSubtle, 40, withShadow: true, shadowAlpha: 0.60f);

            // Header bar: Gear badge + Dynamic Title + Close X button
            var iconTile = UiKit.CreateGlassPanel(card, "SettingsIconTile", new Vector2(0.5f, 0.5f), new Vector2(88f, 88f),
                new Color(0.08f, 0.24f, 0.40f, 0.96f), new Color(0.04f, 0.12f, 0.24f, 0.98f),
                Palette.GlassStrokeFocus, Palette.GlassSpecularSubtle, 24);
            iconTile.anchoredPosition = new Vector2(-374f, 608f);
            UiKit.CreateIconImage(iconTile, "SettingsGearBig", SpriteFactory.GetGearIconSprite(),
                Vector2.zero, new Vector2(52f, 52f), Palette.UiTextSecondary);
            _pauseHeadingText = UiKit.CreateTmp(card, "PauseHeading", Loc.Get("settings.title"), 42f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(-76f, 622f), new Vector2(450f, 50f), TextAlignmentOptions.Left);
            _pauseSubText = UiKit.CreateTmp(card, "PauseSub", Loc.Get("settings.sub"), 22f, FontStyles.Bold, Palette.IceBlue,
                new Vector2(-76f, 582f), new Vector2(460f, 32f), TextAlignmentOptions.Left);

            var closeBtn = UiKit.CreateGlassCircleButton(card, "PauseCloseBtn", new Vector2(374f, 608f), 74f,
                SpriteFactory.GetCloseIcon(), Palette.UiTextMuted, new Vector2(34f, 34f),
                () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    _pausePanel.gameObject.SetActive(false);
                    if (GameManager.Instance != null && GameManager.Instance.State == GameState.Paused)
                        GameManager.Instance.ResumeRun();
                });

            // Audio & Accessibility Container Box
            var audioBox = UiKit.CreateGlassPanel(card, "AudioBox", new Vector2(0.5f, 0.5f), new Vector2(840f, 528f),
                new Color(0.05f, 0.08f, 0.18f, 0.85f), new Color(0.025f, 0.045f, 0.11f, 0.92f),
                Palette.GlassStrokeSubtle, Palette.GlassSpecularSubtle, 28);
            audioBox.anchoredPosition = new Vector2(0f, 280f);

            // Music row + toggle switch + slider
            var musicRow = UiKit.CreateEmptyRect(audioBox, "MusicRowGlass", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            musicRow.sizeDelta = new Vector2(780f, 96f);
            musicRow.anchoredPosition = new Vector2(0f, 196f);
            UiKit.CreateIconImage(musicRow, "MusicIcon", SpriteFactory.GetMusicNoteIcon(),
                new Vector2(-346f, 18f), new Vector2(44f, 44f), Palette.SuccessMint);
            UiKit.CreateTmp(musicRow, "MusicLbl", Loc.Get("settings.music"), 25f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(-230f, 18f), new Vector2(150f, 36f), TextAlignmentOptions.Left);
            UiKit.CreateToggleSwitch(musicRow, "MusicToggleSwitch", new Vector2(316f, 18f), 110f, 52f,
                Palette.SuccessMint, () =>
                {
                    AudioManager.Instance?.ToggleMusicMuted();
                    AudioManager.Instance?.PlayUiClick();
                    RefreshStaticLabels();
                }, out _musicToggleTrack, out _musicToggleKnob);
            _musicMuteBtnLabel = UiKit.CreateTmp(musicRow, "MusicStateHidden", "ON", 1f, FontStyles.Bold, Color.clear,
                Vector2.zero, new Vector2(1f, 1f));
            _musicSlider = UiKit.CreateSlider(musicRow, "MusicSlider", new Vector2(0f, -26f), new Vector2(740f, 28f),
                v => AudioManager.Instance?.SetMusicVolume(v));

            // BGM Track Selector row (3 tracks)
            var bgmRow = UiKit.CreateEmptyRect(audioBox, "BgmTrackRow", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            bgmRow.sizeDelta = new Vector2(780f, 68f);
            bgmRow.anchoredPosition = new Vector2(0f, 98f);
            UiKit.CreateTmp(bgmRow, "BgmLbl", Loc.Get("settings.track"), 22f, FontStyles.Bold, Palette.IceBlue,
                new Vector2(-328f, 0f), new Vector2(110f, 36f), TextAlignmentOptions.Left);
            string[] shortTracks = { "DRIFT", "GROOVE", "CHILL" };
            float[] trackX = { -134f, 92f, 318f };
            for (int t = 0; t < 3; t++)
            {
                int trackIdx = t;
                var tBtn = UiKit.CreateGlassButton(bgmRow, $"BgmTrackBtn_{t}", shortTracks[t],
                    new Color(0.10f, 0.16f, 0.34f, 0.90f), new Color(0.05f, 0.08f, 0.18f, 0.95f),
                    Palette.NeonCyan, Palette.UiTextPrimary,
                    new Vector2(trackX[t], 0f), new Vector2(210f, 52f),
                    () =>
                    {
                        AudioManager.Instance?.PlayUiClick();
                        AudioManager.Instance?.SelectMusicTrack(trackIdx);
                        RefreshStaticLabels();
                    }, 22f, 18);
                _bgmTrackImgs[t] = tBtn.GetComponent<UnityEngine.UI.Image>();
                _bgmTrackLabels[t] = tBtn.GetComponentInChildren<TextMeshProUGUI>();
            }

            // SFX row + percent + slider
            var sfxRow = UiKit.CreateEmptyRect(audioBox, "SfxRowGlass", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            sfxRow.sizeDelta = new Vector2(780f, 96f);
            sfxRow.anchoredPosition = new Vector2(0f, -2f);
            UiKit.CreateIconImage(sfxRow, "SfxIcon", SpriteFactory.GetSpeakerIcon(),
                new Vector2(-346f, 18f), new Vector2(44f, 44f), Palette.NeonCyan);
            UiKit.CreateTmp(sfxRow, "SfxLbl", Loc.Get("settings.sfx"), 25f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(-210f, 18f), new Vector2(190f, 36f), TextAlignmentOptions.Left);
            _sfxPercentText = UiKit.CreateTmp(sfxRow, "SfxPct", "100%", 24f, FontStyles.Bold, Palette.NeonCyan,
                new Vector2(326f, 18f), new Vector2(96f, 36f), TextAlignmentOptions.Right);
            _sfxSlider = UiKit.CreateSlider(sfxRow, "SfxSlider", new Vector2(0f, -26f), new Vector2(740f, 28f),
                v =>
                {
                    AudioManager.Instance?.SetSfxVolume(v);
                    if (_sfxPercentText != null) _sfxPercentText.text = $"{Mathf.RoundToInt(v * 100f)}%";
                });

            // Accessibility & Comfort Row 1: Haptics | Reduced Motion
            var prefRow1 = UiKit.CreateEmptyRect(audioBox, "HapticsRowGlass", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            prefRow1.sizeDelta = new Vector2(780f, 64f);
            prefRow1.anchoredPosition = new Vector2(0f, -108f);

            UiKit.CreateTmp(prefRow1, "HapticsLbl", Loc.Get("settings.haptics"), 22f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(-276f, 0f), new Vector2(210f, 36f), TextAlignmentOptions.Left);
            UiKit.CreateToggleSwitch(prefRow1, "HapticsToggleSwitch", new Vector2(-94f, 0f), 94f, 46f,
                Palette.NeonCyan, () =>
                {
                    if (AudioManager.Instance == null) return;
                    AudioManager.Instance.SetHapticsEnabled(!AudioManager.Instance.HapticsEnabled);
                    AudioManager.Instance.PlayUiClick();
                    RefreshStaticLabels();
                }, out _hapticsToggleTrack, out _hapticsToggleKnob);
            _hapticsBtnLabel = UiKit.CreateTmp(prefRow1, "HapticsStateHidden", "ON", 1f, FontStyles.Bold, Color.clear,
                Vector2.zero, new Vector2(1f, 1f));

            UiKit.CreateTmp(prefRow1, "ReducedMotionLbl", Loc.Get("settings.reduced_motion"), 22f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(140f, 0f), new Vector2(246f, 36f), TextAlignmentOptions.Left);
            UiKit.CreateToggleSwitch(prefRow1, "MotionToggleSwitch", new Vector2(326f, 0f), 94f, 46f,
                Palette.NeonCyan, () =>
                {
                    var save = SaveService.Instance;
                    if (save == null) return;
                    save.SetReducedMotion(!save.Data.reducedMotion);
                    AudioManager.Instance?.PlayUiClick();
                    RefreshStaticLabels();
                }, out _motionToggleTrack, out _motionToggleKnob);

            // Accessibility Row 2: Tier Numbers (Colorblind) | Large Text Scaling
            var prefRow2 = UiKit.CreateEmptyRect(audioBox, "AccessRowGlass", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            prefRow2.sizeDelta = new Vector2(780f, 64f);
            prefRow2.anchoredPosition = new Vector2(0f, -186f);

            UiKit.CreateTmp(prefRow2, "TierBadgesLbl", Loc.Get("settings.tier_labels"), 22f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(-276f, 0f), new Vector2(210f, 36f), TextAlignmentOptions.Left);
            UiKit.CreateToggleSwitch(prefRow2, "TierBadgesToggleSwitch", new Vector2(-94f, 0f), 94f, 46f,
                Palette.NeonCyan, () =>
                {
                    var save = SaveService.Instance;
                    if (save == null) return;
                    save.SetColorblindTierBadges(!save.Data.colorblindTierBadges);
                    MergeItem.RefreshAllAccessibilityBadges();
                    AudioManager.Instance?.PlayUiClick();
                    RefreshStaticLabels();
                }, out _tierBadgeToggleTrack, out _tierBadgeToggleKnob);

            UiKit.CreateTmp(prefRow2, "LargeTextLbl", Loc.Get("settings.large_text"), 22f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(140f, 0f), new Vector2(246f, 36f), TextAlignmentOptions.Left);
            UiKit.CreateToggleSwitch(prefRow2, "LargeTextToggleSwitch", new Vector2(326f, 0f), 94f, 46f,
                Palette.NeonCyan, () =>
                {
                    var save = SaveService.Instance;
                    if (save == null) return;
                    save.SetLargeText(!save.Data.largeText);
                    UiKit.RefreshAllScaledTexts();
                    AudioManager.Instance?.PlayUiClick();
                    RefreshStaticLabels();
                }, out _largeTextToggleTrack, out _largeTextToggleKnob);

            // Living World Theme Switcher
            UiKit.CreateTmp(card, "ThemePickLabel", Loc.Get("settings.worlds"), 25f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, -24f), new Vector2(680f, 36f));

            var themeDefs = new (string id, string label, string iconPath, Color accent, float x)[]
            {
                ("planets", "UNIVERSE", "Cosmic/planet_5", Palette.NeonCyan, -274f),
                ("fruits", "FRUITS", "Cosmic/Fruits/fruit_2", Palette.SuccessMint, 0f),
                ("ocean", "OCEAN", "Cosmic/Ocean/ocean_6", Palette.IceBlue, 274f)
            };
            for (int i = 0; i < themeDefs.Length; i++)
            {
                var td = themeDefs[i];
                var slot = UiKit.CreateNeonBorderPanel(card, $"Switch_{td.id}", new Vector2(0.5f, 0.5f),
                    new Vector2(256f, 146f), new Color(0.05f, 0.08f, 0.18f, 0.96f), td.accent, 24);
                slot.anchoredPosition = new Vector2(td.x, -124f);
                _themeCardBorders[i] = slot.GetComponent<UnityEngine.UI.Image>();
                UiKit.CreateGlassPanel(slot, "InnerGlass", new Vector2(0.5f, 0.5f), new Vector2(248f, 138f),
                    new Color(0.12f, 0.18f, 0.36f, 0.72f), new Color(0.04f, 0.06f, 0.15f, 0.90f),
                    Palette.GlassStrokeSubtle, Palette.GlassSpecularSubtle, 22);

                var tBtn = slot.gameObject.AddComponent<UnityEngine.UI.Button>();
                tBtn.targetGraphic = _themeCardBorders[i];
                UiKit.AttachSpringPress(slot.gameObject, 0.94f);
                string capturedId = td.id;
                tBtn.onClick.AddListener(() => SwitchThemeFromSettings(capturedId));

                Sprite previewSp = Resources.Load<Sprite>(td.iconPath) ?? SpriteFactory.GetStarSprite();
                UiKit.CreateIconImage(slot, "ThemeOrb", previewSp, new Vector2(0f, 20f), new Vector2(68f, 68f));
                UiKit.CreateTmp(slot, "ThemeLbl", td.label, 23f, FontStyles.Bold, Palette.UiTextPrimary,
                    new Vector2(0f, -38f), new Vector2(210f, 34f));

                var lockImg = UiKit.CreateIconImage(slot, "ThemeLock", SpriteFactory.GetLockIcon(),
                    new Vector2(92f, 44f), new Vector2(30f, 30f), Palette.AccentGold);
                _themeLockIcons[i] = lockImg.gameObject;
                _themeLockIcons[i].SetActive(false);
            }

            // Primary Mint CTA (CONTINUE when Paused in-game; DONE when Settings opened from Home)
            var resumeBtn = UiKit.CreateTactile3DButton(card, "ResumeButton", Loc.Get("settings.continue"),
                Palette.MintTop, Palette.MintBot, Palette.MintLip,
                new Color(0.43f, 0.95f, 0.75f, 0.70f), Palette.SpaceDeep,
                new Vector2(0f, -296f), new Vector2(820f, 108f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    _pausePanel.gameObject.SetActive(false);
                    if (GameManager.Instance != null && GameManager.Instance.State == GameState.Paused)
                        GameManager.Instance.ResumeRun();
                }, 36f, withSheen: false);
            UiKit.CreateIconImage(resumeBtn.GetComponent<RectTransform>(), "ResumeArrow", SpriteFactory.GetPlayArrowIcon(),
                new Vector2(-210f, 0f), new Vector2(44f, 44f), Palette.SpaceDeep);
            _pauseResumeBtn = resumeBtn.transform.parent != null ? resumeBtn.transform.parent.gameObject : resumeBtn.gameObject;

            var homeDoneBtn = UiKit.CreateTactile3DButton(card, "SettingsDoneBtn", Loc.Get("settings.done"),
                Palette.MintTop, Palette.MintBot, Palette.MintLip,
                new Color(0.43f, 0.95f, 0.75f, 0.70f), Palette.SpaceDeep,
                new Vector2(0f, -296f), new Vector2(820f, 108f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    _pausePanel.gameObject.SetActive(false);
                }, 36f, withSheen: false);
            _pauseHomeDoneBtn = homeDoneBtn.transform.parent != null ? homeDoneBtn.transform.parent.gameObject : homeDoneBtn.gameObject;
            _pauseHomeDoneBtn.SetActive(false);

            // Middle Row: GO VIP (always) + RETRY/HOME (Paused only) OR RESTORE/SUPPORT (Home Settings only)
            var vipSettingsBtn = UiKit.CreateTactile3DButton(card, "SettingsVipBtn", Loc.Get("settings.go_vip"),
                Palette.VipTop, Palette.VipBot, Palette.VipLip,
                new Color(0.85f, 0.70f, 1f, 0.55f), Palette.FeverGold,
                new Vector2(-274f, -448f), new Vector2(256f, 88f), () =>
                {
                    _pausePanel.gameObject.SetActive(false);
                    OpenVipModal();
                }, 24f, withSheen: false);
            UiKit.CreateIconImage(vipSettingsBtn.GetComponent<RectTransform>(), "VipCrown", SpriteFactory.GetCrownIcon(),
                new Vector2(-84f, 0f), new Vector2(36f, 36f), Palette.AccentGold);

            var restartBtn = UiKit.CreateGlassButton(card, "PauseRestartButton", Loc.Get("settings.retry"),
                new Color(0.16f, 0.25f, 0.46f, 0.92f), new Color(0.08f, 0.13f, 0.28f, 0.96f),
                Palette.GlassStrokeSubtle, Palette.UiTextPrimary,
                new Vector2(0f, -448f), new Vector2(256f, 88f), () =>
                {
                    _pausePanel.gameObject.SetActive(false);
                    GameManager.Instance?.RestartRun();
                }, 24f, 24);
            UiKit.CreateIconImage(restartBtn.GetComponent<RectTransform>(), "RestartIcon", SpriteFactory.GetRefreshIcon(),
                new Vector2(-74f, 0f), new Vector2(34f, 34f));
            _pauseRestartBtn = restartBtn.gameObject;

            var homeBtn = UiKit.CreateGlassButton(card, "PauseHomeButton", Loc.Get("settings.home"),
                new Color(0.12f, 0.18f, 0.35f, 0.92f), new Color(0.05f, 0.08f, 0.18f, 0.96f),
                Palette.GlassStrokeSubtle, Palette.UiTextPrimary,
                new Vector2(274f, -448f), new Vector2(256f, 88f), () =>
                {
                    _pausePanel.gameObject.SetActive(false);
                    GameManager.Instance?.ReturnToTitle();
                }, 24f, 24);
            UiKit.CreateIconImage(homeBtn.GetComponent<RectTransform>(), "HomeIcon", SpriteFactory.GetHomeIcon(),
                new Vector2(-74f, 0f), new Vector2(34f, 34f));
            _pauseHomeBtn = homeBtn.gameObject;

            var restoreSettingsBtn = UiKit.CreateGlassButton(card, "SettingsRestoreBtn", Loc.Get("settings.restore"),
                new Color(0.10f, 0.17f, 0.34f, 0.92f), new Color(0.05f, 0.09f, 0.20f, 0.96f),
                Palette.GlassStrokeFocus, Palette.IceBlue,
                new Vector2(0f, -448f), new Vector2(256f, 88f), () =>
                {
                    OnRestoreVipPressed();
                }, 24f, 24);
            _pauseRestoreBtn = restoreSettingsBtn.gameObject;
            _pauseRestoreBtn.SetActive(false);

            var supportBtn = UiKit.CreateGlassButton(card, "SettingsSupportBtn", Loc.Get("settings.support"),
                new Color(0.10f, 0.17f, 0.34f, 0.92f), new Color(0.05f, 0.09f, 0.20f, 0.96f),
                Palette.GlassStrokeSubtle, Palette.UiTextPrimary,
                new Vector2(274f, -448f), new Vector2(256f, 88f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    OpenLegalUrl(Loc.SupportUrl);
                }, 24f, 24);
            _pauseSupportBtn = supportBtn.gameObject;
            _pauseSupportBtn.SetActive(false);

            // Split Footer Utility Row: HOW TO PLAY | PRIVACY & TERMS | RESET DATA
            UiKit.CreateGlassButton(card, "PauseRulesBtn", Loc.Get("settings.how_to_play"),
                new Color(0.08f, 0.14f, 0.30f, 0.90f), new Color(0.04f, 0.07f, 0.16f, 0.94f),
                Palette.GlassStrokeFocus, Palette.IceBlue,
                new Vector2(-274f, -574f), new Vector2(256f, 78f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    _pausePanel.gameObject.SetActive(false);
                    ShowModalPanel(_howToPlayPanel);
                }, 22f, 20);

            UiKit.CreateGlassButton(card, "PausePrivacyBtn", Loc.Get("settings.privacy_terms"),
                new Color(0.08f, 0.14f, 0.30f, 0.90f), new Color(0.04f, 0.07f, 0.16f, 0.94f),
                Palette.GlassStrokeSubtle, Palette.UiTextSecondary,
                new Vector2(0f, -574f), new Vector2(256f, 78f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    OpenLegalUrl(Loc.PrivacyPolicyUrl);
                }, 22f, 20);

            var resetBtn = UiKit.CreateGlassButton(card, "PauseResetBtn", Loc.Get("settings.reset_data"),
                new Color(0.18f, 0.08f, 0.14f, 0.90f), new Color(0.08f, 0.04f, 0.07f, 0.94f),
                Palette.DangerRed, Palette.UiTextSecondary,
                new Vector2(274f, -574f), new Vector2(256f, 78f), OnResetDataPressed, 22f, 20);
            _resetDataBtnLabel = resetBtn.GetComponentInChildren<TextMeshProUGUI>();

            panel.gameObject.SetActive(false);
            return panel;
        }

        private void ConfigurePauseModalForCurrentState()
        {
            bool inRun = GameManager.Instance != null && GameManager.Instance.State == GameState.Paused;
            if (_pauseHeadingText != null)
                _pauseHeadingText.text = Loc.Get(inRun ? "pause.title" : "settings.title");
            if (_pauseSubText != null)
                _pauseSubText.text = Loc.Get(inRun ? "pause.sub" : "settings.sub");

            if (_pauseResumeBtn != null) _pauseResumeBtn.SetActive(inRun);
            if (_pauseRestartBtn != null) _pauseRestartBtn.SetActive(inRun);
            if (_pauseHomeBtn != null) _pauseHomeBtn.SetActive(inRun);

            if (_pauseHomeDoneBtn != null) _pauseHomeDoneBtn.SetActive(!inRun);
            if (_pauseRestoreBtn != null) _pauseRestoreBtn.SetActive(!inRun);
            if (_pauseSupportBtn != null) _pauseSupportBtn.SetActive(!inRun);
        }

        private static void OpenLegalUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return;
            try
            {
                Application.OpenURL(url);
            }
            catch
            {
                // Ignored cleanly in restricted headless sandboxes
            }
        }

        private void OnResetDataPressed()
        {
            AudioManager.Instance?.PlayUiClick();
            if (Time.unscaledTime > _resetArmedUntil)
            {
                _resetArmedUntil = Time.unscaledTime + 4.0f;
                if (_resetDataBtnLabel != null)
                    _resetDataBtnLabel.text = Loc.Get("settings.reset_arm");
                return;
            }

            _resetArmedUntil = -10f;
            SaveService.Instance?.ResetAllProgress();
            if (_resetDataBtnLabel != null)
                _resetDataBtnLabel.text = Loc.Get("settings.reset_done");
            _pausePanel.gameObject.SetActive(false);
            GameManager.Instance?.ReturnToTitle();
            if (_consentPanel != null) ShowModalPanel(_consentPanel);
        }

        private RectTransform BuildHowToPlayPanel(RectTransform root)
        {
            var panel = UiKit.CreatePanel(root, "HowToPlayModal", Vector2.zero, Vector2.one, new Color(0.01f, 0.02f, 0.06f, 0.91f));
            var safe = UiKit.CreateEmptyRect(panel, "Safe", Vector2.zero, Vector2.one);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            var card = UiKit.CreateGlassPanel(safe, "HowToCard", new Vector2(0.5f, 0.5f),
                new Vector2(920f, 1140f),
                new Color(0.08f, 0.13f, 0.28f, 0.98f), new Color(0.03f, 0.05f, 0.13f, 0.99f),
                Palette.NeonCyan, new Color(0.75f, 0.95f, 1f, 0.45f), 40, withShadow: true, shadowAlpha: 0.62f);

            UiKit.CreateTmp(card, "HowTitle", "HOW TO PLAY", 44f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 476f), new Vector2(760f, 56f));
            UiKit.CreateTmp(card, "HowSub", "COSMIC MERGE RULES & SPECIAL HAZARDS", 21f, FontStyles.Bold, Palette.IceBlue,
                new Vector2(0f, 424f), new Vector2(760f, 34f));

            var rules = new (string title, string desc, Color accent)[]
            {
                ("1. DROP & MERGE TO EVOLVE", "Aim and drop identical orbs together to evolve up the 11-tier chain (Asteroid -> Sun, Berry -> Watermelon, Shrimp -> Whale).", Palette.NeonCyan),
                ("2. CRYO ICE & STONE BLOCKERS", "Trigger any merge near a Frozen Ice orb to thaw it! Two shockwave hits or a Meteor Strike shatters Stone Blockers.", Palette.IceBlue),
                ("3. DUAL TARGETS & BOSS LEVELS", "Some missions ask for two target orbs simultaneously. Keep the jar clear below the neon danger line!", Palette.AccentGold),
                ("4. 2X COSMIC FEVER & POWER-UPS", "Chain 3+ rapid merges to activate 2X FEVER! Use Clear, Meteor, Shake & Upgrade wisely or watch optional Rewarded Ads.", Palette.SuccessMint)
            };

            for (int i = 0; i < rules.Length; i++)
            {
                var r = rules[i];
                var row = UiKit.CreateGlassPanel(card, $"RuleRow_{i}", new Vector2(0.5f, 0.5f),
                    new Vector2(820f, 178f),
                    new Color(0.05f, 0.08f, 0.18f, 0.88f), new Color(0.03f, 0.05f, 0.12f, 0.94f),
                    new Color(r.accent.r, r.accent.g, r.accent.b, 0.35f), new Color(1f, 1f, 1f, 0.16f), 24);
                row.anchoredPosition = new Vector2(0f, 260f - i * 196f);
                UiKit.CreateTmp(row, "RuleHead", r.title, 23f, FontStyles.Bold, r.accent,
                    new Vector2(0f, 52f), new Vector2(760f, 34f), TextAlignmentOptions.Left);
                var body = UiKit.CreateTmp(row, "RuleDesc", r.desc, 20f, FontStyles.Normal, Palette.UiTextSecondary,
                    new Vector2(0f, -24f), new Vector2(760f, 98f), TextAlignmentOptions.Left);
                body.textWrappingMode = TextWrappingModes.Normal;
            }

            UiKit.CreateTactile3DButton(card, "CloseHowBtn", "GOT IT!",
                Palette.MintTop, Palette.MintBot, Palette.MintLip,
                Palette.SuccessMint, Palette.SpaceDeep,
                new Vector2(0f, -476f), new Vector2(520f, 102f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    _howToPlayPanel.gameObject.SetActive(false);
                }, 30f, withSheen: false);

            panel.gameObject.SetActive(false);
            return panel;
        }

        private RectTransform BuildConsentPanel(RectTransform root)
        {
            var panel = UiKit.CreatePanel(root, "ConsentModal", Vector2.zero, Vector2.one, new Color(0.01f, 0.02f, 0.06f, 0.94f));
            var safe = UiKit.CreateEmptyRect(panel, "Safe", Vector2.zero, Vector2.one);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            var card = UiKit.CreateGlassPanel(safe, "ConsentCard", new Vector2(0.5f, 0.5f),
                new Vector2(920f, 1160f),
                new Color(0.08f, 0.13f, 0.28f, 0.98f), new Color(0.03f, 0.05f, 0.13f, 0.99f),
                Palette.GlassStrokeFocus, Palette.GlassSpecularSubtle, 40, withShadow: true, shadowAlpha: 0.65f);

            UiKit.CreateTmp(card, "ConsentHeading", Loc.Get("consent.title"), 44f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 484f), new Vector2(780f, 56f));
            UiKit.CreateTmp(card, "ConsentSub", Loc.Get("consent.subtitle"), 24f, FontStyles.Bold, Palette.IceBlue,
                new Vector2(0f, 426f), new Vector2(780f, 36f));

            var infoBox = UiKit.CreateGlassPanel(card, "ConsentInfoBox", new Vector2(0.5f, 0.5f),
                new Vector2(820f, 410f),
                new Color(0.05f, 0.08f, 0.18f, 0.88f), new Color(0.03f, 0.05f, 0.12f, 0.94f),
                Palette.GlassStrokeSubtle, Palette.GlassSpecularSubtle, 26);
            infoBox.anchoredPosition = new Vector2(0f, 174f);
            var body = UiKit.CreateTmp(infoBox, "ConsentBody",
                "•  Your progress, coins, and VIP status are stored locally on your device and optionally synced via Unity Cloud Save.\n\n" +
                "•  Cosmos Merge uses Google Play Billing for optional VIP subscriptions and LevelPlay ads for optional Rewarded Power-Ups & Interstitials.\n\n" +
                "•  You may review our Privacy Policy or reset local save data anytime from Settings.",
                23f, FontStyles.Normal, Palette.UiTextSecondary,
                Vector2.zero, new Vector2(760f, 360f), TextAlignmentOptions.Left);
            body.textWrappingMode = TextWrappingModes.Normal;

            // 13+ Age Toggle Row
            var ageRow = UiKit.CreateGlassPanel(card, "AgeRow", new Vector2(0.5f, 0.5f),
                new Vector2(820f, 112f),
                new Color(0.06f, 0.12f, 0.26f, 0.92f), new Color(0.03f, 0.06f, 0.16f, 0.96f),
                Palette.GlassStrokeFocus, Palette.GlassSpecularSubtle, 24);
            ageRow.anchoredPosition = new Vector2(0f, -108f);
            UiKit.CreateTmp(ageRow, "AgeTxt", Loc.Get("consent.age_toggle"), 23f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(-72f, 0f), new Vector2(610f, 78f), TextAlignmentOptions.Left);
            ageRow.GetComponentInChildren<TextMeshProUGUI>().textWrappingMode = TextWrappingModes.Normal;
            UiKit.CreateToggleSwitch(ageRow, "Age13Toggle", new Vector2(322f, 0f), 110f, 52f,
                Palette.SuccessMint, () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    _age13Confirmed = !_age13Confirmed;
                    if (_age13ToggleTrack != null)
                        _age13ToggleTrack.color = _age13Confirmed ? Palette.SuccessMint : new Color(0.28f, 0.28f, 0.36f, 0.9f);
                    if (_age13ToggleKnob != null)
                        _age13ToggleKnob.anchoredPosition = new Vector2(_age13Confirmed ? 28f : -28f, 0f);
                }, out _age13ToggleTrack, out _age13ToggleKnob);

            // Tappable Legal Links: Privacy Policy | Terms of Use
            UiKit.CreateGlassButton(card, "PrivacyLinkBtn", Loc.Get("consent.privacy_btn"),
                new Color(0.08f, 0.14f, 0.30f, 0.92f), new Color(0.04f, 0.07f, 0.16f, 0.96f),
                Palette.GlassStrokeFocus, Palette.IceBlue,
                new Vector2(-208f, -214f), new Vector2(396f, 64f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    OpenLegalUrl(Loc.PrivacyPolicyUrl);
                }, 22f, 20);

            UiKit.CreateGlassButton(card, "TermsLinkBtn", Loc.Get("consent.terms_btn"),
                new Color(0.08f, 0.14f, 0.30f, 0.92f), new Color(0.04f, 0.07f, 0.16f, 0.96f),
                Palette.GlassStrokeFocus, Palette.IceBlue,
                new Vector2(208f, -214f), new Vector2(396f, 64f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    OpenLegalUrl(Loc.TermsOfServiceUrl);
                }, 22f, 20);

            UiKit.CreateTactile3DButton(card, "AcceptConsentBtn", Loc.Get("consent.accept"),
                Palette.MintTop, Palette.MintBot, Palette.MintLip,
                Palette.SuccessMint, Palette.SpaceDeep,
                new Vector2(0f, -348f), new Vector2(760f, 112f), () =>
                {
                    if (!_age13Confirmed)
                    {
                        AudioManager.Instance?.PlayGameOver();
                        return;
                    }
                    AudioManager.Instance?.PlayUiClick();
                    SaveService.Instance?.SetPrivacyAndAgeAccepted(true);
                    _consentPanel.gameObject.SetActive(false);
                }, 32f, withSheen: false);

            UiKit.CreateGlassButton(card, "DeclineExitBtn", Loc.Get("consent.decline"),
                new Color(0.16f, 0.08f, 0.14f, 0.90f), new Color(0.08f, 0.04f, 0.07f, 0.95f),
                Palette.DangerRed, Palette.UiTextSecondary,
                new Vector2(0f, -482f), new Vector2(380f, 74f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    Application.Quit();
                }, 23f, 20);

            panel.gameObject.SetActive(false);
            return panel;
        }

        private RectTransform BuildExitConfirmPanel(RectTransform root)
        {
            var panel = UiKit.CreatePanel(root, "ExitConfirmModal", Vector2.zero, Vector2.one, new Color(0.01f, 0.02f, 0.06f, 0.92f));
            var safe = UiKit.CreateEmptyRect(panel, "Safe", Vector2.zero, Vector2.one);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            var card = UiKit.CreateGlassPanel(safe, "ExitCard", new Vector2(0.5f, 0.5f),
                new Vector2(820f, 520f),
                new Color(0.08f, 0.13f, 0.28f, 0.98f), new Color(0.03f, 0.05f, 0.13f, 0.99f),
                Palette.DangerRed, new Color(1f, 0.72f, 0.78f, 0.45f), 36, withShadow: true, shadowAlpha: 0.60f);

            UiKit.CreateTmp(card, "ExitTitle", "EXIT COSMOS MERGE?", 40f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(0f, 134f), new Vector2(720f, 54f));
            UiKit.CreateTmp(card, "ExitSub", "Your cosmic progress is safely saved.", 23f, FontStyles.Normal, Palette.UiTextSecondary,
                new Vector2(0f, 64f), new Vector2(720f, 40f));

            UiKit.CreateTactile3DButton(card, "StayBtn", "STAY",
                Palette.MintTop, Palette.MintBot, Palette.MintLip,
                Palette.SuccessMint, Palette.SpaceDeep,
                new Vector2(-176f, -104f), new Vector2(328f, 104f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    _exitConfirmPanel.gameObject.SetActive(false);
                }, 28f, withSheen: false);

            UiKit.CreateTactile3DButton(card, "ExitBtn", "EXIT",
                Palette.DangerTop, Palette.DangerBot, Palette.DangerLip,
                Palette.DangerRed, Color.white,
                new Vector2(176f, -104f), new Vector2(328f, 104f), () =>
                {
                    SaveService.Instance?.SaveLocal(false);
                    Application.Quit();
                }, 28f, withSheen: false);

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
            var panel = UiKit.CreatePanel(root, "GameOverModal", Vector2.zero, Vector2.one, new Color(0.01f, 0.02f, 0.06f, 0.91f));
            var card = UiKit.CreateGlassPanel(panel, "EndedCard", new Vector2(0.5f, 0.5f),
                new Vector2(900f, 880f),
                new Color(0.10f, 0.12f, 0.28f, 0.98f),
                new Color(0.035f, 0.045f, 0.13f, 0.99f),
                new Color(1.0f, 0.30f, 0.43f, 0.52f),
                new Color(1f, 0.72f, 0.78f, 0.55f), 40, withShadow: true, shadowAlpha: 0.60f);

            // Floating red emblem crest above card
            var crest = UiKit.CreateGlassPanel(card, "EndedCrest", new Vector2(0.5f, 0.5f), new Vector2(128f, 128f),
                Palette.DangerTop, Palette.DangerBot, Palette.DangerRed, new Color(1f, 0.85f, 0.88f, 0.65f), 36, withShadow: true);
            crest.anchoredPosition = new Vector2(0f, 434f);
            UiKit.CreateIconImage(crest, "EndedCloseIcon", SpriteFactory.GetCloseIcon(),
                Vector2.zero, new Vector2(56f, 56f), Color.white);

            _endedHeadingText = UiKit.CreateTmp(card, "EndedHeading", "JAR FULL!", 54f, FontStyles.Bold, Palette.DangerRed,
                new Vector2(0f, 308f), new Vector2(720f, 68f));

            _endedNewBestBadge = UiKit.CreateTmp(card, "NewBestBadge", "NEW HIGH SCORE!", 24f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 246f), new Vector2(540f, 36f));

            // 2-Column POINTS & BEST tiles
            var ptsTile = UiKit.CreateGlassPanel(card, "EndedPtsTile", new Vector2(0.5f, 0.5f), new Vector2(390f, 166f),
                new Color(0.05f, 0.08f, 0.18f, 0.85f), new Color(0.025f, 0.045f, 0.11f, 0.92f),
                new Color(0.58f, 0.77f, 1f, 0.22f), new Color(1f, 1f, 1f, 0.22f), 26);
            ptsTile.anchoredPosition = new Vector2(-206f, 114f);
            UiKit.CreateTmp(ptsTile, "PtsCap", "POINTS", 20f, FontStyles.Bold, Palette.UiTextMuted,
                new Vector2(0f, 42f), new Vector2(320f, 30f));
            _endedScoreText = UiKit.CreateTmp(ptsTile, "EndedScore", "0", 48f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(0f, -14f), new Vector2(340f, 60f));

            var bestTile = UiKit.CreateGlassPanel(card, "EndedBestTile", new Vector2(0.5f, 0.5f), new Vector2(390f, 166f),
                new Color(0.14f, 0.11f, 0.06f, 0.85f), new Color(0.07f, 0.05f, 0.03f, 0.92f),
                new Color(0.98f, 0.75f, 0.14f, 0.40f), new Color(1f, 0.92f, 0.65f, 0.30f), 26);
            bestTile.anchoredPosition = new Vector2(206f, 114f);
            UiKit.CreateTmp(bestTile, "BestCap", "BEST", 20f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 42f), new Vector2(320f, 30f));
            _endedBestText = UiKit.CreateTmp(bestTile, "EndedBest", "0", 48f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, -14f), new Vector2(340f, 60f));

            // Gold 3D Revive CTA
            _reviveButton = UiKit.CreateTactile3DButton(card, "ReviveButton", "REVIVE (WATCH AD)",
                Palette.GoldTop, Palette.GoldBot, Palette.GoldLip,
                new Color(1f, 0.94f, 0.68f, 0.70f), Palette.SpaceDeep,
                new Vector2(0f, -66f), new Vector2(800f, 118f), OnRevivePressed, 32f, withSheen: false);
            _reviveBtnLabel = _reviveButton.GetComponentInChildren<TextMeshProUGUI>();

            // 2-Column Bottom Row: PLAY AGAIN (Cyan 3D) + HOME (Glass)
            var againBtn = UiKit.CreateTactile3DButton(card, "PlayAgainButton", "PLAY AGAIN",
                Palette.CyanTop, Palette.CyanBot, Palette.CyanLip,
                new Color(0.65f, 0.96f, 1f, 0.68f), Palette.SpaceDeep,
                new Vector2(-148f, -238f), new Vector2(504f, 110f), () =>
                {
                    StartCoroutine(TransitionAndRun(() => GameManager.Instance?.RestartRun()));
                }, 32f, withSheen: false);
            UiKit.CreateIconImage(againBtn.GetComponent<RectTransform>(), "AgainIcon", SpriteFactory.GetRefreshIcon(),
                new Vector2(-164f, 0f), new Vector2(40f, 40f), Palette.SpaceDeep);

            var endedHomeBtn = UiKit.CreateGlassButton(card, "EndedHomeButton", "HOME",
                new Color(0.12f, 0.18f, 0.35f, 0.90f), new Color(0.05f, 0.08f, 0.18f, 0.95f),
                new Color(0.58f, 0.77f, 1f, 0.26f), Palette.UiTextPrimary,
                new Vector2(262f, -238f), new Vector2(276f, 110f), () => GameManager.Instance?.ReturnToTitle(), 26f, 26);
            UiKit.CreateIconImage(endedHomeBtn.GetComponent<RectTransform>(), "EndedHomeIcon", SpriteFactory.GetHomeIcon(),
                new Vector2(-74f, 0f), new Vector2(36f, 36f));

            panel.gameObject.SetActive(false);
            return panel;
        }

        private RectTransform BuildLevelCompletePanel(RectTransform root)
        {
            var panel = UiKit.CreatePanel(root, "LevelCompleteModal", Vector2.zero, Vector2.one, new Color(0.01f, 0.02f, 0.06f, 0.91f));
            var card = UiKit.CreateGlassPanel(panel, "LevelWinCard", new Vector2(0.5f, 0.5f),
                new Vector2(900f, 960f),
                new Color(0.08f, 0.13f, 0.28f, 0.98f),
                new Color(0.03f, 0.05f, 0.13f, 0.99f),
                new Color(0.98f, 0.75f, 0.14f, 0.52f),
                new Color(1f, 0.92f, 0.60f, 0.55f), 40, withShadow: true, shadowAlpha: 0.60f);

            // 3 Bursting Stars above card top edge
            float[] starX = { -156f, 0f, 156f };
            float[] starY = { 448f, 482f, 448f };
            float[] starS = { 116f, 144f, 116f };
            for (int i = 0; i < 3; i++)
            {
                _winStarImages[i] = UiKit.CreateIconImage(card, $"WinStar_{i}", SpriteFactory.GetStarSprite(),
                    new Vector2(starX[i], starY[i]), new Vector2(starS[i], starS[i]));
            }

            _winBannerText = UiKit.CreateTmp(card, "WinBanner", "LEVEL COMPLETE!", 52f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 326f), new Vector2(780f, 66f));

            _winTitleText = UiKit.CreateTmp(card, "WinSub", "LEVEL 1: FIRST ORBIT", 26f, FontStyles.Bold, Palette.IceBlue,
                new Vector2(0f, 266f), new Vector2(740f, 40f));

            // 2-Col SCORE + REWARD pills
            var scorePill = UiKit.CreateGlassPanel(card, "WinScorePill", new Vector2(0.5f, 0.5f), new Vector2(390f, 116f),
                new Color(0.06f, 0.10f, 0.22f, 0.88f), new Color(0.03f, 0.05f, 0.13f, 0.94f),
                new Color(0.58f, 0.77f, 1f, 0.24f), new Color(1f, 1f, 1f, 0.22f), 26);
            scorePill.anchoredPosition = new Vector2(-206f, 162f);
            UiKit.CreateTmp(scorePill, "WinScoreCap", "SCORE", 18f, FontStyles.Bold, Palette.UiTextMuted,
                new Vector2(0f, 26f), new Vector2(320f, 26f));
            _winScoreText = UiKit.CreateTmp(scorePill, "WinScoreVal", "0", 38f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(0f, -14f), new Vector2(340f, 46f));

            var rewardPill = UiKit.CreateGlassPanel(card, "WinRewardPill", new Vector2(0.5f, 0.5f), new Vector2(390f, 116f),
                new Color(0.18f, 0.15f, 0.07f, 0.86f), new Color(0.08f, 0.06f, 0.03f, 0.94f),
                Palette.AccentGold, new Color(1f, 0.92f, 0.6f, 0.45f), 26);
            rewardPill.anchoredPosition = new Vector2(206f, 162f);
            UiKit.CreateTmp(rewardPill, "WinRewardCap", "COINS EARNED", 18f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 26f), new Vector2(320f, 26f));
            _winRewardText = UiKit.CreateTmp(rewardPill, "WinCoins", "+50", 38f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, -14f), new Vector2(340f, 46f));

            // Science Fact Card w/ Target Orb
            var factCard = UiKit.CreateGlassPanel(card, "WinFactCard", new Vector2(0.5f, 0.5f), new Vector2(804f, 152f),
                new Color(0.05f, 0.09f, 0.20f, 0.88f), new Color(0.025f, 0.045f, 0.12f, 0.94f),
                new Color(0.22f, 0.74f, 0.97f, 0.30f), new Color(1f, 1f, 1f, 0.20f), 26);
            factCard.anchoredPosition = new Vector2(0f, -8f);
            _winFactOrbImg = UiKit.CreateIconImage(factCard, "FactOrb", SpriteFactory.GetTierSprite(2, "planets"),
                new Vector2(-326f, 0f), new Vector2(96f, 96f));
            UiKit.CreateTmp(factCard, "FactKicker", "COSMIC DISCOVERY FACT", 18f, FontStyles.Bold, Palette.NeonCyan,
                new Vector2(56f, 42f), new Vector2(610f, 26f), TextAlignmentOptions.Left);
            _winFactText = UiKit.CreateTmp(factCard, "WinFact", "", 22f, FontStyles.Normal, Palette.UiTextSecondary,
                new Vector2(56f, -14f), new Vector2(610f, 82f), TextAlignmentOptions.Left);
            _winFactText.textWrappingMode = TextWrappingModes.Normal;

            var nextBtn = UiKit.CreateTactile3DButton(card, "NextLevelBtn", "NEXT LEVEL",
                Palette.MintTop, Palette.MintBot, Palette.MintLip,
                new Color(0.43f, 0.95f, 0.75f, 0.65f), Palette.SpaceDeep,
                new Vector2(0f, -186f), new Vector2(804f, 118f), () =>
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
                new Vector2(0f, -338f), new Vector2(440f, 86f), () => GameManager.Instance?.ReturnToTitle(), 26f, 24);

            panel.gameObject.SetActive(false);
            return panel;
        }

        private RectTransform BuildVipPanel(RectTransform root)
        {
            var panel = UiKit.CreatePanel(root, "VipModal", Vector2.zero, Vector2.one, new Color(0.01f, 0.02f, 0.06f, 0.91f));
            var card = UiKit.CreateGlassPanel(panel, "VipCard", new Vector2(0.5f, 0.5f),
                new Vector2(900f, 1060f),
                new Color(0.15f, 0.07f, 0.29f, 0.98f),
                new Color(0.06f, 0.03f, 0.15f, 0.99f),
                new Color(0.98f, 0.75f, 0.14f, 0.56f),
                new Color(1f, 0.92f, 0.65f, 0.55f), 40, withShadow: true, shadowAlpha: 0.60f);

            var crownTile = UiKit.CreateGlassPanel(card, "VipModalCrown", new Vector2(0.5f, 0.5f), new Vector2(132f, 132f),
                Palette.GoldTop, Palette.GoldBot, Palette.AccentGold, Color.white, 36, withShadow: true);
            crownTile.anchoredPosition = new Vector2(0f, 520f);
            UiKit.CreateIconImage(crownTile, "Crown", SpriteFactory.GetCrownIcon(), Vector2.zero, new Vector2(80f, 80f), Palette.SpaceDeep);

            UiKit.CreateTmp(card, "VipTitle", "COSMOS VIP PASS", 48f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 386f), new Vector2(740f, 60f));

            _vipStatusText = UiKit.CreateTmp(card, "VipStatus", "Unlock the complete family arcade experience!", 24f, FontStyles.Normal, Palette.UiTextSecondary,
                new Vector2(0f, 326f), new Vector2(760f, 40f));

            // 4 Icon-First Perk Cards
            var perkItems = new (string title, string sub, Sprite icon, Color accent)[]
            {
                ("ZERO FORCED ADS", "Pure interrupt-free arcade sessions", SpriteFactory.GetShieldCheckIcon(), Palette.SuccessMint),
                ("UNLIMITED POWER-UPS", "Black Hole, Meteor, Shake & Upgrade free", SpriteFactory.GetStarSprite(), Palette.NeonCyan),
                ("ALL 3 ENDLESS WORLDS", "Universe, Fruits & Ocean sandboxes unlocked", SpriteFactory.GetGlobeIcon(), Palette.AccentGold),
                ("INSTANT FREE REVIVE", "Continue runs instantly without ads", SpriteFactory.GetCrownIcon(), Palette.NeonMagenta)
            };
            for (int i = 0; i < perkItems.Length; i++)
            {
                var p = perkItems[i];
                var row = UiKit.CreateGlassPanel(card, $"VipPerk_{i}", new Vector2(0.5f, 0.5f), new Vector2(804f, 94f),
                    new Color(0.06f, 0.05f, 0.16f, 0.85f), new Color(0.03f, 0.03f, 0.10f, 0.92f),
                    new Color(p.accent.r, p.accent.g, p.accent.b, 0.35f), new Color(1f, 1f, 1f, 0.18f), 22);
                row.anchoredPosition = new Vector2(0f, 214f - i * 108f);
                UiKit.CreateIconImage(row, "PerkIcon", p.icon, new Vector2(-340f, 0f), new Vector2(52f, 52f), p.accent);
                UiKit.CreateTmp(row, "PerkTitle", p.title, 23f, FontStyles.Bold, Palette.UiTextPrimary,
                    new Vector2(26f, 15f), new Vector2(650f, 30f), TextAlignmentOptions.Left);
                UiKit.CreateTmp(row, "PerkSub", p.sub, 19f, FontStyles.Normal, Palette.UiTextMuted,
                    new Vector2(26f, -17f), new Vector2(650f, 26f), TextAlignmentOptions.Left);
            }

            var subBtn = UiKit.CreateTactile3DButton(card, "SubscribeVipButton", "GET VIP - $2.99 / MO",
                Palette.GoldTop, Palette.GoldBot, Palette.GoldLip, Palette.AccentGold, Palette.SpaceDeep,
                new Vector2(0f, -248f), new Vector2(804f, 116f), OnSubscribeVipPressed, 32f, withSheen: false);
            _vipPriceBtnLabel = subBtn.GetComponentInChildren<TextMeshProUGUI>();

            UiKit.CreateGlassButton(card, "RestoreVipButton", "RESTORE PURCHASES",
                new Color(0.12f, 0.14f, 0.30f, 0.88f), new Color(0.05f, 0.06f, 0.16f, 0.94f),
                new Color(0.58f, 0.77f, 1f, 0.22f), Palette.UiTextMuted,
                new Vector2(-190f, -388f), new Vector2(400f, 82f), OnRestoreVipPressed, 22f, 22);

            UiKit.CreateGlassButton(card, "CloseVipButton", "CLOSE",
                new Color(0.10f, 0.12f, 0.26f, 0.88f), new Color(0.04f, 0.05f, 0.14f, 0.94f),
                new Color(0.58f, 0.77f, 1f, 0.22f), Palette.UiTextPrimary,
                new Vector2(226f, -388f), new Vector2(348f, 82f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    _vipPanel.gameObject.SetActive(false);
                }, 24f, 22);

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
            if (modalPanel == _pausePanel) ConfigurePauseModalForCurrentState();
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
                _endedScoreText.text = gm.Score.ToString("N0");
                _endedBestText.text = gm.BestScore.ToString("N0");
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
                if (_winScoreText != null) _winScoreText.text = gm.Score.ToString("N0");
                _winRewardText.text = gm.LastEarnedCoins > 0 ? $"+{gm.LastEarnedCoins}" : "REPLAY";
                var targetTier = gm.ActiveTheme != null ? gm.ActiveTheme.GetTier(gm.ActiveLevel.targetTierIndex) : null;
                if (_winFactOrbImg != null)
                    _winFactOrbImg.sprite = SpriteFactory.GetTierSprite(gm.ActiveLevel.targetTierIndex, gm.ActiveTheme != null ? gm.ActiveTheme.themeId : "planets");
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
                _hudTimerText.color = totalSec <= 10 ? Palette.DangerRed : (totalSec <= 25 ? Palette.WarnAmber : Palette.UiTextPrimary);
                if (_hudModeIcon != null) _hudModeIcon.color = totalSec <= 25 ? _hudTimerText.color : Palette.UiTextSecondary;
            }
            else if (gm.Mode == GameMode.AdventureLevel && gm.DropsRemaining >= 0)
            {
                if (_hudModeIcon != null) _hudModeIcon.sprite = SpriteFactory.GetDropOrbIcon();
                int left = gm.DropsRemaining;
                _hudTimerText.text = Loc.Format("hud.drops", left);
                _hudTimerText.color = left <= 3 ? Palette.DangerRed : (left <= 6 ? Palette.WarnAmber : Palette.UiTextPrimary);
                if (_hudModeIcon != null) _hudModeIcon.color = left <= 6 ? _hudTimerText.color : Palette.UiTextSecondary;
            }
            else
            {
                if (_hudModeIcon != null)
                {
                    _hudModeIcon.sprite = SpriteFactory.GetClockIcon();
                    _hudModeIcon.color = Palette.UiTextSecondary;
                }
                _hudTimerText.text = gm.Mode == GameMode.Endless ? "ENDLESS" : Loc.Get("hud.relaxed");
                _hudTimerText.color = Palette.UiTextPrimary;
            }

            RefreshEmergencyBoosterButton();
        }

        /// <summary>Formats single, cryo-ice, and dual-target objectives into readable HUD copy.</summary>
        public static string FormatObjectiveText(LevelConfig lvl, ThemeConfig theme, int primaryCount, int secondaryCount)
        {
            if (lvl == null) return "";
            if (lvl.objectiveKind == ObjectiveKind.MeltCryoIce)
                return $"Melt Ice {primaryCount}/{lvl.targetCount}";

            string primaryName = theme != null ? theme.GetTier(lvl.targetTierIndex).displayName : $"Tier {lvl.targetTierIndex + 1}";
            if (lvl.objectiveKind == ObjectiveKind.DualTarget && lvl.secondaryTierIndex >= 0)
            {
                string secName = theme != null ? theme.GetTier(lvl.secondaryTierIndex).displayName : $"Tier {lvl.secondaryTierIndex + 1}";
                return $"{primaryName} {primaryCount}/{lvl.targetCount}  •  {secName} {secondaryCount}/{lvl.secondaryTargetCount}";
            }
            return $"{primaryName} {primaryCount}/{lvl.targetCount}";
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
                    if (_hudBannerSecHolder != null) _hudBannerSecHolder.gameObject.SetActive(false);
                    if (_hudBannerGoalText != null)
                        _hudBannerGoalText.text = FormatObjectiveText(lvl, gm.ActiveTheme, gm.LevelTargetsReached, gm.SecondaryTargetsReached);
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
                    if (_hudBannerSecHolder != null && _hudBannerSecIcon != null)
                    {
                        _hudBannerSecHolder.gameObject.SetActive(dual);
                        if (dual)
                        {
                            var secTier = gm.ActiveTheme.GetTier(lvl.secondaryTierIndex);
                            _hudBannerSecIcon.sprite = SpriteFactory.GetTierSprite(gm.ActiveTheme.themeId, secTier);
                            _hudBannerSecIcon.color = Color.white;
                        }
                    }
                    if (_hudBannerGoalText != null)
                        _hudBannerGoalText.text = FormatObjectiveText(lvl, gm.ActiveTheme, gm.LevelTargetsReached, gm.SecondaryTargetsReached);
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
                if (_hudBannerSecHolder != null) _hudBannerSecHolder.gameObject.SetActive(false);

                if (_hudBannerGoalIcon != null)
                {
                    var topTier = gm.ActiveTheme.GetTier(gm.ActiveTheme.MaxTierIndex);
                    _hudBannerGoalIcon.sprite = SpriteFactory.GetTierSprite(gm.ActiveTheme.themeId, topTier);
                    _hudBannerGoalIcon.color = Color.white;
                }
                if (_hudBannerGoalText != null)
                    _hudBannerGoalText.text = $"BEST {gm.BestScore:N0}";
            }

            HandleTimerChanged(gm.LevelTimeRemaining);
        }

        private void RefreshEmergencyBoosterButton()
        {
            if (_emergencyBtnGo == null || _emergencyBtnLabel == null) return;
            var gm = GameManager.Instance;
            bool show = gm != null && gm.HasEmergencyBoosterAvailable;
            _emergencyBtnGo.SetActive(show);
            if (_thirdQueueSlotGo != null)
                _thirdQueueSlotGo.SetActive(!show);
            if (!show) return;

            var save = SaveService.Instance;
            bool vip = save != null && save.IsVipActiveNow();
            int coins = save != null ? save.Data.coins : 0;
            string actionTxt = gm.HasActiveTimer ? Loc.Get("hud.emerg.time") : Loc.Get("hud.emerg.drops");
            string costTxt = vip ? Loc.Get("hud.cost.vip") : (coins >= 60 ? "60C" : "AD");
            _emergencyBtnLabel.text = $"{actionTxt} ({costTxt})";
        }

        private void OnEmergencyBoosterPressed()
        {
            var gm = GameManager.Instance;
            if (gm == null || !gm.HasEmergencyBoosterAvailable) return;
            AudioManager.Instance?.PlayUiClick();

            var save = SaveService.Instance;
            if (save != null && (save.IsVipActiveNow() || save.SpendCoins(60)))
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
            HandleQueueChanged();
            HandleLevelProgressChanged();
            RefreshStaticLabels();
        }

        private void HandleTierDiscovered(MergeTierData tier, bool isFirstEver)
        {
            if (tier == null || GameManager.Instance == null) return;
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
            ShowModalPanel(_vipPanel);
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
            bool vip = save != null && save.IsVipActiveNow();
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
                _starChestLabel.text = ready ? $"+{SaveService.StarChestCoinReward}" : $"{stars}/{target}";
                _starChestLabel.color = ready ? Palette.SuccessMint : Palette.AccentGold;
                if (_starChestDot != null) _starChestDot.SetActive(ready);
            }

            RefreshEmergencyBoosterButton();
            RefreshTopAdSafeOffsets(vip);
            _homeHub?.RefreshAll();

            string costLabel = vip ? "VIP" : (coins >= PowerUpController.CoinCostPerUse ? "100" : "WATCH AD");
            Color badgeCol = vip ? Palette.AccentGold : (coins >= PowerUpController.CoinCostPerUse ? Palette.NeonCyan : Palette.SuccessMint);
            for (int i = 0; i < _powerCostLabels.Length; i++)
            {
                if (_powerCostLabels[i] != null)
                    _powerCostLabels[i].text = costLabel;
                if (_powerCostBadges[i] != null)
                    _powerCostBadges[i].color = badgeCol;
            }

            if (_musicSlider != null && AudioManager.Instance != null)
                _musicSlider.SetValueWithoutNotify(AudioManager.Instance.MusicVolume);
            if (_sfxSlider != null && AudioManager.Instance != null)
            {
                _sfxSlider.SetValueWithoutNotify(AudioManager.Instance.SfxVolume);
                if (_sfxPercentText != null)
                    _sfxPercentText.text = $"{Mathf.RoundToInt(AudioManager.Instance.SfxVolume * 100f)}%";
            }
            if (AudioManager.Instance != null)
            {
                bool musicOn = !AudioManager.Instance.IsMusicMuted;
                if (_musicMuteBtnLabel != null) _musicMuteBtnLabel.text = musicOn ? "ON" : "OFF";
                if (_musicToggleTrack != null)
                    _musicToggleTrack.color = musicOn ? Palette.SuccessMint : new Color(0.24f, 0.28f, 0.42f, 0.90f);
                if (_musicToggleKnob != null)
                    _musicToggleKnob.anchoredPosition = new Vector2(musicOn ? 28f : -28f, 0f);

                bool hapOn = AudioManager.Instance.HapticsEnabled;
                if (_hapticsBtnLabel != null) _hapticsBtnLabel.text = hapOn ? "ON" : "OFF";
                if (_hapticsToggleTrack != null)
                    _hapticsToggleTrack.color = hapOn ? Palette.NeonCyan : new Color(0.24f, 0.28f, 0.42f, 0.90f);
                if (_hapticsToggleKnob != null)
                    _hapticsToggleKnob.anchoredPosition = new Vector2(hapOn ? 24f : -24f, 0f);

                bool redMotion = save != null && save.Data.reducedMotion;
                if (_motionToggleTrack != null)
                    _motionToggleTrack.color = redMotion ? Palette.NeonCyan : new Color(0.24f, 0.28f, 0.42f, 0.90f);
                if (_motionToggleKnob != null)
                    _motionToggleKnob.anchoredPosition = new Vector2(redMotion ? 24f : -24f, 0f);

                bool tierBadges = save != null && save.Data.colorblindTierBadges;
                if (_tierBadgeToggleTrack != null)
                    _tierBadgeToggleTrack.color = tierBadges ? Palette.NeonCyan : new Color(0.24f, 0.28f, 0.42f, 0.90f);
                if (_tierBadgeToggleKnob != null)
                    _tierBadgeToggleKnob.anchoredPosition = new Vector2(tierBadges ? 24f : -24f, 0f);

                bool largeText = save != null && save.Data.largeText;
                if (_largeTextToggleTrack != null)
                    _largeTextToggleTrack.color = largeText ? Palette.NeonCyan : new Color(0.24f, 0.28f, 0.42f, 0.90f);
                if (_largeTextToggleKnob != null)
                    _largeTextToggleKnob.anchoredPosition = new Vector2(largeText ? 24f : -24f, 0f);

                int selTrack = AudioManager.Instance.SelectedMusicTrack;
                for (int t = 0; t < _bgmTrackImgs.Length; t++)
                {
                    bool activeTrack = t == selTrack;
                    if (_bgmTrackImgs[t] != null)
                        _bgmTrackImgs[t].color = activeTrack ? Palette.NeonCyan : new Color(0.45f, 0.52f, 0.68f, 0.55f);
                    if (_bgmTrackLabels[t] != null)
                        _bgmTrackLabels[t].color = activeTrack ? Palette.AccentGold : Palette.UiTextMuted;
                }
            }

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
            if (_resetDataBtnLabel != null && Time.unscaledTime > _resetArmedUntil)
                _resetDataBtnLabel.text = Loc.Get("settings.reset_data");
        }

        private void RefreshTopAdSafeOffsets(bool isVip)
        {
            MonetizationCoordinator.Instance?.SetTopBannerVisible(!isVip);
            _homeHub?.SetViewportTopOffset(isVip);
            if (isVip)
            {
                if (_homeTopBar != null) _homeTopBar.anchoredPosition = new Vector2(0f, -78f);
                if (_hudTopStrip != null) _hudTopStrip.anchoredPosition = new Vector2(0f, -18f);
                if (_hudQueueStrip != null) _hudQueueStrip.anchoredPosition = new Vector2(0f, -114f);
                if (_toastPanel != null) _toastPanel.anchoredPosition = new Vector2(0f, -214f);
            }
            else
            {
                if (_homeTopBar != null) _homeTopBar.anchoredPosition = new Vector2(0f, -142f);
                if (_hudTopStrip != null) _hudTopStrip.anchoredPosition = new Vector2(0f, -132f);
                if (_hudQueueStrip != null) _hudQueueStrip.anchoredPosition = new Vector2(0f, -228f);
                if (_toastPanel != null) _toastPanel.anchoredPosition = new Vector2(0f, -328f);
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
                bool reducedMotion = SaveService.Instance != null && SaveService.Instance.Data.reducedMotion;
                if (_splashPanel != null && _splashPanel.gameObject.activeSelf && _splashOrbRing != null)
                {
                    _splashOrbRing.localEulerAngles = reducedMotion ? Vector3.zero : new Vector3(0f, 0f, -t * 14f);
                }

                if (_titlePanel != null && _titlePanel.gameObject.activeInHierarchy)
                {
                    if (_homeBackdropImg != null)
                    {
                        if (reducedMotion)
                        {
                            _homeBackdropImg.rectTransform.localScale = Vector3.one;
                            _homeBackdropImg.rectTransform.anchoredPosition = Vector2.zero;
                        }
                        else
                        {
                            float bgScale = 1.04f + Mathf.Sin(t * 0.25f) * 0.025f;
                            _homeBackdropImg.rectTransform.localScale = new Vector3(bgScale, bgScale, 1f);
                            _homeBackdropImg.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(t * 0.18f) * 14f, Mathf.Cos(t * 0.14f) * 12f);
                        }
                    }

                    if (_dailyAlertDot != null && _dailyAlertDot.activeSelf)
                    {
                        float ds = reducedMotion ? 1f : (0.88f + 0.24f * Mathf.Sin(t * 5.2f));
                        _dailyAlertDot.transform.localScale = new Vector3(ds, ds, 1f);
                    }
                    if (_starChestDot != null && _starChestDot.activeSelf)
                    {
                        float cs = reducedMotion ? 1f : (0.88f + 0.24f * Mathf.Sin(t * 5.2f + 1.2f));
                        _starChestDot.transform.localScale = new Vector3(cs, cs, 1f);
                    }

                    _homeHub?.UpdateAnimations(t);
                }

                // Gameplay HUD dynamic updates: tutorial & idle power hints
                if (_hudPanel != null && _hudPanel.gameObject.activeInHierarchy)
                {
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
