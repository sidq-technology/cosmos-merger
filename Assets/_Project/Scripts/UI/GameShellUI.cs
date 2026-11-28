using System.Collections;
using System.Collections.Generic;
using CosmosMerge.Audio;
using CosmosMerge.Core;
using CosmosMerge.Gameplay;
using CosmosMerge.Monetization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CosmosMerge.UI
{
    /// <summary>
    /// Builds and controls the complete Portrait 1080x1920 uGUI shell (Title, HUD,
    /// EdTech Discovery Toast, Pause, Game Over, and Monthly VIP Pass modal).
    /// Uses ScreenSpaceCamera so captures and URP post-processing render reliably.
    /// </summary>
    public class GameShellUI : MonoBehaviour
    {
        private Canvas _canvas;
        private CanvasGroup _fadeGroup;
        private RectTransform _titlePanel;
        private RectTransform _hudPanel;
        private RectTransform _pausePanel;
        private RectTransform _endedPanel;
        private RectTransform _vipPanel;
        private RectTransform _toastPanel;

        private TextMeshProUGUI _titlePromptText;
        private TextMeshProUGUI _planetsBtnLabel;
        private TextMeshProUGUI _fruitsBtnLabel;
        private TextMeshProUGUI _scoreText;
        private TextMeshProUGUI _bestText;
        private UnityEngine.UI.Image _nextPreviewImg;
        private TextMeshProUGUI _nextPreviewName;
        private TextMeshProUGUI _shakeCountText;
        private TextMeshProUGUI _popCountText;
        private TextMeshProUGUI _toastTitleText;
        private TextMeshProUGUI _toastFactText;
        private UnityEngine.UI.Image _toastIconImg;

        private TextMeshProUGUI _endedScoreText;
        private TextMeshProUGUI _endedBestText;
        private TextMeshProUGUI _endedNewBestBadge;
        private UnityEngine.UI.Button _reviveButton;
        private TextMeshProUGUI _reviveBtnLabel;

        private TextMeshProUGUI _vipStatusText;
        private TextMeshProUGUI _vipPriceBtnLabel;
        private UnityEngine.UI.Slider _musicSlider;
        private UnityEngine.UI.Slider _sfxSlider;

        private readonly List<UnityEngine.UI.Image> _evolutionIcons = new List<UnityEngine.UI.Image>();
        private RectTransform _evolutionRow;

        private Coroutine _toastRoutine;
        private Coroutine _scoreAnimRoutine;
        private int _displayedScore;

        private void Awake()
        {
            EnsureEventSystem();
            BuildCanvasHierarchy();
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged += HandleStateChanged;
                GameManager.Instance.OnScoreChanged += HandleScoreChanged;
                GameManager.Instance.OnNextTierChanged += HandleNextTierChanged;
                GameManager.Instance.OnTierDiscovered += HandleTierDiscovered;
                GameManager.Instance.OnThemeChanged += HandleThemeChanged;
            }
            if (SaveService.Instance != null)
            {
                SaveService.Instance.OnDataChanged += RefreshStaticLabels;
            }
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                // Re-bind in Start in case Awake ordering differed
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
                GameManager.Instance.OnScoreChanged -= HandleScoreChanged;
                GameManager.Instance.OnNextTierChanged -= HandleNextTierChanged;
                GameManager.Instance.OnTierDiscovered -= HandleTierDiscovered;
                GameManager.Instance.OnThemeChanged -= HandleThemeChanged;

                GameManager.Instance.OnStateChanged += HandleStateChanged;
                GameManager.Instance.OnScoreChanged += HandleScoreChanged;
                GameManager.Instance.OnNextTierChanged += HandleNextTierChanged;
                GameManager.Instance.OnTierDiscovered += HandleTierDiscovered;
                GameManager.Instance.OnThemeChanged += HandleThemeChanged;

                HandleThemeChanged(GameManager.Instance.ActiveTheme);
                HandleStateChanged(GameManager.Instance.State);
                HandleScoreChanged(GameManager.Instance.Score, GameManager.Instance.BestScore, false);
            }

            if (SaveService.Instance != null)
            {
                SaveService.Instance.OnDataChanged -= RefreshStaticLabels;
                SaveService.Instance.OnDataChanged += RefreshStaticLabels;
            }

            RefreshStaticLabels();
            StartCoroutine(PulseTitlePromptRoutine());
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
                GameManager.Instance.OnScoreChanged -= HandleScoreChanged;
                GameManager.Instance.OnNextTierChanged -= HandleNextTierChanged;
                GameManager.Instance.OnTierDiscovered -= HandleTierDiscovered;
                GameManager.Instance.OnThemeChanged -= HandleThemeChanged;
            }
            if (SaveService.Instance != null)
                SaveService.Instance.OnDataChanged -= RefreshStaticLabels;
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
            _vipPanel = BuildVipPanel(root);
            _fadeGroup = BuildFadeOverlay(root);
        }

        private RectTransform BuildTitlePanel(RectTransform root)
        {
            var panel = CreatePanel(root, "TitlePanel", Vector2.zero, Vector2.one, Palette.ScrimDark);

            var card = CreateRoundedPanel(panel, "TitleCard", new Vector2(0.5f, 0.5f), new Vector2(880f, 920f), Palette.UiPanel);

            CreateTmp(card, "TitleHeading", "COSMOS MERGE", 68f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 320f), new Vector2(800f, 100f));
            _titlePromptText = CreateTmp(card, "TitleSubtitle", "DROP, MERGE & DISCOVER WORLDS", 28f, FontStyles.Bold, Palette.UiTextMuted,
                new Vector2(0f, 240f), new Vector2(780f, 50f));

            // Theme toggle row
            CreateTmp(card, "ThemeLabel", "SELECT THEME", 24f, FontStyles.Bold, Palette.UiTextMuted,
                new Vector2(0f, 145f), new Vector2(400f, 40f));

            var planetsBtn = CreateActionButton(card, "PlanetsThemeButton", "SOLAR SYSTEM (FREE)",
                Palette.UiPanelElevated, Palette.UiTextPrimary, new Vector2(-190f, 65f), new Vector2(360f, 92f),
                () => SelectThemeWithCheck("planets"));
            _planetsBtnLabel = planetsBtn.GetComponentInChildren<TextMeshProUGUI>();
            _planetsBtnLabel.fontSize = 24f;

            var fruitsBtn = CreateActionButton(card, "FruitsThemeButton", "CUTE FRUITS (UNLOCK)",
                Palette.UiPanelElevated, Palette.UiTextPrimary, new Vector2(190f, 65f), new Vector2(360f, 92f),
                () => SelectThemeWithCheck("fruits"));
            _fruitsBtnLabel = fruitsBtn.GetComponentInChildren<TextMeshProUGUI>();
            _fruitsBtnLabel.fontSize = 24f;

            // Primary Play CTA
            CreateActionButton(card, "PlayButton", "PLAY NOW", Palette.SuccessMint, Palette.SpaceDeep,
                new Vector2(0f, -85f), new Vector2(540f, 118f), () =>
                {
                    StartCoroutine(TransitionAndRun(() => GameManager.Instance?.StartRun()));
                });

            // VIP & Settings row
            CreateActionButton(card, "VipButton", "VIP PASS", Palette.VipPurple, Palette.UiTextPrimary,
                new Vector2(-150f, -245f), new Vector2(270f, 88f), OpenVipModal);
            CreateActionButton(card, "TitleSettingsButton", "AUDIO", Palette.UiPanelElevated, Palette.UiTextPrimary,
                new Vector2(150f, -245f), new Vector2(270f, 88f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    _pausePanel.gameObject.SetActive(true);
                });

            CreateTmp(card, "FooterNote", "No Wi-Fi needed  |  Family Friendly", 22f, FontStyles.Normal, Palette.UiTextMuted,
                new Vector2(0f, -380f), new Vector2(700f, 40f));

            return panel;
        }

        private RectTransform BuildHudPanel(RectTransform root)
        {
            var panel = CreateEmptyRect(root, "HudPanel", Vector2.zero, Vector2.one);

            // Top bar anchored to top with compact mobile safe margin
            var topBar = CreateRoundedPanel(panel, "TopHudBar", new Vector2(0.5f, 1f), new Vector2(980f, 146f), Palette.UiPanel);
            topBar.anchoredPosition = new Vector2(0f, -92f);

            // Score block (left)
            CreateTmp(topBar, "ScoreCaption", "SCORE", 20f, FontStyles.Bold, Palette.UiTextMuted,
                new Vector2(-340f, 36f), new Vector2(240f, 30f));
            _scoreText = CreateTmp(topBar, "ScoreValue", "0", 48f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(-340f, -14f), new Vector2(240f, 60f));

            // Best block (center-left)
            CreateTmp(topBar, "BestCaption", "BEST", 20f, FontStyles.Bold, Palette.UiTextMuted,
                new Vector2(-95f, 36f), new Vector2(200f, 30f));
            _bestText = CreateTmp(topBar, "BestValue", "0", 36f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(-95f, -14f), new Vector2(200f, 52f));

            // Next Orb Preview (center-right)
            CreateTmp(topBar, "NextCaption", "NEXT", 20f, FontStyles.Bold, Palette.UiTextMuted,
                new Vector2(145f, 44f), new Vector2(160f, 28f));
            var nextGo = new GameObject("NextPreviewImg");
            nextGo.transform.SetParent(topBar, false);
            var nextRt = nextGo.AddComponent<RectTransform>();
            nextRt.sizeDelta = new Vector2(62f, 62f);
            nextRt.anchoredPosition = new Vector2(145f, -2f);
            _nextPreviewImg = nextGo.AddComponent<UnityEngine.UI.Image>();
            _nextPreviewImg.raycastTarget = false;
            _nextPreviewImg.preserveAspect = true;
            _nextPreviewName = CreateTmp(topBar, "NextName", "Moon", 18f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(145f, -48f), new Vector2(180f, 26f));

            // Pause button (right)
            var pauseBtn = CreateActionButton(topBar, "PauseButton", "II", Palette.UiPanelElevated, Palette.UiTextPrimary,
                new Vector2(385f, 0f), new Vector2(92f, 92f), () => GameManager.Instance?.PauseRun());
            pauseBtn.GetComponentInChildren<TextMeshProUGUI>().fontSize = 32f;

            // Bottom Power-ups & Evolution Ring bar
            var bottomBar = CreateRoundedPanel(panel, "BottomHudBar", new Vector2(0.5f, 0f), new Vector2(980f, 178f), Palette.UiPanel);
            bottomBar.anchoredPosition = new Vector2(0f, 102f);

            // Evolution Ring icons row
            _evolutionRow = CreateEmptyRect(bottomBar, "EvolutionRow", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _evolutionRow.sizeDelta = new Vector2(920f, 58f);
            _evolutionRow.anchoredPosition = new Vector2(0f, 46f);
            var hlg = _evolutionRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 10f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            // Power-up buttons
            var shakeBtn = CreateActionButton(bottomBar, "ShakeButton", "SHAKE JAR", Palette.JarTrim, Palette.UiTextPrimary,
                new Vector2(-240f, -36f), new Vector2(420f, 76f), OnShakePressed);
            var shakeLabel = shakeBtn.GetComponentInChildren<TextMeshProUGUI>();
            shakeLabel.fontSize = 24f;
            shakeLabel.alignment = TextAlignmentOptions.Left;
            shakeLabel.rectTransform.anchoredPosition = new Vector2(24f, 0f);
            _shakeCountText = CreateTmp(shakeBtn.GetComponent<RectTransform>(), "ShakeCount", "x2", 24f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(145f, 0f), new Vector2(110f, 40f));

            var popBtn = CreateActionButton(bottomBar, "PopSmallestButton", "POP SMALL", Palette.VipPurple, Palette.UiTextPrimary,
                new Vector2(240f, -36f), new Vector2(420f, 76f), OnPopPressed);
            var popLabel = popBtn.GetComponentInChildren<TextMeshProUGUI>();
            popLabel.fontSize = 24f;
            popLabel.alignment = TextAlignmentOptions.Left;
            popLabel.rectTransform.anchoredPosition = new Vector2(24f, 0f);
            _popCountText = CreateTmp(popBtn.GetComponent<RectTransform>(), "PopCount", "x2", 24f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(145f, 0f), new Vector2(110f, 40f));

            return panel;
        }

        private RectTransform BuildToastPanel(RectTransform root)
        {
            var toast = CreateRoundedPanel(root, "DiscoveryToast", new Vector2(0.5f, 1f), new Vector2(920f, 128f), Palette.UiPanelElevated);
            toast.anchoredPosition = new Vector2(0f, -245f);

            var iconGo = new GameObject("ToastIcon");
            iconGo.transform.SetParent(toast, false);
            var iconRt = iconGo.AddComponent<RectTransform>();
            iconRt.sizeDelta = new Vector2(88f, 88f);
            iconRt.anchoredPosition = new Vector2(-370f, 0f);
            _toastIconImg = iconGo.AddComponent<UnityEngine.UI.Image>();
            _toastIconImg.raycastTarget = false;
            _toastIconImg.preserveAspect = true;

            _toastTitleText = CreateTmp(toast, "ToastTitle", "DISCOVERED: EARTH", 28f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(48f, 30f), new Vector2(720f, 40f));
            _toastTitleText.alignment = TextAlignmentOptions.Left;

            _toastFactText = CreateTmp(toast, "ToastFact", "Earth is the only known world with liquid oceans!", 22f, FontStyles.Normal, Palette.UiTextPrimary,
                new Vector2(48f, -24f), new Vector2(720f, 64f));
            _toastFactText.alignment = TextAlignmentOptions.Left;
            _toastFactText.textWrappingMode = TextWrappingModes.Normal;

            toast.gameObject.SetActive(false);
            return toast;
        }

        private RectTransform BuildPausePanel(RectTransform root)
        {
            var panel = CreatePanel(root, "PauseModal", Vector2.zero, Vector2.one, Palette.ScrimDark);
            var card = CreateRoundedPanel(panel, "PauseCard", new Vector2(0.5f, 0.5f), new Vector2(820f, 760f), Palette.UiPanel);

            CreateTmp(card, "PauseHeading", "SETTINGS & PAUSE", 44f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(0f, 285f), new Vector2(700f, 64f));

            CreateTmp(card, "MusicLabel", "MUSIC VOLUME", 26f, FontStyles.Bold, Palette.UiTextMuted,
                new Vector2(-210f, 175f), new Vector2(300f, 40f));
            _musicSlider = CreateSlider(card, "MusicSlider", new Vector2(120f, 175f), new Vector2(360f, 40f),
                v => AudioManager.Instance?.SetMusicVolume(v));

            CreateTmp(card, "SfxLabel", "SFX VOLUME", 26f, FontStyles.Bold, Palette.UiTextMuted,
                new Vector2(-210f, 85f), new Vector2(300f, 40f));
            _sfxSlider = CreateSlider(card, "SfxSlider", new Vector2(120f, 85f), new Vector2(360f, 40f),
                v => AudioManager.Instance?.SetSfxVolume(v));

            CreateActionButton(card, "ResumeButton", "CONTINUE", Palette.SuccessMint, Palette.SpaceDeep,
                new Vector2(0f, -55f), new Vector2(480f, 96f), () =>
                {
                    _pausePanel.gameObject.SetActive(false);
                    if (GameManager.Instance != null && GameManager.Instance.State == GameState.Paused)
                        GameManager.Instance.ResumeRun();
                });

            CreateActionButton(card, "PauseRestartButton", "RESTART", Palette.JarTrim, Palette.UiTextPrimary,
                new Vector2(-135f, -190f), new Vector2(240f, 88f), () =>
                {
                    _pausePanel.gameObject.SetActive(false);
                    GameManager.Instance?.RestartRun();
                });

            CreateActionButton(card, "PauseHomeButton", "HOME", Palette.UiPanelElevated, Palette.UiTextPrimary,
                new Vector2(135f, -190f), new Vector2(240f, 88f), () =>
                {
                    _pausePanel.gameObject.SetActive(false);
                    GameManager.Instance?.ReturnToTitle();
                });

            panel.gameObject.SetActive(false);
            return panel;
        }

        private RectTransform BuildEndedPanel(RectTransform root)
        {
            var panel = CreatePanel(root, "GameOverModal", Vector2.zero, Vector2.one, Palette.ScrimDark);
            var card = CreateRoundedPanel(panel, "EndedCard", new Vector2(0.5f, 0.5f), new Vector2(840f, 860f), Palette.UiPanel);

            CreateTmp(card, "EndedHeading", "JAR FULL!", 56f, FontStyles.Bold, Palette.DangerRed,
                new Vector2(0f, 320f), new Vector2(700f, 74f));

            _endedNewBestBadge = CreateTmp(card, "NewBestBadge", "NEW HIGH SCORE!", 28f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 240f), new Vector2(500f, 42f));

            _endedScoreText = CreateTmp(card, "EndedScore", "SCORE: 0", 44f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(0f, 155f), new Vector2(680f, 60f));
            _endedBestText = CreateTmp(card, "EndedBest", "BEST: 0", 34f, FontStyles.Bold, Palette.UiTextMuted,
                new Vector2(0f, 90f), new Vector2(680f, 48f));

            _reviveButton = CreateActionButton(card, "ReviveButton", "REVIVE (WATCH AD)", Palette.AccentGold, Palette.SpaceDeep,
                new Vector2(0f, -45f), new Vector2(540f, 108f), OnRevivePressed);
            _reviveBtnLabel = _reviveButton.GetComponentInChildren<TextMeshProUGUI>();

            CreateActionButton(card, "PlayAgainButton", "PLAY AGAIN", Palette.SuccessMint, Palette.SpaceDeep,
                new Vector2(0f, -180f), new Vector2(540f, 102f), () =>
                {
                    StartCoroutine(TransitionAndRun(() => GameManager.Instance?.RestartRun()));
                });

            CreateActionButton(card, "EndedHomeButton", "MAIN MENU", Palette.UiPanelElevated, Palette.UiTextPrimary,
                new Vector2(0f, -310f), new Vector2(360f, 82f), () => GameManager.Instance?.ReturnToTitle());

            panel.gameObject.SetActive(false);
            return panel;
        }

        private RectTransform BuildVipPanel(RectTransform root)
        {
            var panel = CreatePanel(root, "VipModal", Vector2.zero, Vector2.one, Palette.ScrimDark);
            var card = CreateRoundedPanel(panel, "VipCard", new Vector2(0.5f, 0.5f), new Vector2(860f, 920f), Palette.UiPanel);

            CreateTmp(card, "VipTitle", "COSMOS VIP PASS", 50f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 355f), new Vector2(740f, 70f));

            _vipStatusText = CreateTmp(card, "VipStatus", "Unlock the complete family arcade experience!", 26f, FontStyles.Normal, Palette.UiTextPrimary,
                new Vector2(0f, 275f), new Vector2(740f, 48f));

            CreateTmp(card, "VipPerks",
                "- Zero Forced Ads (Interrupt-Free Play)\n" +
                "- Unlimited Shake Jar & Pop Smallest\n" +
                "- All Learning Themes Unlocked (Fruits & Future Packs)\n" +
                "- Instant Revive Without Ads",
                28f, FontStyles.Normal, Palette.UiTextPrimary,
                new Vector2(0f, 95f), new Vector2(740f, 260f));

            var subBtn = CreateActionButton(card, "SubscribeVipButton", "GET VIP - $2.99 / MO", Palette.VipPurple, Palette.UiTextPrimary,
                new Vector2(0f, -125f), new Vector2(580f, 112f), OnSubscribeVipPressed);
            _vipPriceBtnLabel = subBtn.GetComponentInChildren<TextMeshProUGUI>();

            CreateActionButton(card, "RestoreVipButton", "RESTORE PURCHASES", Palette.UiPanelElevated, Palette.UiTextMuted,
                new Vector2(0f, -250f), new Vector2(440f, 78f), OnRestoreVipPressed);

            CreateActionButton(card, "CloseVipButton", "CLOSE", Palette.JarWall, Palette.UiTextPrimary,
                new Vector2(0f, -360f), new Vector2(280f, 76f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    _vipPanel.gameObject.SetActive(false);
                });

            panel.gameObject.SetActive(false);
            return panel;
        }

        private CanvasGroup BuildFadeOverlay(RectTransform root)
        {
            var panel = CreatePanel(root, "ScreenFadeOverlay", Vector2.zero, Vector2.one, Palette.SpaceDeep);
            var img = panel.GetComponent<UnityEngine.UI.Image>();
            img.raycastTarget = false;
            var cg = panel.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            return cg;
        }

        private void HandleStateChanged(GameState state)
        {
            _titlePanel.gameObject.SetActive(state == GameState.Title);
            _hudPanel.gameObject.SetActive(state == GameState.Playing || state == GameState.Paused || state == GameState.Ended);
            _pausePanel.gameObject.SetActive(state == GameState.Paused);
            _endedPanel.gameObject.SetActive(state == GameState.Ended);

            if (state == GameState.Ended && GameManager.Instance != null)
            {
                var gm = GameManager.Instance;
                _endedScoreText.text = $"SCORE: {gm.Score}";
                _endedBestText.text = $"BEST: {gm.BestScore}";
                _endedNewBestBadge.gameObject.SetActive(gm.Score > 0 && gm.Score >= gm.BestScore);

                bool canRevive = !gm.HasUsedReviveThisRun;
                _reviveButton.gameObject.SetActive(canRevive);
                if (_reviveBtnLabel != null)
                {
                    bool vip = MonetizationCoordinator.Instance != null && MonetizationCoordinator.Instance.IsVipActive;
                    _reviveBtnLabel.text = vip ? "VIP FREE REVIVE" : "REVIVE (WATCH AD)";
                }

                MonetizationCoordinator.Instance?.TryShowInterstitialOnGameOver();
            }

            RefreshStaticLabels();
        }

        private void HandleScoreChanged(int score, int best, bool isNewBest)
        {
            _bestText.text = best.ToString();
            if (_scoreAnimRoutine != null) StopCoroutine(_scoreAnimRoutine);
            _scoreAnimRoutine = StartCoroutine(AnimateScoreRoutine(_displayedScore, score));
        }

        private IEnumerator AnimateScoreRoutine(int from, int to)
        {
            if (from == to)
            {
                _displayedScore = to;
                _scoreText.text = to.ToString();
                yield break;
            }

            yield return Ease.Tween(0.28f, t =>
            {
                _displayedScore = Mathf.RoundToInt(Mathf.Lerp(from, to, t));
                _scoreText.text = _displayedScore.ToString();
            }, Ease.OutCubic, unscaled: true);

            _displayedScore = to;
            _scoreText.text = to.ToString();
        }

        private void HandleNextTierChanged(int nextTierIndex)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.ActiveTheme == null) return;
            var tier = gm.ActiveTheme.GetTier(nextTierIndex);
            if (tier == null) return;

            _nextPreviewImg.sprite = SpriteFactory.GetTierSprite(gm.ActiveTheme.themeId, tier);
            _nextPreviewImg.color = Palette.SpriteIdentity;
            _nextPreviewName.text = tier.displayName;
        }

        private void HandleThemeChanged(ThemeConfig theme)
        {
            if (theme == null) return;
            RebuildEvolutionRow(theme);
            if (GameManager.Instance != null)
                HandleNextTierChanged(GameManager.Instance.NextTierIndex);
            RefreshStaticLabels();
        }

        private void RebuildEvolutionRow(ThemeConfig theme)
        {
            for (int i = _evolutionRow.childCount - 1; i >= 0; i--)
                Destroy(_evolutionRow.GetChild(i).gameObject);
            _evolutionIcons.Clear();

            for (int i = 0; i < theme.tiers.Count; i++)
            {
                var tier = theme.tiers[i];
                var go = new GameObject($"Evo_{tier.displayName}");
                go.transform.SetParent(_evolutionRow, false);
                var rt = go.AddComponent<RectTransform>();
                float iconSize = Mathf.Lerp(34f, 60f, (float)i / Mathf.Max(1, theme.tiers.Count - 1));
                rt.sizeDelta = new Vector2(iconSize, iconSize);
                var img = go.AddComponent<UnityEngine.UI.Image>();
                img.sprite = SpriteFactory.GetTierSprite(theme.themeId, tier);
                img.color = Palette.SpriteIdentity;
                img.raycastTarget = false;
                img.preserveAspect = true;
                _evolutionIcons.Add(img);
            }
        }

        private void HandleTierDiscovered(MergeTierData tier, bool isFirstEver)
        {
            if (tier == null || GameManager.Instance == null) return;
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ShowToastRoutine(GameManager.Instance.ActiveTheme.themeId, tier, isFirstEver));
        }

        private IEnumerator ShowToastRoutine(string themeId, MergeTierData tier, bool isFirstEver)
        {
            _toastPanel.gameObject.SetActive(true);
            _toastIconImg.sprite = SpriteFactory.GetTierSprite(themeId, tier);
            _toastTitleText.text = (isFirstEver ? "NEW DISCOVERY: " : "MERGED: ") + tier.displayName.ToUpperInvariant();
            _toastFactText.text = tier.funFact;

            _toastPanel.localScale = Vector3.one * 0.85f;
            yield return Ease.Tween(0.28f, t =>
            {
                _toastPanel.localScale = Vector3.LerpUnclamped(Vector3.one * 0.85f, Vector3.one, t);
            }, Ease.OutBack, unscaled: true);

            yield return new WaitForSecondsRealtime(2.6f);

            yield return Ease.Tween(0.20f, t =>
            {
                _toastPanel.localScale = Vector3.Lerp(Vector3.one, Vector3.one * 0.85f, t);
            }, Ease.OutCubic, unscaled: true);

            _toastPanel.gameObject.SetActive(false);
        }

        private void SelectThemeWithCheck(string themeId)
        {
            AudioManager.Instance?.PlayUiClick();
            var save = SaveService.Instance;
            if (save != null && !save.IsThemeUnlocked(themeId))
            {
                var coord = MonetizationCoordinator.Instance;
                if (coord != null && coord.AdProvider != null && coord.AdProvider.IsRewardedReady)
                {
                    coord.RequestRewarded($"unlock_{themeId}", success =>
                    {
                        if (success)
                        {
                            save.UnlockTheme(themeId);
                            GameManager.Instance?.SelectTheme(themeId);
                        }
                    });
                    return;
                }

                // Offer VIP modal if ad provider isn't ready
                OpenVipModal();
                return;
            }

            GameManager.Instance?.SelectTheme(themeId);
        }

        private void OnShakePressed()
        {
            AudioManager.Instance?.PlayUiClick();
            var power = FindAnyObjectByType<PowerUpController>();
            if (power == null) return;

            if (power.TryShakeJar())
            {
                RefreshStaticLabels();
                return;
            }

            MonetizationCoordinator.Instance?.RequestRewarded("powerup_shake", success =>
            {
                if (success) power.ExecuteShakeJar();
            });
        }

        private void OnPopPressed()
        {
            AudioManager.Instance?.PlayUiClick();
            var power = FindAnyObjectByType<PowerUpController>();
            if (power == null) return;

            if (power.TryPopSmallest())
            {
                RefreshStaticLabels();
                return;
            }

            MonetizationCoordinator.Instance?.RequestRewarded("powerup_pop", success =>
            {
                if (success) power.ExecutePopSmallest();
            });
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
            bool vip = save != null && save.Data.isVipActive;
            string activeTheme = GameManager.Instance != null && GameManager.Instance.ActiveTheme != null
                ? GameManager.Instance.ActiveTheme.themeId
                : "planets";

            if (_planetsBtnLabel != null)
                _planetsBtnLabel.text = activeTheme == "planets" ? "SOLAR SYSTEM [ACTIVE]" : "SOLAR SYSTEM (FREE)";

            if (_fruitsBtnLabel != null)
            {
                bool fruitsUnlocked = save != null && save.IsThemeUnlocked("fruits");
                _fruitsBtnLabel.text = activeTheme == "fruits"
                    ? "CUTE FRUITS [ACTIVE]"
                    : (fruitsUnlocked ? "CUTE FRUITS (READY)" : "CUTE FRUITS (AD / VIP)");
            }

            if (_shakeCountText != null)
                _shakeCountText.text = vip ? "VIP" : (save != null && save.Data.shakeCharges > 0 ? $"x{save.Data.shakeCharges}" : "AD");

            if (_popCountText != null)
                _popCountText.text = vip ? "VIP" : (save != null && save.Data.popCharges > 0 ? $"x{save.Data.popCharges}" : "AD");

            if (_musicSlider != null && AudioManager.Instance != null)
                _musicSlider.SetValueWithoutNotify(AudioManager.Instance.MusicVolume);
            if (_sfxSlider != null && AudioManager.Instance != null)
                _sfxSlider.SetValueWithoutNotify(AudioManager.Instance.SfxVolume);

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
                yield return Ease.Tween(0.16f, t => _fadeGroup.alpha = t, Ease.OutCubic, unscaled: true);
            action?.Invoke();
            if (_fadeGroup != null)
                yield return Ease.Tween(0.18f, t => _fadeGroup.alpha = 1f - t, Ease.OutCubic, unscaled: true);
        }

        private IEnumerator PulseTitlePromptRoutine()
        {
            while (true)
            {
                if (_titlePromptText != null && _titlePanel.gameObject.activeInHierarchy)
                {
                    float a = 0.6f + 0.4f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.2f));
                    var c = Palette.UiTextMuted;
                    c.a = a;
                    _titlePromptText.color = c;
                }
                yield return null;
            }
        }

        private static RectTransform CreateEmptyRect(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static RectTransform CreatePanel(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            var rt = CreateEmptyRect(parent, name, anchorMin, anchorMax);
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.color = color;
            return rt;
        }

        private static RectTransform CreateRoundedPanel(RectTransform parent, string name, Vector2 anchor, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = SpriteFactory.GetRoundedPanelSprite("ui_rounded_28", 28);
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = color;
            return rt;
        }

        private static TextMeshProUGUI CreateTmp(RectTransform parent, string name, string text, float fontSize, FontStyles style, Color color, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static UnityEngine.UI.Button CreateActionButton(RectTransform parent, string name, string label, Color bgColor, Color textColor, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            var rt = CreateRoundedPanel(parent, name, new Vector2(0.5f, 0.5f), size, bgColor);
            rt.anchoredPosition = pos;

            var btn = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = rt.GetComponent<UnityEngine.UI.Image>();
            btn.onClick.AddListener(onClick);

            CreateTmp(rt, "Label", label, 32f, FontStyles.Bold, textColor, Vector2.zero, new Vector2(size.x - 24f, size.y - 12f));
            return btn;
        }

        private static UnityEngine.UI.Slider CreateSlider(RectTransform parent, string name, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction<float> onValueChanged)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;

            var bg = CreateRoundedPanel(rt, "Background", new Vector2(0.5f, 0.5f), size, Palette.SpaceDeep);
            bg.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            var fillArea = CreateEmptyRect(rt, "Fill Area", Vector2.zero, Vector2.one);
            var fill = CreateRoundedPanel(fillArea, "Fill", new Vector2(0.5f, 0.5f), size, Palette.SuccessMint);
            fill.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            var handleArea = CreateEmptyRect(rt, "Handle Slide Area", Vector2.zero, Vector2.one);
            var handle = CreateRoundedPanel(handleArea, "Handle", new Vector2(0.5f, 0.5f), new Vector2(44f, 44f), Palette.UiTextPrimary);

            var slider = go.AddComponent<UnityEngine.UI.Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<UnityEngine.UI.Image>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.onValueChanged.AddListener(onValueChanged);
            return slider;
        }
    }
}
