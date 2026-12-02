using System;
using System.Collections.Generic;
using CosmosMerge.Audio;
using CosmosMerge.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CosmosMerge.UI
{
    /// <summary>
    /// Home Screen view matching cosmos-merge-ui-pack HomeScreen.tsx:
    /// 4 floating corner orbs, clickable World Switcher pill, two-tone COSMOS MERGE logo,
    /// 5-orb Merge to Evolve strip, Hero Play Card (Active Level Target strip + Mint 3D PLAY CTA + ENDLESS CTA),
    /// and 4-tab Glossy Bottom Dock (LEVELS, ATLAS w/ count badge, RANKS, VIP).
    /// </summary>
    public class HomeHubView
    {
        private readonly RectTransform _viewport;

        // Corner floating orbs
        private readonly List<RectTransform> _cornerOrbs = new List<RectTransform>();
        private readonly List<Vector2> _cornerBasePos = new List<Vector2>();
        private readonly List<float> _cornerPokeTimers = new List<float>();

        // World Switcher & Logo
        private readonly Image[] _worldChipImgs = new Image[3];
        private readonly TextMeshProUGUI[] _worldChipLabels = new TextMeshProUGUI[3];

        // 5-orb Merge to Evolve strip
        private RectTransform _evoRow;
        private RectTransform _evoTooltip;
        private TextMeshProUGUI _evoTooltipText;
        private float _evoTooltipHideAt = -10f;
        private int _selectedEvoTier = -1;

        // Hero Play Card refs
        private Image _targetBoxOrbImg;
        private TextMeshProUGUI _lvChipText;
        private Image _lvModeIcon;
        private TextMeshProUGUI _lvRuleText;
        private TextMeshProUGUI _cardMissionTitle;
        private TextMeshProUGUI _cardMissionDesc;
        private readonly Image[] _cardStars = new Image[3];
        private TextMeshProUGUI _cardRewardText;
        private TextMeshProUGUI _playCtaLabel;
        private RectTransform _playCtaSheen;
        private TextMeshProUGUI _endlessBestBadge;

        // Bottom Dock badges
        private TextMeshProUGUI _atlasDockBadge;
        private GameObject _vipDockBadgeGo;
        private TextMeshProUGUI _vipDockBadgeTxt;

        // Callbacks
        private readonly Action<int, string, string, Sprite> _onPlayLevel;
        private readonly Action<string, string, string, Sprite> _onPlayEndless;
        private readonly Action<RectTransform, Vector2, Color> _onSpawnRipple;
        private readonly Action _onOpenLevels;
        private readonly Action _onOpenAtlas;
        private readonly Action _onOpenRanks;
        private readonly Action _onOpenVip;
        private readonly Action<string> _onSelectWorld;

        public HomeHubView(
            RectTransform titlePanel,
            Action<int, string, string, Sprite> onPlayLevel,
            Action<string, string, string, Sprite> onPlayEndless,
            Action<RectTransform, Vector2, Color> onSpawnRipple,
            Action onOpenLevels,
            Action onOpenAtlas,
            Action onOpenRanks,
            Action onOpenVip,
            Action<string> onSelectWorld)
        {
            _onPlayLevel = onPlayLevel;
            _onPlayEndless = onPlayEndless;
            _onSpawnRipple = onSpawnRipple;
            _onOpenLevels = onOpenLevels;
            _onOpenAtlas = onOpenAtlas;
            _onOpenRanks = onOpenRanks;
            _onOpenVip = onOpenVip;
            _onSelectWorld = onSelectWorld;

            // Main Viewport inside Home (clears TopBar above and 4-tab Glossy Dock below)
            _viewport = UiKit.CreateEmptyRect(titlePanel, "HomeTabViewport", Vector2.zero, Vector2.one);
            _viewport.offsetMin = new Vector2(0f, 198f);
            _viewport.offsetMax = new Vector2(0f, -252f);

            BuildCornerFloatingOrbs(titlePanel);
            BuildHomeCenter(_viewport);
            BuildBottomDock(titlePanel);
        }

        public void SetViewportTopOffset(bool vipActive)
        {
            if (_viewport != null)
                _viewport.offsetMax = new Vector2(0f, vipActive ? -192f : -252f);
        }

        private void BuildCornerFloatingOrbs(RectTransform titlePanel)
        {
            var planets = GameManager.CreatePlanetsThemeRuntime();
            int[] tiers = { 1, 3, 5, 8 };
            Vector2[] coords =
            {
                new Vector2(-408f, 492f),
                new Vector2(408f, 480f),
                new Vector2(-430f, 344f),
                new Vector2(430f, 344f),
            };
            float[] sizes = { 104f, 108f, 64f, 72f };

            for (int i = 0; i < tiers.Length; i++)
            {
                var t = planets.GetTier(tiers[i]);
                var holder = UiKit.CreateEmptyRect(titlePanel, $"HomeCornerOrb_{t.displayName}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
                holder.sizeDelta = new Vector2(sizes[i], sizes[i]);
                holder.anchoredPosition = coords[i];

                var glow = UiKit.CreateIconImage(holder, "OrbGlow", SpriteFactory.GetSoftGlowSprite(), Vector2.zero,
                    new Vector2(sizes[i] * 1.45f, sizes[i] * 1.45f),
                    new Color(t.primaryColor.r, t.primaryColor.g, t.primaryColor.b, 0.34f));
                glow.raycastTarget = false;

                var orb = UiKit.CreateIconImage(holder, "OrbArt", SpriteFactory.GetTierSprite("planets", t),
                    Vector2.zero, new Vector2(sizes[i], sizes[i]), new Color(1f, 1f, 1f, 0.92f));
                orb.raycastTarget = true;

                var btn = holder.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.targetGraphic = orb;
                int capturedIdx = i;
                int capturedTierIdx = t.tierIndex;
                Color capturedCol = t.accentColor;
                btn.onClick.AddListener(() =>
                {
                    if (capturedIdx < _cornerPokeTimers.Count)
                        _cornerPokeTimers[capturedIdx] = Time.unscaledTime;
                    _onSpawnRipple?.Invoke(titlePanel, holder.anchoredPosition, capturedCol);
                    AudioManager.Instance?.PlayPlanetPoke(capturedTierIdx);
                });

                _cornerOrbs.Add(holder);
                _cornerBasePos.Add(coords[i]);
                _cornerPokeTimers.Add(-10f);
            }
            UnityEngine.Object.Destroy(planets);
        }

        private void BuildHomeCenter(RectTransform parent)
        {
            // 1. 3-Option World Theme Selector Bar (Universe default, Fruits, Ocean)
            var worldPill = UiKit.CreateGlassPanel(parent, "WorldSwitcherPill", new Vector2(0.5f, 0.5f), new Vector2(680f, 64f),
                new Color(0.05f, 0.12f, 0.25f, 0.88f), new Color(0.03f, 0.06f, 0.14f, 0.94f),
                Palette.GlassStrokeSubtle, Palette.GlassSpecularSubtle, 32);
            worldPill.anchoredPosition = new Vector2(0f, 558f);

            string[] themeIds = { "planets", "fruits", "ocean" };
            string[] themeNames = { "UNIVERSE", "FRUITS", "OCEAN" };
            float[] chipX = { -218f, 0f, 218f };
            for (int i = 0; i < 3; i++)
            {
                string tid = themeIds[i];
                var chip = UiKit.CreateGlassPanel(worldPill, $"ThemeChip_{tid}", new Vector2(0.5f, 0.5f),
                    new Vector2(206f, 48f),
                    new Color(0.10f, 0.16f, 0.34f, 0.85f), new Color(0.05f, 0.08f, 0.18f, 0.92f),
                    Palette.GlassStrokeSubtle, Palette.GlassSpecularSubtle, 24);
                chip.anchoredPosition = new Vector2(chipX[i], 0f);
                _worldChipImgs[i] = chip.GetComponent<Image>();
                _worldChipLabels[i] = UiKit.CreateTmp(chip, "Lbl", themeNames[i], 23f, FontStyles.Bold, Palette.UiTextPrimary,
                    Vector2.zero, new Vector2(194f, 40f));

                var cBtn = chip.gameObject.AddComponent<Button>();
                cBtn.targetGraphic = _worldChipImgs[i];
                UiKit.AttachSpringPress(chip.gameObject, 0.94f);
                cBtn.onClick.AddListener(() => { AudioManager.Instance?.PlayUiClick(); _onSelectWorld?.Invoke(tid); });
            }

            // 2. Two-Tone COSMOS / MERGE Game Title Crest (matching HomeScreen.tsx)
            var cosmosShadow = UiKit.CreateTmp(parent, "CosmosShadow", "COSMOS", 112f, FontStyles.Bold, new Color(0.04f, 0.24f, 0.42f, 0.90f),
                new Vector2(0f, 444f), new Vector2(900f, 120f));
            cosmosShadow.raycastTarget = false;
            UiKit.CreateTmp(parent, "HomeTitleCosmos", "COSMOS", 112f, FontStyles.Bold, Palette.IceBlue,
                new Vector2(0f, 452f), new Vector2(900f, 120f));

            var mergeShadow = UiKit.CreateTmp(parent, "MergeShadow", "MERGE", 84f, FontStyles.Bold, new Color(0.45f, 0.18f, 0.04f, 0.92f),
                new Vector2(0f, 352f), new Vector2(760f, 92f));
            mergeShadow.raycastTarget = false;
            UiKit.CreateTmp(parent, "HomeTitleMerge", "MERGE", 84f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 359f), new Vector2(760f, 92f));

            // 3. Visual "Merge to Evolve" 5-Orb Strip (enlarged with readable 22pt tier captions)
            var evoContainer = UiKit.CreateEmptyRect(parent, "HomeEvoSection", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            evoContainer.sizeDelta = new Vector2(960f, 176f);
            evoContainer.anchoredPosition = new Vector2(0f, 198f);

            var evoGlass = UiKit.CreateGlassPanel(evoContainer, "EvoGlassCapsule", new Vector2(0.5f, 0.5f), new Vector2(954f, 166f),
                new Color(0.05f, 0.08f, 0.18f, 0.80f), new Color(0.03f, 0.05f, 0.13f, 0.90f),
                Palette.GlassStrokeSubtle, Palette.GlassSpecularSubtle, 32, withShadow: true, shadowAlpha: 0.38f);

            var evoHeader = UiKit.CreateTmp(evoGlass, "EvoHeaderLbl", Loc.Get("home.evolve_header"), 22f, FontStyles.Bold, Palette.UiTextSecondary,
                new Vector2(0f, 60f), new Vector2(460f, 28f));
            evoHeader.characterSpacing = 2.5f;

            _evoRow = UiKit.CreateEmptyRect(evoGlass, "HomeEvoRow", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _evoRow.sizeDelta = new Vector2(920f, 134f);
            _evoRow.anchoredPosition = new Vector2(0f, -12f);

            _evoTooltip = UiKit.CreateGlassPanel(evoContainer, "HomeEvoTooltip", new Vector2(0.5f, 1f), new Vector2(540f, 52f),
                new Color(0.06f, 0.10f, 0.22f, 0.96f), new Color(0.03f, 0.05f, 0.13f, 0.99f),
                Palette.GlassStrokeFocus, Palette.GlassSpecularSubtle, 24);
            _evoTooltip.anchoredPosition = new Vector2(0f, 44f);
            _evoTooltipText = UiKit.CreateTmp(_evoTooltip, "TooltipTxt", "Mars  •  Tier 4  •  +16 pts", 24f, FontStyles.Bold, Palette.IceBlue,
                Vector2.zero, new Vector2(510f, 40f));
            _evoTooltip.gameObject.SetActive(false);

            // 4. HERO PLAY CARD (calm neutral chrome + Cyan focus on target + Mint primary CTA)
            var heroCard = UiKit.CreateGlassPanel(parent, "HeroPlayGlassCard", new Vector2(0.5f, 0.5f), new Vector2(960f, 536f),
                new Color(0.08f, 0.12f, 0.26f, 0.88f), new Color(0.035f, 0.055f, 0.145f, 0.94f),
                Palette.GlassStrokeSubtle, Palette.GlassSpecularSubtle, 40, withShadow: true, shadowAlpha: 0.48f);
            heroCard.anchoredPosition = new Vector2(0f, -196f);

            // Active Level Target Strip inside Hero Card
            var tgtStrip = UiKit.CreateGlassPanel(heroCard, "ActiveLevelTargetStrip", new Vector2(0.5f, 0.5f), new Vector2(884f, 148f),
                new Color(0.04f, 0.07f, 0.16f, 0.84f), new Color(0.025f, 0.04f, 0.10f, 0.92f),
                Palette.GlassStrokeSubtle, Palette.GlassSpecularSubtle, 28);
            tgtStrip.anchoredPosition = new Vector2(0f, 156f);

            var targetBox = UiKit.CreateGlassPanel(tgtStrip, "TargetOrbBox", new Vector2(0.5f, 0.5f), new Vector2(114f, 114f),
                new Color(0.06f, 0.24f, 0.36f, 0.82f), new Color(0.09f, 0.14f, 0.28f, 0.90f),
                Palette.GlassStrokeFocus, Palette.GlassSpecularSubtle, 28);
            targetBox.anchoredPosition = new Vector2(-362f, 0f);
            _targetBoxOrbImg = UiKit.CreateIconImage(targetBox, "TargetOrb", null, Vector2.zero, new Vector2(94f, 94f));

            // LV X Pill + Rule indicator
            var lvChip = UiKit.CreateRoundedPanel(tgtStrip, "LvChip", new Vector2(0.5f, 0.5f), new Vector2(118f, 38f),
                new Color(0.22f, 0.74f, 0.97f, 0.20f), 18);
            lvChip.anchoredPosition = new Vector2(-224f, 38f);
            _lvChipText = UiKit.CreateTmp(lvChip, "LvTxt", "LV 1", 23f, FontStyles.Bold, Palette.IceBlue, Vector2.zero, new Vector2(108f, 32f));

            _lvModeIcon = UiKit.CreateIconImage(tgtStrip, "ModeIco", SpriteFactory.GetDropOrbIcon(),
                new Vector2(-140f, 38f), new Vector2(28f, 28f), Palette.IceBlue);
            _lvRuleText = UiKit.CreateTmp(tgtStrip, "RuleTxt", "∞", 24f, FontStyles.Bold, Palette.UiTextSecondary,
                new Vector2(-76f, 38f), new Vector2(96f, 34f), TextAlignmentOptions.Left);

            _cardMissionTitle = UiKit.CreateTmp(tgtStrip, "MissionTitle", "FIRST ORBIT", 36f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(-36f, -1f), new Vector2(500f, 44f), TextAlignmentOptions.Left);
            _cardMissionDesc = UiKit.CreateTmp(tgtStrip, "MissionDesc", "Forge Mars x1", 25f, FontStyles.Normal, Palette.UiTextSecondary,
                new Vector2(-36f, -40f), new Vector2(500f, 36f), TextAlignmentOptions.Left);
            _cardMissionDesc.textWrappingMode = TextWrappingModes.NoWrap;
            _cardMissionDesc.overflowMode = TextOverflowModes.Ellipsis;

            // Right: 3 Stars + Coin Reward Pill
            Sprite starSp = SpriteFactory.GetStarSprite();
            for (int s = 0; s < 3; s++)
            {
                _cardStars[s] = UiKit.CreateIconImage(tgtStrip, $"CardStar_{s}", starSp,
                    new Vector2(304f + s * 38f, 26f), new Vector2(34f, 34f), Palette.AccentGold);
            }

            var coinChip = UiKit.CreateRoundedPanel(tgtStrip, "CardCoinChip", new Vector2(0.5f, 0.5f), new Vector2(142f, 44f),
                new Color(0.98f, 0.75f, 0.14f, 0.18f), 20);
            coinChip.anchoredPosition = new Vector2(340f, -24f);
            UiKit.CreateIconImage(coinChip, "CoinIco", SpriteFactory.GetCoinIcon(), new Vector2(-42f, 0f), new Vector2(30f, 30f));
            _cardRewardText = UiKit.CreateTmp(coinChip, "RewardTxt", "+50", 23f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(16f, 0f), new Vector2(86f, 34f), TextAlignmentOptions.Left);

            // Primary Mint 3D CTA: PLAY LEVEL X
            var playBtn = UiKit.CreateTactile3DButton(
                heroCard, "PlayButton", "PLAY LEVEL 1",
                topCol: Palette.MintTop, botCol: Palette.MintBot,
                lipCol: Palette.MintLip, borderCol: new Color(0.45f, 1f, 0.82f, 0.70f),
                textCol: Palette.SpaceDeep,
                pos: new Vector2(0f, -18f), size: new Vector2(884f, 134f),
                onClick: OnPlayAdventureClicked, fontSize: 42f, withSheen: true,
                onSheenCreated: rt => _playCtaSheen = rt);
            _playCtaLabel = playBtn.GetComponentInChildren<TextMeshProUGUI>();
            UiKit.CreateIconImage(playBtn.GetComponent<RectTransform>(), "PlayIco", SpriteFactory.GetPlayArrowIcon(),
                new Vector2(-248f, 0f), new Vector2(56f, 56f), Palette.SpaceDeep);

            // Secondary Glass CTA: ENDLESS MODE + BEST badge
            var endlessBtn = UiKit.CreateTactile3DButton(
                heroCard, "EndlessModeBtn", "",
                topCol: new Color(0.14f, 0.21f, 0.39f, 0.92f), botCol: new Color(0.06f, 0.10f, 0.22f, 0.96f),
                lipCol: new Color(0.03f, 0.05f, 0.12f, 0.98f), borderCol: new Color(0.49f, 0.70f, 1.0f, 0.30f),
                textCol: Palette.UiTextPrimary,
                pos: new Vector2(0f, -172f), size: new Vector2(884f, 104f),
                onClick: OnPlayEndlessClicked, fontSize: 32f, withSheen: false);
            var endFace = endlessBtn.GetComponent<RectTransform>();
            UiKit.CreateIconImage(endFace, "InfIco", SpriteFactory.GetInfinityIcon(),
                new Vector2(-374f, 0f), new Vector2(60f, 60f), Palette.NeonCyan);
            UiKit.CreateTmp(endFace, "EndlessTxt", "ENDLESS MODE", 32f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(-128f, 0f), new Vector2(390f, 48f), TextAlignmentOptions.Left);
            var bestPill = UiKit.CreateRoundedPanel(endFace, "BestPill", new Vector2(0.5f, 0.5f), new Vector2(264f, 54f),
                new Color(1f, 1f, 1f, 0.10f), 26);
            bestPill.anchoredPosition = new Vector2(284f, 0f);
            _endlessBestBadge = UiKit.CreateTmp(bestPill, "BestBadgeTxt", "BEST 0", 24f, FontStyles.Bold, Palette.IceBlue,
                Vector2.zero, new Vector2(246f, 40f));
        }

        private void BuildBottomDock(RectTransform titlePanel)
        {
            var dock = UiKit.CreateGlassPanel(titlePanel, "FloatingBottomNavDock", new Vector2(0.5f, 0f), new Vector2(1004f, 152f),
                new Color(0.08f, 0.13f, 0.28f, 0.90f), new Color(0.03f, 0.05f, 0.14f, 0.96f),
                Palette.GlassStrokeSubtle, Palette.GlassSpecularSubtle, 46, withShadow: true, shadowAlpha: 0.48f);
            dock.anchoredPosition = new Vector2(0f, 28f);

            // Unified neutral glass surface & border for navigation tabs; Gold reserved for VIP
            Color navTop = new Color(0.10f, 0.16f, 0.32f, 0.84f);
            Color navBot = new Color(0.05f, 0.08f, 0.19f, 0.92f);
            Color vipTop = new Color(0.20f, 0.11f, 0.32f, 0.88f);
            Color vipBot = new Color(0.10f, 0.05f, 0.19f, 0.94f);
            Color vipStroke = new Color(0.98f, 0.75f, 0.14f, 0.34f);

            var tabs = new (string goName, string label, Sprite icon, Color topCol, Color botCol, Color border, Color iconTint, Action onClick)[]
            {
                ("OpenMapBtn", Loc.Get("home.nav_levels"), SpriteFactory.GetMapIcon(), navTop, navBot, Palette.GlassStrokeSubtle, Palette.IceBlue, () => _onOpenLevels?.Invoke()),
                ("OpenAtlasBtn", Loc.Get("home.nav_atlas"), SpriteFactory.GetTelescopeIcon(), navTop, navBot, Palette.GlassStrokeSubtle, Palette.IceBlue, () => _onOpenAtlas?.Invoke()),
                ("OpenRanksBtn", Loc.Get("home.nav_ranks"), SpriteFactory.GetTrophyIcon(), navTop, navBot, Palette.GlassStrokeSubtle, Palette.IceBlue, () => _onOpenRanks?.Invoke()),
                ("OpenVipMainBtn", Loc.Get("home.nav_vip"), SpriteFactory.GetCrownIcon(), vipTop, vipBot, vipStroke, Palette.AccentGold, () => _onOpenVip?.Invoke()),
            };

            float[] xs = { -366f, -122f, 122f, 366f };
            for (int i = 0; i < tabs.Length; i++)
            {
                var td = tabs[i];
                var tile = UiKit.CreateGlassPanel(dock, td.goName, new Vector2(0.5f, 0.5f), new Vector2(228f, 122f),
                    td.topCol, td.botCol, td.border, Palette.GlassSpecularSubtle, 32);
                tile.anchoredPosition = new Vector2(xs[i], 0f);

                UiKit.CreateIconImage(tile, "Icon", td.icon, new Vector2(0f, 18f), new Vector2(60f, 60f), td.iconTint);
                UiKit.CreateTmp(tile, "Label", td.label, 24f, FontStyles.Bold, Palette.UiTextPrimary,
                    new Vector2(0f, -35f), new Vector2(204f, 34f));

                if (td.goName == "OpenAtlasBtn")
                {
                    var badge = UiKit.CreateRoundedPanel(tile, "AtlasBadge", new Vector2(0.5f, 0.5f), new Vector2(102f, 32f),
                        Palette.NeonCyan, 16);
                    badge.anchoredPosition = new Vector2(62f, 44f);
                    _atlasDockBadge = UiKit.CreateTmp(badge, "Txt", "2/33", 22f, FontStyles.Bold, Palette.SpaceDeep,
                        Vector2.zero, new Vector2(96f, 28f));
                }
                else if (td.goName == "OpenVipMainBtn")
                {
                    var badge = UiKit.CreateRoundedPanel(tile, "VipBadge", new Vector2(0.5f, 0.5f), new Vector2(74f, 32f),
                        Palette.SuccessMint, 16);
                    badge.anchoredPosition = new Vector2(68f, 44f);
                    _vipDockBadgeTxt = UiKit.CreateTmp(badge, "Txt", "ON", 22f, FontStyles.Bold, Palette.SpaceDeep,
                        Vector2.zero, new Vector2(66f, 28f));
                    _vipDockBadgeGo = badge.gameObject;
                    _vipDockBadgeGo.SetActive(false);
                }

                var btn = tile.gameObject.AddComponent<Button>();
                btn.targetGraphic = tile.GetComponent<Image>();
                UiKit.AttachSpringPress(tile.gameObject, 0.93f);
                var captured = td.onClick;
                btn.onClick.AddListener(() => { AudioManager.Instance?.PlayUiClick(); captured?.Invoke(); });
            }
        }

        public void RefreshAll()
        {
            var gm = GameManager.Instance;
            var save = SaveService.Instance;
            if (gm == null || gm.ActiveTheme == null) return;

            var theme = gm.ActiveTheme;
            string[] chipIds = { "planets", "fruits", "ocean" };
            Color[] chipColors = { Palette.NeonCyan, Palette.MintBot, Palette.CyanBot };
            for (int c = 0; c < 3; c++)
            {
                bool active = theme.themeId == chipIds[c];
                if (_worldChipImgs[c] != null)
                    _worldChipImgs[c].color = active ? chipColors[c] : new Color(0.28f, 0.35f, 0.52f, 0.36f);
                if (_worldChipLabels[c] != null)
                    _worldChipLabels[c].color = active ? Color.white : Palette.UiTextMuted;
            }

            int highestLvl = save != null ? save.Data.highestUnlockedLevel : 1;
            int idx = gm.CampaignLevels.Count > 0 ? Mathf.Clamp(highestLvl - 1, 0, gm.CampaignLevels.Count - 1) : 0;
            LevelConfig lvl = gm.CampaignLevels.Count > 0 ? gm.CampaignLevels[idx] : null;

            int heroTierIdx = lvl != null ? lvl.targetTierIndex : Mathf.Min(5, theme.MaxTierIndex);
            var heroTier = theme.GetTier(heroTierIdx);
            Sprite heroSp = lvl != null && lvl.objectiveKind == ObjectiveKind.MeltCryoIce
                ? SpriteFactory.GetIceCrystalIcon()
                : SpriteFactory.GetTierSprite(theme.themeId, heroTier);

            if (_targetBoxOrbImg != null)
            {
                _targetBoxOrbImg.sprite = heroSp;
                _targetBoxOrbImg.color = lvl != null && lvl.objectiveKind == ObjectiveKind.MeltCryoIce ? Palette.IceBlue : Color.white;
            }

            if (lvl != null)
            {
                if (_lvChipText != null) _lvChipText.text = $"LV {lvl.levelNumber}";
                if (_lvModeIcon != null)
                    _lvModeIcon.sprite = lvl.playStyle == LevelPlayStyle.TimerRush ? SpriteFactory.GetClockIcon() : SpriteFactory.GetDropOrbIcon();
                if (_lvRuleText != null)
                {
                    _lvRuleText.text = lvl.playStyle == LevelPlayStyle.TimerRush
                        ? $"{Mathf.CeilToInt(lvl.timeLimitSeconds)}s"
                        : (lvl.maxDrops > 0 ? $"{lvl.maxDrops}" : "∞");
                }
                if (_cardMissionTitle != null) _cardMissionTitle.text = lvl.levelTitle.ToUpperInvariant();
                if (_cardMissionDesc != null)
                {
                    string summary = lvl.objectiveSummary ?? "";
                    summary = summary.Replace(" Before Time Runs Out!", "").Replace(" Before Drops Run Out!", "");
                    _cardMissionDesc.text = summary;
                }
                if (_cardRewardText != null) _cardRewardText.text = $"+{lvl.coinReward}";
                if (_playCtaLabel != null) _playCtaLabel.text = $"PLAY LEVEL {lvl.levelNumber}";

                int earnedStars = save != null ? save.GetLevelStars(lvl.levelNumber) : 0;
                for (int s = 0; s < 3; s++)
                {
                    if (_cardStars[s] != null)
                        _cardStars[s].color = s < earnedStars ? Palette.AccentGold : new Color(0.35f, 0.42f, 0.56f, 0.35f);
                }
            }

            if (_endlessBestBadge != null)
            {
                int best = save != null ? save.GetBestScore(theme.themeId) : gm.BestScore;
                _endlessBestBadge.text = $"BEST {best:N0}";
            }

            if (_atlasDockBadge != null && save != null)
                _atlasDockBadge.text = $"{save.Data.discoveredTiers.Count}/33";
            if (_vipDockBadgeGo != null && save != null)
                _vipDockBadgeGo.SetActive(save.IsVipActiveNow());

            _selectedEvoTier = heroTierIdx;
            RebuildHomeEvoRow(theme);
        }

        private void RebuildHomeEvoRow(ThemeConfig theme)
        {
            if (_evoRow == null || theme == null) return;
            for (int i = _evoRow.childCount - 1; i >= 0; i--)
            {
                var ch = _evoRow.GetChild(i);
                ch.gameObject.SetActive(false);
                ch.SetParent(null, false);
                UnityEngine.Object.Destroy(ch.gameObject);
            }

            // 5 iconic progression orbs with crisp names beneath each orb (0, 1, 3, 8, 10)
            int[] pick = { 0, 1, 3, 8, 10 };
            float[] orbSizes = { 62f, 70f, 78f, 88f, 96f };
            const float step = 188f;
            for (int i = 0; i < pick.Length; i++)
            {
                int tIdx = Mathf.Clamp(pick[i], 0, theme.MaxTierIndex);
                var t = theme.GetTier(tIdx);
                bool highlighted = tIdx == _selectedEvoTier;
                float x = (i - 2) * step;

                var slot = UiKit.CreateRoundedPanel(_evoRow, $"EvoPill_{tIdx}", new Vector2(0.5f, 0.5f),
                    new Vector2(142f, 126f),
                    highlighted ? new Color(0.22f, 0.74f, 0.97f, 0.22f) : Color.clear, 24);
                slot.anchoredPosition = new Vector2(x, 0f);

                var img = UiKit.CreateIconImage(slot, "Orb", SpriteFactory.GetTierSprite(theme.themeId, t),
                    new Vector2(0f, 14f), new Vector2(orbSizes[i], orbSizes[i]));
                img.color = Color.white;

                var lbl = UiKit.CreateTmp(slot, "TierName", t.displayName, 22f, FontStyles.Bold,
                    highlighted ? Palette.IceBlue : Palette.UiTextSecondary,
                    new Vector2(0f, -47f), new Vector2(140f, 30f));
                lbl.textWrappingMode = TextWrappingModes.NoWrap;
                lbl.overflowMode = TextOverflowModes.Ellipsis;

                var btn = slot.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                UiKit.AttachSpringPress(slot.gameObject, 0.92f);
                var capturedTier = t;
                btn.onClick.AddListener(() => ShowEvoTooltip(capturedTier));

                if (i < pick.Length - 1)
                {
                    UiKit.CreateTmp(_evoRow, $"Sep_{i}", ">", 30f, FontStyles.Bold, Palette.IceBlue,
                        new Vector2(x + step * 0.5f, 10f), new Vector2(30f, 44f));
                }
            }
        }

        private void ShowEvoTooltip(MergeTierData tier)
        {
            if (tier == null) return;
            AudioManager.Instance?.PlayPlanetPoke(tier.tierIndex);
            _selectedEvoTier = tier.tierIndex;
            if (GameManager.Instance != null && GameManager.Instance.ActiveTheme != null)
                RebuildHomeEvoRow(GameManager.Instance.ActiveTheme);

            if (_evoTooltip != null && _evoTooltipText != null)
            {
                _evoTooltipText.text = $"{tier.displayName}  •  Tier {tier.tierIndex + 1}  •  +{tier.scoreValue:N0} pts";
                _evoTooltip.gameObject.SetActive(true);
                _evoTooltipHideAt = Time.unscaledTime + 2.6f;
            }
        }

        public void UpdateAnimations(float t)
        {
            bool reducedMotion = SaveService.Instance != null && SaveService.Instance.Data.reducedMotion;
            for (int i = 0; i < _cornerOrbs.Count; i++)
            {
                var rt = _cornerOrbs[i];
                if (rt == null) continue;
                Vector2 b = _cornerBasePos[i];
                rt.anchoredPosition = reducedMotion
                    ? b
                    : b + new Vector2(Mathf.Sin(t * 0.75f + i * 1.4f) * 14f, Mathf.Cos(t * 0.95f + i) * 18f);

                float age = t - _cornerPokeTimers[i];
                if (!reducedMotion && age >= 0f && age < 0.42f)
                {
                    float p = age / 0.42f;
                    float bounce = 1f + Mathf.Sin(p * Mathf.PI) * 0.34f;
                    rt.localScale = new Vector3(bounce, bounce, 1f);
                    rt.localRotation = Quaternion.Euler(0f, 0f, p * 360f);
                }
                else
                {
                    rt.localScale = Vector3.one;
                    rt.localRotation = reducedMotion ? Quaternion.identity : Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.5f + i) * 7f);
                }
            }

            // Diagonal sheen sweep across primary 3D Play button every 4.2s
            if (_playCtaSheen != null)
            {
                if (reducedMotion)
                {
                    _playCtaSheen.gameObject.SetActive(false);
                }
                else
                {
                    float cycle = Mathf.Repeat(t, 4.2f);
                    if (cycle < 1.35f)
                    {
                        float u = cycle / 1.35f;
                        float x = Mathf.Lerp(-520f, 520f, u);
                        _playCtaSheen.anchoredPosition = new Vector2(x, 0f);
                        _playCtaSheen.gameObject.SetActive(true);
                    }
                    else
                    {
                        _playCtaSheen.gameObject.SetActive(false);
                    }
                }
            }

            if (_evoTooltip != null && _evoTooltip.gameObject.activeSelf && t >= _evoTooltipHideAt)
                _evoTooltip.gameObject.SetActive(false);
        }

        private void OnPlayAdventureClicked()
        {
            AudioManager.Instance?.PlayUiClick();
            var gm = GameManager.Instance;
            var save = SaveService.Instance;
            int lvlNum = save != null ? save.Data.highestUnlockedLevel : 1;
            var lvl = gm != null && gm.CampaignLevels.Count > 0
                ? gm.CampaignLevels[Mathf.Clamp(lvlNum - 1, 0, gm.CampaignLevels.Count - 1)]
                : null;
            string title = lvl != null ? $"LEVEL {lvl.levelNumber}: {lvl.levelTitle.ToUpperInvariant()}" : $"LEVEL {lvlNum}";
            string sub = lvl != null ? lvl.objectiveSummary : "";
            _onPlayLevel?.Invoke(lvlNum, title, sub, _targetBoxOrbImg != null ? _targetBoxOrbImg.sprite : null);
        }

        private void OnPlayEndlessClicked()
        {
            AudioManager.Instance?.PlayUiClick();
            var gm = GameManager.Instance;
            var theme = gm != null ? gm.ActiveTheme : null;
            Sprite sp = theme != null ? SpriteFactory.GetTierSprite(theme.themeId, theme.GetTier(theme.MaxTierIndex)) : null;
            int best = SaveService.Instance != null && theme != null ? SaveService.Instance.GetBestScore(theme.themeId) : 0;
            _onPlayEndless?.Invoke(theme != null ? theme.themeId : "planets", "ENDLESS MODE",
                $"Reach the top tier & beat {best:N0}!", sp);
        }
    }
}
