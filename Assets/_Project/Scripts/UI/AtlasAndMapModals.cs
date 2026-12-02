using System;
using CosmosMerge.Audio;
using CosmosMerge.Core;
using CosmosMerge.Monetization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CosmosMerge.UI
{
    /// <summary>
    /// Builds and refreshes the 30-Level Map (Worlds 1-3), Cosmic Atlas (EdTech Encyclopedia),
    /// and Achievements / Leaderboard Hall of Fame modals following ProgressionModals.tsx.
    /// </summary>
    public class AtlasAndMapModals
    {
        private readonly RectTransform _mapPanel;
        private readonly RectTransform _mapContent;
        private readonly ScrollRect _mapScrollRect;

        private readonly RectTransform _atlasPanel;
        private readonly RectTransform _atlasContent;
        private readonly TextMeshProUGUI _atlasHeaderStats;
        private readonly RectTransform _atlasProgressFill;
        private readonly Image[] _atlasTabImgs = new Image[3];
        private readonly TextMeshProUGUI[] _atlasTabLabels = new TextMeshProUGUI[3];
        private readonly Image _atlasInspectorOrb;
        private readonly TextMeshProUGUI _atlasInspectorTitle;
        private readonly TextMeshProUGUI _atlasInspectorFact;
        private string _atlasWorldFilter = "planets";
        private int _atlasSelectedTier;

        private readonly RectTransform _hallPanel;
        private readonly RectTransform _hallContent;

        private readonly Action<int> _onSelectLevel;
        private readonly Action<string> _onSelectThemeEndless;
        private readonly Action _onOpenVip;

        public bool IsAnyOpen => (_mapPanel != null && _mapPanel.gameObject.activeSelf) ||
                                 (_atlasPanel != null && _atlasPanel.gameObject.activeSelf) ||
                                 (_hallPanel != null && _hallPanel.gameObject.activeSelf);

        public AtlasAndMapModals(
            RectTransform root,
            Action<int> onSelectLevel,
            Action<string> onSelectThemeEndless,
            Action onOpenVip)
        {
            _onSelectLevel = onSelectLevel;
            _onSelectThemeEndless = onSelectThemeEndless;
            _onOpenVip = onOpenVip;

            // 1. 30-Level Map Modal
            _mapPanel = UiKit.CreatePanel(root, "LevelMapModal", Vector2.zero, Vector2.one, new Color(0.01f, 0.02f, 0.06f, 0.91f));
            var mapCard = CreateModalCard(_mapPanel, "MapCard", Palette.NeonCyan);
            CreateModalHeader(mapCard, Loc.Get("map.title"), Loc.Get("map.subtitle"),
                SpriteFactory.GetMapPinIcon(), Palette.NeonCyan, CloseAll);
            _mapContent = CreateScrollList(mapCard, "MapScroll", new Vector2(0f, -20f), new Vector2(920f, 1236f));
            _mapScrollRect = _mapContent.GetComponentInParent<ScrollRect>();

            // Prominent scroll cue beneath map list so players clearly discover all 30 levels & Endless worlds
            var scrollCue = UiKit.CreateGlassPanel(mapCard, "MapScrollCue", new Vector2(0.5f, 0.5f),
                new Vector2(888f, 52f),
                new Color(0.06f, 0.14f, 0.28f, 0.96f),
                new Color(0.03f, 0.07f, 0.16f, 0.98f),
                Palette.GlassStrokeFocus, Palette.GlassSpecularSubtle, 18);
            scrollCue.anchoredPosition = new Vector2(0f, -706f);
            UiKit.CreateTmp(scrollCue, "CueTxt", Loc.Get("map.scroll_cue"), 22f, FontStyles.Bold, Palette.IceBlue,
                Vector2.zero, new Vector2(860f, 40f));

            _mapPanel.gameObject.SetActive(false);

            // 2. Cosmic Atlas Modal (EdTech Encyclopedia across all 3 Worlds)
            _atlasPanel = UiKit.CreatePanel(root, "CosmicAtlasModal", Vector2.zero, Vector2.one, new Color(0.01f, 0.02f, 0.06f, 0.91f));
            var atlasCard = CreateModalCard(_atlasPanel, "AtlasCard", Palette.NeonCyan);
            _atlasHeaderStats = CreateModalHeader(atlasCard, "COSMIC ATLAS", "DISCOVERED: 0 / 33  •  3 WORLDS",
                SpriteFactory.GetGlobeIcon(), Palette.NeonCyan, CloseAll);

            // Progress gauge + 3 World Filter Tabs
            var progTrack = UiKit.CreateGlassPanel(atlasCard, "AtlasProgTrack", new Vector2(0.5f, 0.5f),
                new Vector2(880f, 18f),
                new Color(0.04f, 0.06f, 0.14f, 0.94f), new Color(0.02f, 0.03f, 0.08f, 0.98f),
                new Color(0.58f, 0.77f, 1f, 0.22f), new Color(1f, 1f, 1f, 0.14f), 9);
            progTrack.anchoredPosition = new Vector2(0f, 594f);
            _atlasProgressFill = UiKit.CreateEmptyRect(progTrack, "AtlasProgFill", new Vector2(0f, 0f), new Vector2(0f, 1f));
            _atlasProgressFill.pivot = new Vector2(0f, 0.5f);
            _atlasProgressFill.anchoredPosition = Vector2.zero;
            _atlasProgressFill.sizeDelta = new Vector2(60f, 0f);
            var fillImg = _atlasProgressFill.gameObject.AddComponent<Image>();
            fillImg.sprite = SpriteFactory.GetGlassPanelSprite("atlas_prog_fill",
                Palette.NeonCyan, Palette.NeonMagenta, new Color(1f, 1f, 1f, 0.4f), Color.white, 9);
            fillImg.type = Image.Type.Sliced;

            string[] tabIds = { "planets", "fruits", "ocean" };
            string[] tabNames = { "SPACE", "FRUITS", "OCEAN" };
            float[] tabX = { -296f, 0f, 296f };
            for (int i = 0; i < 3; i++)
            {
                string wid = tabIds[i];
                var tabBtn = UiKit.CreateGlassButton(atlasCard, $"AtlasTab_{wid}", tabNames[i],
                    new Color(0.10f, 0.16f, 0.34f, 0.92f), new Color(0.05f, 0.08f, 0.18f, 0.96f),
                    Palette.NeonCyan, Palette.UiTextPrimary,
                    new Vector2(tabX[i], 534f), new Vector2(280f, 64f),
                    () =>
                    {
                        AudioManager.Instance?.PlayUiClick();
                        _atlasWorldFilter = wid;
                        _atlasSelectedTier = 0;
                        RebuildAtlas();
                    }, 22f, 20);
                _atlasTabImgs[i] = tabBtn.GetComponent<Image>();
                _atlasTabLabels[i] = tabBtn.GetComponentInChildren<TextMeshProUGUI>();
            }

            _atlasContent = CreateScrollList(atlasCard, "AtlasScroll", new Vector2(0f, 18f), new Vector2(920f, 920f));

            // Interactive Science Fun Fact Inspector at bottom of Atlas
            var inspector = UiKit.CreateGlassPanel(atlasCard, "AtlasInspector", new Vector2(0.5f, 0.5f),
                new Vector2(890f, 224f),
                new Color(0.05f, 0.08f, 0.18f, 0.95f), new Color(0.025f, 0.045f, 0.11f, 0.98f),
                Palette.AccentGold, new Color(1f, 0.92f, 0.6f, 0.35f), 28);
            inspector.anchoredPosition = new Vector2(0f, -616f);
            _atlasInspectorOrb = UiKit.CreateIconImage(inspector, "InspOrb", SpriteFactory.GetTierSprite(0, "planets"),
                new Vector2(-346f, 0f), new Vector2(132f, 132f));
            _atlasInspectorTitle = UiKit.CreateTmp(inspector, "InspTitle", "#1 ASTEROID", 28f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(68f, 56f), new Vector2(650f, 38f), TextAlignmentOptions.Left);
            _atlasInspectorFact = UiKit.CreateTmp(inspector, "InspFact", "", 22f, FontStyles.Normal, Palette.UiTextSecondary,
                new Vector2(68f, -22f), new Vector2(650f, 114f), TextAlignmentOptions.Left);
            _atlasInspectorFact.textWrappingMode = TextWrappingModes.Normal;

            _atlasPanel.gameObject.SetActive(false);

            // 3. Trophies & Leaderboard Hall of Fame Modal
            _hallPanel = UiKit.CreatePanel(root, "HallOfFameModal", Vector2.zero, Vector2.one, new Color(0.01f, 0.02f, 0.06f, 0.91f));
            var hallCard = CreateModalCard(_hallPanel, "HallCard", Palette.AccentGold);
            CreateModalHeader(hallCard, "HALL OF FAME", "TROPHIES & LOCAL PRACTICE RANKS",
                SpriteFactory.GetTrophyIcon(), Palette.AccentGold, CloseAll);
            _hallContent = CreateScrollList(hallCard, "HallScroll", new Vector2(0f, -56f), new Vector2(920f, 1300f));
            _hallPanel.gameObject.SetActive(false);
        }

        private static RectTransform CreateModalCard(RectTransform panel, string name, Color borderAccent)
        {
            var safe = UiKit.CreateEmptyRect(panel, $"{name}_Safe", Vector2.zero, Vector2.one);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            return UiKit.CreateGlassPanel(safe, name, new Vector2(0.5f, 0.5f),
                new Vector2(980f, 1540f),
                new Color(0.08f, 0.13f, 0.28f, 0.98f),
                new Color(0.03f, 0.05f, 0.13f, 0.99f),
                new Color(borderAccent.r, borderAccent.g, borderAccent.b, 0.52f),
                new Color(0.85f, 0.94f, 1f, 0.45f), 40, withShadow: true, shadowAlpha: 0.62f);
        }

        private static TextMeshProUGUI CreateModalHeader(RectTransform card, string title, string sub,
            Sprite icon, Color accent, UnityEngine.Events.UnityAction onClose)
        {
            var iconTile = UiKit.CreateGlassPanel(card, "HeaderIconTile", new Vector2(0.5f, 0.5f), new Vector2(88f, 88f),
                new Color(0.08f, 0.18f, 0.36f, 0.95f), new Color(0.04f, 0.09f, 0.20f, 0.98f),
                accent, new Color(1f, 1f, 1f, 0.45f), 24);
            iconTile.anchoredPosition = new Vector2(-396f, 682f);
            UiKit.CreateIconImage(iconTile, "HeaderIcon", icon, Vector2.zero, new Vector2(52f, 52f), accent);

            UiKit.CreateTmp(card, "HeaderTitle", title, 40f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(-46f, 698f), new Vector2(580f, 48f), TextAlignmentOptions.Left);
            var subTmp = UiKit.CreateTmp(card, "HeaderSub", sub, 21f, FontStyles.Bold, accent,
                new Vector2(-46f, 658f), new Vector2(580f, 30f), TextAlignmentOptions.Left);

            UiKit.CreateGlassCircleButton(card, "CloseModalBtn", new Vector2(404f, 682f), 74f,
                SpriteFactory.GetCloseIcon(), Palette.UiTextMuted, new Vector2(34f, 34f), onClose);

            return subTmp;
        }

        public void OpenLevelMap()
        {
            AudioManager.Instance?.PlayUiClick();
            CloseAllSilent();
            RebuildLevelMap();
            _mapPanel.gameObject.SetActive(true);

            if (_mapScrollRect != null)
            {
                Canvas.ForceUpdateCanvases();
                int unlocked = SaveService.Instance != null ? SaveService.Instance.Data.highestUnlockedLevel : 1;
                int total = GameManager.Instance != null ? Mathf.Max(1, GameManager.Instance.CampaignLevels.Count) : 30;
                float norm = ComputeMapScrollNormalizedPosition(unlocked, total);
                _mapScrollRect.verticalNormalizedPosition = norm;
            }
        }

        public static float ComputeMapScrollNormalizedPosition(int unlockedLevel, int totalLevels)
        {
            if (unlockedLevel <= 2 || totalLevels <= 4) return 1f;
            float t = Mathf.Clamp01((unlockedLevel - 2f) / Mathf.Max(1f, totalLevels - 4f));
            return 1f - t;
        }

        public void OpenAtlas() => OpenCosmicAtlas();

        public void OpenCosmicAtlas()
        {
            AudioManager.Instance?.PlayUiClick();
            CloseAllSilent();
            if (GameManager.Instance != null && GameManager.Instance.ActiveTheme != null)
                _atlasWorldFilter = GameManager.Instance.ActiveTheme.themeId;
            RebuildAtlas();
            _atlasPanel.gameObject.SetActive(true);
        }

        public void OpenHallOfFame()
        {
            AudioManager.Instance?.PlayUiClick();
            CloseAllSilent();
            RebuildHallOfFame();
            _hallPanel.gameObject.SetActive(true);
        }

        public void CloseAll()
        {
            AudioManager.Instance?.PlayUiClick();
            CloseAllSilent();
        }

        public void CloseAllSilent()
        {
            if (_mapPanel != null) _mapPanel.gameObject.SetActive(false);
            if (_atlasPanel != null) _atlasPanel.gameObject.SetActive(false);
            if (_hallPanel != null) _hallPanel.gameObject.SetActive(false);
        }

        private void RebuildLevelMap()
        {
            ClearChildren(_mapContent);
            var gm = GameManager.Instance;
            if (gm == null) return;

            var save = SaveService.Instance;
            int unlocked = save != null ? save.Data.highestUnlockedLevel : 1;

            var levels = gm.CampaignLevels;
            for (int i = 0; i < levels.Count; i++)
            {
                var lvl = levels[i];
                if (i == 0)
                    AddWorldHeaderBanner(_mapContent, "WORLD 1: SOLAR SYSTEM (1-10)", "planets", Palette.NeonCyan);
                else if (i == 10)
                    AddWorldHeaderBanner(_mapContent, "WORLD 2: TROPICAL FRUITS (11-20)", "fruits", Palette.SuccessMint);
                else if (i == 20)
                    AddWorldHeaderBanner(_mapContent, "WORLD 3: DEEP OCEAN (21-30)", "ocean", Palette.IceBlue);

                bool canPlay = lvl.levelNumber <= unlocked;
                bool isCurrent = lvl.levelNumber == unlocked;
                int stars = save != null ? save.GetLevelStars(lvl.levelNumber) : 0;

                Color bgTop = isCurrent
                    ? new Color(0.09f, 0.22f, 0.40f, 0.96f)
                    : (canPlay ? new Color(0.09f, 0.14f, 0.30f, 0.92f) : new Color(0.05f, 0.08f, 0.18f, 0.85f));
                Color bgBot = isCurrent
                    ? new Color(0.04f, 0.11f, 0.24f, 0.98f)
                    : (canPlay ? new Color(0.05f, 0.08f, 0.18f, 0.96f) : new Color(0.03f, 0.04f, 0.11f, 0.92f));
                Color strokeCol = isCurrent ? Palette.GlassStrokeFocus : Palette.GlassStrokeSubtle;

                var row = UiKit.CreateGlassPanel(_mapContent, $"LvlRow_{lvl.levelNumber}",
                    new Vector2(0.5f, 0.5f), new Vector2(876f, 140f),
                    bgTop, bgBot, strokeCol, Palette.GlassSpecularSubtle, 24);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 140f;

                var theme = BuildTempTheme(lvl.themeId);
                var targetTier = theme.GetTier(lvl.targetTierIndex);
                Sprite targetSp = lvl.objectiveKind == ObjectiveKind.MeltCryoIce
                    ? SpriteFactory.GetIceCrystalIcon()
                    : SpriteFactory.GetTierSprite(theme.themeId, targetTier);
                UnityEngine.Object.Destroy(theme);

                UiKit.CreateIconImage(row, "TargetIcon", targetSp, new Vector2(-374f, 0f), new Vector2(84f, 84f),
                    canPlay ? (lvl.objectiveKind == ObjectiveKind.MeltCryoIce ? Palette.IceBlue : Color.white) : new Color(0.5f, 0.5f, 0.5f, 0.55f));

                var titleTmp = UiKit.CreateTmp(row, "Title", $"LV {lvl.levelNumber}: {lvl.levelTitle.ToUpperInvariant()}",
                    27f, FontStyles.Bold, canPlay ? Palette.UiTextPrimary : Palette.UiTextMuted,
                    new Vector2(-102f, 24f), new Vector2(418f, 56f), TextAlignmentOptions.Left);
                titleTmp.textWrappingMode = TextWrappingModes.Normal;
                titleTmp.enableAutoSizing = true;
                titleTmp.fontSizeMin = 24f;
                titleTmp.fontSizeMax = 27f;

                string cleanSummary = (lvl.objectiveSummary ?? "")
                    .Replace(" Before Time Runs Out!", "")
                    .Replace(" Before Drops Run Out!", "")
                    .Replace(" via Nearby Merges!", "");
                string goalLine = $"{cleanSummary}  •  +{lvl.coinReward}C";
                var subTmp = UiKit.CreateTmp(row, "Sub", goalLine, 22f, FontStyles.Normal,
                    canPlay ? Palette.UiTextSecondary : Palette.UiTextMuted,
                    new Vector2(-102f, -32f), new Vector2(418f, 36f), TextAlignmentOptions.Left);
                subTmp.textWrappingMode = TextWrappingModes.NoWrap;
                subTmp.overflowMode = TextOverflowModes.Ellipsis;

                if (isCurrent)
                {
                    var curPill = UiKit.CreateRoundedPanel(row, "CurrentTag", new Vector2(0.5f, 0.5f),
                        new Vector2(144f, 34f), Palette.NeonCyan, 16);
                    curPill.anchoredPosition = new Vector2(194f, 28f);
                    UiKit.CreateTmp(curPill, "CurTxt", Loc.Get("map.current"), 22f, FontStyles.Bold, Palette.SpaceDeep,
                        Vector2.zero, new Vector2(136f, 28f));
                }
                else
                {
                    Sprite starSp = SpriteFactory.GetStarSprite();
                    for (int s = 0; s < 3; s++)
                    {
                        Color sCol = s < stars ? Palette.AccentGold : new Color(0.35f, 0.42f, 0.56f, 0.30f);
                        UiKit.CreateIconImage(row, $"Star_{s}", starSp,
                            new Vector2(158f + s * 36f, 28f), new Vector2(30f, 30f), sCol);
                    }
                }

                string modeTag = lvl.playStyle == LevelPlayStyle.TimerRush
                    ? $"{Mathf.CeilToInt(lvl.timeLimitSeconds)}s RUSH"
                    : (lvl.playStyle == LevelPlayStyle.BossFinale
                        ? $"BOSS • {lvl.maxDrops}"
                        : (lvl.maxDrops > 0 ? $"{lvl.maxDrops} DROPS" : Loc.Get("map.relaxed")));
                Color tagBg = lvl.playStyle == LevelPlayStyle.TimerRush
                    ? new Color(0.96f, 0.62f, 0.04f, 0.22f)
                    : (lvl.playStyle == LevelPlayStyle.BossFinale
                        ? new Color(0.62f, 0.31f, 0.87f, 0.28f)
                        : (lvl.maxDrops > 0 ? new Color(0.22f, 0.74f, 0.97f, 0.18f) : new Color(1f, 1f, 1f, 0.08f)));
                Color tagTxtCol = lvl.playStyle == LevelPlayStyle.TimerRush
                    ? Palette.AccentGold
                    : (lvl.playStyle == LevelPlayStyle.BossFinale
                        ? Palette.IceBlue
                        : (lvl.maxDrops > 0 ? Palette.IceBlue : Palette.UiTextSecondary));
                var tagPill = UiKit.CreateRoundedPanel(row, "ModeTag", new Vector2(0.5f, 0.5f), new Vector2(148f, 34f), tagBg, 16);
                tagPill.anchoredPosition = new Vector2(194f, -26f);
                var tagTxt = UiKit.CreateTmp(tagPill, "ModeTxt", modeTag, 22f, FontStyles.Bold, tagTxtCol,
                    Vector2.zero, new Vector2(140f, 28f));
                tagTxt.enableAutoSizing = true;
                tagTxt.fontSizeMin = 19f;
                tagTxt.fontSizeMax = 22f;

                int capturedLevel = lvl.levelNumber;
                if (canPlay)
                {
                    UiKit.CreateTactile3DButton(row, "GoBtn", Loc.Get("map.play"),
                        Palette.MintTop, Palette.MintBot, Palette.MintLip,
                        new Color(0.5f, 1f, 0.8f, 0.5f), Palette.SpaceDeep,
                        new Vector2(348f, -2f), new Vector2(140f, 70f), () =>
                        {
                            CloseAllSilent();
                            _onSelectLevel?.Invoke(capturedLevel);
                        }, 24f, withSheen: false);
                }
                else
                {
                    var lockBox = UiKit.CreateRoundedPanel(row, "GoBtn", new Vector2(0.5f, 0.5f),
                        new Vector2(140f, 70f), Palette.JarWall, 20);
                    lockBox.anchoredPosition = new Vector2(348f, -2f);
                    UiKit.CreateIconImage(lockBox, "LockIcon", SpriteFactory.GetLockIcon(),
                        Vector2.zero, new Vector2(34f, 34f), Palette.UiTextMuted);
                }
            }

            AddSectionBanner(_mapContent, "ENDLESS SANDBOX WORLDS", Palette.VipPurple);
            AddEndlessUnlockRow("planets", "ENDLESS: SOLAR SYSTEM", Palette.NeonCyan);
            AddEndlessUnlockRow("fruits", "ENDLESS: TROPICAL FRUITS", Palette.SuccessMint);
            AddEndlessUnlockRow("ocean", "ENDLESS: DEEP OCEAN", Palette.IceBlue);
        }

        private void AddWorldHeaderBanner(RectTransform parent, string title, string themeId, Color accent)
        {
            var banner = UiKit.CreateGlassPanel(parent, $"WorldHdr_{themeId}", new Vector2(0.5f, 0.5f),
                new Vector2(876f, 72f),
                new Color(accent.r * 0.18f, accent.g * 0.18f, accent.b * 0.25f, 0.92f),
                new Color(0.04f, 0.06f, 0.14f, 0.96f),
                accent, new Color(1f, 1f, 1f, 0.22f), 20);
            banner.gameObject.AddComponent<LayoutElement>().preferredHeight = 72f;
            UiKit.CreateIconImage(banner, "WorldOrb", SpriteFactory.GetTierSprite(10, themeId),
                new Vector2(-386f, 0f), new Vector2(54f, 54f));
            UiKit.CreateTmp(banner, "WorldTitle", title, 23f, FontStyles.Bold, accent,
                new Vector2(36f, 0f), new Vector2(740f, 40f), TextAlignmentOptions.Left);
        }

        private void AddEndlessUnlockRow(string themeId, string title, Color accent)
        {
            var save = SaveService.Instance;
            bool unlocked = save == null || save.IsThemeUnlocked(themeId);
            string label = unlocked ? title : $"{title} (AD / VIP)";

            var row = UiKit.CreateGlassPanel(_mapContent, $"EndlessRow_{themeId}",
                new Vector2(0.5f, 0.5f), new Vector2(876f, 96f),
                new Color(0.10f, 0.14f, 0.30f, 0.92f), new Color(0.05f, 0.07f, 0.18f, 0.96f),
                accent, new Color(1f, 1f, 1f, 0.22f), 22);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 96f;

            UiKit.CreateIconImage(row, "EndlessOrb", SpriteFactory.GetTierSprite(10, themeId),
                new Vector2(-374f, 0f), new Vector2(64f, 64f));

            UiKit.CreateTactile3DButton(row, $"Endless_{themeId}", label,
                Palette.CyanTop, Palette.CyanBot, Palette.CyanLip, accent, Palette.SpaceDeep,
                new Vector2(46f, 0f), new Vector2(710f, 68f), () =>
                {
                    if (unlocked)
                    {
                        CloseAllSilent();
                        _onSelectThemeEndless?.Invoke(themeId);
                        return;
                    }

                    var coord = MonetizationCoordinator.Instance;
                    if (coord != null && coord.AdProvider != null && coord.AdProvider.IsRewardedReady)
                    {
                        coord.RequestRewarded($"unlock_{themeId}", granted =>
                        {
                            if (granted)
                            {
                                save?.UnlockTheme(themeId);
                                CloseAllSilent();
                                _onSelectThemeEndless?.Invoke(themeId);
                            }
                        });
                    }
                    else
                    {
                        CloseAllSilent();
                        _onOpenVip?.Invoke();
                    }
                }, 23f, withSheen: false);
        }

        private void RebuildAtlas()
        {
            ClearChildren(_atlasContent);
            var save = SaveService.Instance;
            int discoveredCount = 0;
            int totalCount = 0;

            var planets = GameManager.CreatePlanetsThemeRuntime();
            var fruits = GameManager.CreateFruitsThemeRuntime();
            var ocean = GameManager.CreateOceanThemeRuntime();
            ThemeConfig[] packs = { planets, fruits, ocean };
            string[] tabIds = { "planets", "fruits", "ocean" };
            string[] tabNames = { "SPACE", "FRUITS", "OCEAN" };
            int[] worldCounts = new int[3];

            ThemeConfig activePack = planets;
            for (int p = 0; p < packs.Length; p++)
            {
                var pack = packs[p];
                if (pack.themeId == _atlasWorldFilter) activePack = pack;
                for (int i = 0; i < pack.tiers.Count; i++)
                {
                    totalCount++;
                    string key = $"{pack.themeId}:{pack.tiers[i].tierIndex}";
                    if (i <= 1 || (save != null && save.Data.discoveredTiers.Contains(key)))
                    {
                        discoveredCount++;
                        worldCounts[p]++;
                    }
                }
            }

            // Update Tabs + Progress Gauge
            for (int t = 0; t < 3; t++)
            {
                bool active = tabIds[t] == _atlasWorldFilter;
                if (_atlasTabImgs[t] != null)
                {
                    _atlasTabImgs[t].color = active ? Palette.NeonCyan : new Color(0.55f, 0.65f, 0.85f, 0.72f);
                }
                if (_atlasTabLabels[t] != null)
                {
                    _atlasTabLabels[t].text = $"{tabNames[t]} ({worldCounts[t]}/11)";
                    _atlasTabLabels[t].color = active ? Palette.AccentGold : Palette.UiTextMuted;
                }
            }

            if (_atlasProgressFill != null)
            {
                float pct = totalCount > 0 ? Mathf.Clamp01((float)discoveredCount / totalCount) : 0f;
                _atlasProgressFill.sizeDelta = new Vector2(Mathf.Lerp(24f, 880f, pct), 0f);
            }

            // Render active world's 11 tiers
            for (int i = 0; i < activePack.tiers.Count; i++)
            {
                var tier = activePack.tiers[i];
                string key = $"{activePack.themeId}:{tier.tierIndex}";
                bool unlocked = i <= 1 || (save != null && save.Data.discoveredTiers.Contains(key));
                bool selected = _atlasSelectedTier == tier.tierIndex;

                var card = UiKit.CreateGlassPanel(_atlasContent, $"Atlas_{key}",
                    new Vector2(0.5f, 0.5f), new Vector2(876f, 118f),
                    selected ? new Color(0.10f, 0.24f, 0.42f, 0.96f) : (unlocked ? new Color(0.10f, 0.16f, 0.34f, 0.92f) : new Color(0.05f, 0.08f, 0.18f, 0.85f)),
                    new Color(0.04f, 0.06f, 0.14f, 0.96f),
                    selected ? Palette.NeonCyan : (unlocked ? new Color(0.58f, 0.77f, 1f, 0.24f) : new Color(1f, 1f, 1f, 0.10f)),
                    new Color(1f, 1f, 1f, 0.16f), 22);
                card.gameObject.AddComponent<LayoutElement>().preferredHeight = 118f;

                var btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = card.GetComponent<Image>();
                int capturedIdx = tier.tierIndex;
                btn.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    _atlasSelectedTier = capturedIdx;
                    RebuildAtlas();
                });

                Sprite sp = SpriteFactory.GetTierSprite(activePack.themeId, tier);
                UiKit.CreateIconImage(card, "OrbIcon", sp, new Vector2(-366f, 0f), new Vector2(88f, 88f),
                    unlocked ? Color.white : new Color(0.14f, 0.14f, 0.20f, 0.75f));

                string title = unlocked
                    ? $"#{tier.tierIndex + 1}  {tier.displayName.ToUpperInvariant()}  (+{tier.scoreValue} PTS)"
                    : $"#{tier.tierIndex + 1}  ??? (MERGE TO DISCOVER)";
                UiKit.CreateTmp(card, "Name", title, 24f, FontStyles.Bold,
                    unlocked ? Palette.AccentGold : Palette.UiTextMuted,
                    new Vector2(40f, 30f), new Vector2(690f, 34f), TextAlignmentOptions.Left);

                string fact = unlocked ? tier.funFact : "Merge two identical orbs of the previous tier to reveal this scientific entry!";
                var factTmp = UiKit.CreateTmp(card, "Fact", fact, 19f, FontStyles.Normal,
                    unlocked ? Palette.UiTextPrimary : Palette.UiTextMuted,
                    new Vector2(40f, -18f), new Vector2(690f, 60f), TextAlignmentOptions.Left);
                factTmp.textWrappingMode = TextWrappingModes.Normal;
            }

            // Update Inspector Footer
            var selTier = activePack.GetTier(Mathf.Clamp(_atlasSelectedTier, 0, activePack.tiers.Count - 1));
            bool selUnlocked = selTier.tierIndex <= 1 || (save != null && save.Data.discoveredTiers.Contains($"{activePack.themeId}:{selTier.tierIndex}"));
            if (_atlasInspectorOrb != null)
            {
                _atlasInspectorOrb.sprite = SpriteFactory.GetTierSprite(activePack.themeId, selTier);
                _atlasInspectorOrb.color = selUnlocked ? Color.white : new Color(0.14f, 0.14f, 0.20f, 0.75f);
            }
            if (_atlasInspectorTitle != null)
                _atlasInspectorTitle.text = selUnlocked ? $"#{selTier.tierIndex + 1} {selTier.displayName.ToUpperInvariant()}" : "UNDISCOVERED TIER";
            if (_atlasInspectorFact != null)
                _atlasInspectorFact.text = selUnlocked ? selTier.funFact : $"Merge two Tier #{selTier.tierIndex} orbs inside {activePack.themeTitle} to unlock this scientific entry!";

            UnityEngine.Object.Destroy(planets);
            UnityEngine.Object.Destroy(fruits);
            UnityEngine.Object.Destroy(ocean);

            if (_atlasHeaderStats != null)
                _atlasHeaderStats.text = $"DISCOVERED: {discoveredCount} / {totalCount}  •  3 WORLDS";
        }

        private void RebuildHallOfFame()
        {
            ClearChildren(_hallContent);
            var svc = AchievementsAndLeaderboardService.Instance;
            var save = SaveService.Instance;
            if (svc == null) return;

            AddSectionBanner(_hallContent, "ACHIEVEMENTS (COIN REWARDS)", Palette.AccentGold);
            var all = svc.AllAchievements;
            for (int i = 0; i < all.Count; i++)
            {
                var a = all[i];
                bool unlocked = save != null && save.HasAchievement(a.id);
                var row = UiKit.CreateGlassPanel(_hallContent, $"Ach_{a.id}",
                    new Vector2(0.5f, 0.5f), new Vector2(876f, 102f),
                    unlocked ? new Color(0.14f, 0.13f, 0.24f, 0.95f) : new Color(0.06f, 0.09f, 0.20f, 0.88f),
                    new Color(0.04f, 0.06f, 0.14f, 0.96f),
                    unlocked ? Palette.AccentGold : new Color(0.58f, 0.77f, 1f, 0.18f),
                    new Color(1f, 1f, 1f, 0.14f), 22);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 102f;

                UiKit.CreateIconImage(row, "AchStar", SpriteFactory.GetStarSprite(), new Vector2(-378f, 0f), new Vector2(56f, 56f),
                    unlocked ? Palette.AccentGold : new Color(0.3f, 0.3f, 0.4f, 0.45f));

                UiKit.CreateTmp(row, "AchTitle", a.title.ToUpperInvariant(), 24f, FontStyles.Bold,
                    unlocked ? Palette.UiTextPrimary : Palette.UiTextMuted,
                    new Vector2(-42f, 18f), new Vector2(540f, 32f), TextAlignmentOptions.Left);
                UiKit.CreateTmp(row, "AchDesc", a.description, 19f, FontStyles.Normal, Palette.UiTextMuted,
                    new Vector2(-42f, -18f), new Vector2(540f, 28f), TextAlignmentOptions.Left);

                var pill = UiKit.CreateRoundedPanel(row, "AchBadge", new Vector2(0.5f, 0.5f),
                    new Vector2(158f, 44f), unlocked ? Palette.SuccessMint : new Color(0.24f, 0.18f, 0.08f, 0.95f), 16);
                pill.anchoredPosition = new Vector2(332f, 0f);
                UiKit.CreateTmp(pill, "AchStatus", unlocked ? "UNLOCKED" : $"+{a.rewardCoins} C",
                    20f, FontStyles.Bold, unlocked ? Palette.SpaceDeep : Palette.AccentGold,
                    Vector2.zero, new Vector2(148f, 36f));
            }

            string activeTheme = GameManager.Instance != null && GameManager.Instance.ActiveTheme != null
                ? GameManager.Instance.ActiveTheme.themeId
                : "planets";
            AddSectionBanner(_hallContent, $"LOCAL PRACTICE RANKS ({activeTheme.ToUpperInvariant()}) • OFFLINE", Palette.NeonCyan);

            var board = svc.GetLeaderboardForTheme(activeTheme);
            for (int i = 0; i < board.Count; i++)
            {
                var entry = board[i];
                var row = UiKit.CreateGlassPanel(_hallContent, $"Rank_{entry.rank}",
                    new Vector2(0.5f, 0.5f), new Vector2(876f, 84f),
                    entry.isLocalPlayer ? new Color(0.08f, 0.24f, 0.38f, 0.95f) : new Color(0.06f, 0.09f, 0.20f, 0.90f),
                    new Color(0.03f, 0.05f, 0.14f, 0.96f),
                    entry.isLocalPlayer ? Palette.NeonCyan : new Color(0.58f, 0.77f, 1f, 0.16f),
                    new Color(1f, 1f, 1f, 0.12f), 20);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 84f;

                Color medalBg = entry.rank == 1 ? Palette.AccentGold :
                    (entry.rank == 2 ? new Color(0.80f, 0.85f, 0.92f, 1f) :
                    (entry.rank == 3 ? new Color(0.92f, 0.54f, 0.24f, 1f) : new Color(0.18f, 0.24f, 0.38f, 1f)));
                var medal = UiKit.CreateRoundedPanel(row, "PosBadge", new Vector2(0.5f, 0.5f), new Vector2(64f, 50f), medalBg, 14);
                medal.anchoredPosition = new Vector2(-380f, 0f);
                UiKit.CreateTmp(medal, "Pos", $"#{entry.rank}", 23f, FontStyles.Bold,
                    entry.rank <= 3 ? Palette.SpaceDeep : Palette.UiTextMuted,
                    Vector2.zero, new Vector2(58f, 40f));

                UiKit.CreateTmp(row, "Player", entry.playerName, 25f, FontStyles.Bold,
                    entry.isLocalPlayer ? Palette.UiTextPrimary : Palette.UiTextSecondary,
                    new Vector2(-60f, 0f), new Vector2(500f, 40f), TextAlignmentOptions.Left);
                UiKit.CreateTmp(row, "Pts", $"{entry.score:N0}", 26f, FontStyles.Bold, Palette.AccentGold,
                    new Vector2(316f, 0f), new Vector2(180f, 40f), TextAlignmentOptions.Right);
            }
        }

        private static ThemeConfig BuildTempTheme(string themeId)
        {
            if (themeId == "fruits") return GameManager.CreateFruitsThemeRuntime();
            if (themeId == "ocean") return GameManager.CreateOceanThemeRuntime();
            return GameManager.CreatePlanetsThemeRuntime();
        }

        private static RectTransform CreateScrollList(RectTransform parent, string name, Vector2 pos, Vector2 size)
        {
            var scrollGo = new GameObject(name);
            scrollGo.transform.SetParent(parent, false);
            var scrollRt = scrollGo.AddComponent<RectTransform>();
            scrollRt.sizeDelta = size;
            scrollRt.anchoredPosition = pos;
            var sr = scrollGo.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;

            var viewport = UiKit.CreateEmptyRect(scrollRt, "Viewport", Vector2.zero, Vector2.one);
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = UiKit.CreateEmptyRect(viewport, "Content", new Vector2(0f, 1f), new Vector2(1f, 1f));
            content.pivot = new Vector2(0.5f, 1f);
            var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 12f;
            vlg.padding = new RectOffset(16, 16, 12, 24);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;

            var csf = content.gameObject.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.viewport = viewport;
            sr.content = content;
            return content;
        }

        private static void AddSectionBanner(RectTransform parent, string text, Color color)
        {
            var rt = UiKit.CreateEmptyRect(parent, "SectionHeader", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            rt.sizeDelta = new Vector2(876f, 48f);
            rt.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
            UiKit.CreateTmp(rt, "Label", text, 23f, FontStyles.Bold, color, Vector2.zero, new Vector2(850f, 44f));
        }

        private static void ClearChildren(RectTransform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(parent.GetChild(i).gameObject);
        }
    }
}
