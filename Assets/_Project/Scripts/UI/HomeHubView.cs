using System;
using System.Collections.Generic;
using CosmosMerge.Audio;
using CosmosMerge.Core;
using CosmosMerge.Monetization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CosmosMerge.UI
{
    /// <summary>
    /// Modular 5-tab Home Hub UI matching the AAA glassmorphic Cosmos Merge prototype:
    /// Tab 1 (Play/Orbital Showcase), Tab 2 (Star Map 30 Levels), Tab 3 (Cosmic Atlas 2-Col Grid),
    /// Tab 4 (Ranks & Trophies), Tab 5 (VIP Explorer Pass), anchored above the Floating Glass Dock.
    /// </summary>
    public class HomeHubView
    {
        public string ActiveTabId { get; private set; } = "play";

        private readonly RectTransform _viewport;
        private readonly Dictionary<string, RectTransform> _tabPanels = new Dictionary<string, RectTransform>();
        private readonly Dictionary<string, CanvasGroup> _tabGroups = new Dictionary<string, CanvasGroup>();
        private readonly Dictionary<string, Image> _navHighlights = new Dictionary<string, Image>();
        private readonly Dictionary<string, Image> _navIcons = new Dictionary<string, Image>();
        private readonly Dictionary<string, TextMeshProUGUI> _navLabels = new Dictionary<string, TextMeshProUGUI>();
        private readonly Dictionary<string, RectTransform> _navPills = new Dictionary<string, RectTransform>();
        private float _tabAnimAlpha = 1f;
        private float _tabAnimY = 0f;
        private float _tabAnimScale = 1f;

        // Play Tab refs
        private RectTransform _heroOrbitWrap;
        private Image _heroPlanetImg;
        private Image _heroGlowImg;
        private RectTransform _innerOrbitRing;
        private RectTransform _outerOrbitRing;
        private TextMeshProUGUI _heroTargetBadge;
        private RectTransform _evoRow;
        private RectTransform _evoTooltip;
        private TextMeshProUGUI _evoTooltipText;
        private float _evoTooltipHideAt = -10f;
        private int _selectedEvoTier = -1;

        private TextMeshProUGUI _cardLevelCounter;
        private RectTransform _cardProgressFill;
        private TextMeshProUGUI _cardMissionTitle;
        private Image _cardMissionTargetIcon;
        private TextMeshProUGUI _cardMissionDesc;
        private TextMeshProUGUI _playCtaLabel;
        private TextMeshProUGUI _endlessBestBadge;
        private RectTransform _playCtaSheen;

        private readonly List<RectTransform> _ambientOrbs = new List<RectTransform>();
        private readonly List<Vector2> _ambientBasePos = new List<Vector2>();
        private readonly List<float> _ambientPokeTimers = new List<float>();

        // Secondary Tab dynamic containers
        private RectTransform _levelsContent;
        private TextMeshProUGUI _levelsStarSummary;
        private RectTransform _atlasGridContent;
        private TextMeshProUGUI _atlasDiscoveredBadge;
        private RectTransform _ranksContent;
        private Image _rankFilterGlobalBg;
        private Image _rankFilterTrophiesBg;
        private TextMeshProUGUI _rankFilterGlobalTxt;
        private TextMeshProUGUI _rankFilterTrophiesTxt;
        private bool _showTrophiesSubtab;

        private TextMeshProUGUI _vipTabStatus;
        private TextMeshProUGUI _vipTabBtnLabel;

        // Callbacks into GameShellUI
        private readonly Action<int, string, string, Sprite> _onPlayLevel;
        private readonly Action<string, string, string, Sprite> _onPlayEndless;
        private readonly Action<RectTransform, Vector2, Color> _onSpawnRipple;
        private readonly Action<Action<bool, string>> _onPurchaseVip;
        private readonly Action<Action<bool, string>> _onRestoreVip;

        public HomeHubView(
            RectTransform titlePanel,
            Action<int, string, string, Sprite> onPlayLevel,
            Action<string, string, string, Sprite> onPlayEndless,
            Action<RectTransform, Vector2, Color> onSpawnRipple,
            Action<Action<bool, string>> onPurchaseVip,
            Action<Action<bool, string>> onRestoreVip)
        {
            _onPlayLevel = onPlayLevel;
            _onPlayEndless = onPlayEndless;
            _onSpawnRipple = onSpawnRipple;
            _onPurchaseVip = onPurchaseVip;
            _onRestoreVip = onRestoreVip;

            // Main Viewport inside Home (top clears TopBanner+TopBar, bottom clears Floating Glass Dock)
            _viewport = UiKit.CreateEmptyRect(titlePanel, "HomeTabViewport", Vector2.zero, Vector2.one);
            _viewport.offsetMin = new Vector2(0f, 184f);
            _viewport.offsetMax = new Vector2(0f, -264f);

            BuildPlayTab(_viewport);
            BuildLevelsTab(_viewport);
            BuildAtlasTab(_viewport);
            BuildRanksTab(_viewport);
            BuildVipTab(_viewport);
            BuildBottomFloatingDock(titlePanel);

            SwitchTab("play", silent: true);
        }

        public void SetViewportTopOffset(bool vipActive)
        {
            if (_viewport != null)
                _viewport.offsetMax = new Vector2(0f, vipActive ? -204f : -264f);
        }

        public void SwitchTab(string tabId, bool silent = false)
        {
            if (string.IsNullOrEmpty(tabId) || !_tabPanels.ContainsKey(tabId))
                tabId = "play";

            ActiveTabId = tabId;
            if (!silent) AudioManager.Instance?.PlayUiClick();

            foreach (var kv in _tabPanels)
            {
                bool isTarget = kv.Key == tabId;
                kv.Value.gameObject.SetActive(isTarget);
                if (isTarget)
                {
                    if (!_tabGroups.TryGetValue(kv.Key, out var cg) || cg == null)
                    {
                        cg = kv.Value.GetComponent<CanvasGroup>();
                        if (cg == null) cg = kv.Value.gameObject.AddComponent<CanvasGroup>();
                        _tabGroups[kv.Key] = cg;
                    }
                    if (silent)
                    {
                        _tabAnimAlpha = 1f;
                        _tabAnimY = 0f;
                        _tabAnimScale = 1f;
                        cg.alpha = 1f;
                        kv.Value.anchoredPosition = Vector2.zero;
                        kv.Value.localScale = Vector3.one;
                    }
                    else
                    {
                        _tabAnimAlpha = 0.80f;
                        _tabAnimY = -26f;
                        _tabAnimScale = 0.965f;
                        cg.alpha = _tabAnimAlpha;
                        kv.Value.anchoredPosition = new Vector2(0f, _tabAnimY);
                        kv.Value.localScale = new Vector3(_tabAnimScale, _tabAnimScale, 1f);
                    }
                }
            }

            foreach (var kv in _navHighlights)
            {
                bool active = kv.Key == tabId;
                bool isVip = kv.Key == "vip";
                Color pillCol = !active
                    ? new Color(0f, 0f, 0f, 0f)
                    : (isVip ? new Color(0.98f, 0.75f, 0.14f, 0.24f) : new Color(0.22f, 0.74f, 0.97f, 0.22f));
                kv.Value.color = pillCol;

                if (_navIcons.TryGetValue(kv.Key, out var ico))
                    ico.color = active ? (isVip ? Palette.FeverGold : Palette.NeonCyan) : (isVip ? Palette.AccentGold : Palette.UiTextMuted);
                if (_navLabels.TryGetValue(kv.Key, out var lbl))
                    lbl.color = active ? (isVip ? Palette.FeverGold : Palette.NeonCyan) : (isVip ? Palette.AccentGold : Palette.UiTextMuted);
                if (_navPills.TryGetValue(kv.Key, out var nrt) && nrt != null)
                    nrt.localScale = active && !silent ? new Vector3(1.06f, 1.06f, 1f) : Vector3.one;
            }

            if (tabId == "levels") RebuildLevelsTab();
            else if (tabId == "atlas") RebuildAtlasTab();
            else if (tabId == "ranks") RebuildRanksTab();
            else if (tabId == "vip") RefreshVipTabLabels();
        }

        public void RefreshAll()
        {
            RefreshPlayTab();
            if (ActiveTabId == "levels") RebuildLevelsTab();
            else if (ActiveTabId == "atlas") RebuildAtlasTab();
            else if (ActiveTabId == "ranks") RebuildRanksTab();
            RefreshVipTabLabels();
        }

        public void UpdateAnimations(float t)
        {
            float expBlend = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
            if (_tabPanels.TryGetValue(ActiveTabId, out var activeRt) && activeRt != null)
            {
                if (Mathf.Abs(_tabAnimY) > 0.05f || Mathf.Abs(_tabAnimScale - 1f) > 0.001f || _tabAnimAlpha < 0.999f)
                {
                    _tabAnimAlpha = Mathf.Lerp(_tabAnimAlpha, 1f, expBlend);
                    _tabAnimY = Mathf.Lerp(_tabAnimY, 0f, expBlend);
                    _tabAnimScale = Mathf.Lerp(_tabAnimScale, 1f, expBlend);
                    if (_tabGroups.TryGetValue(ActiveTabId, out var cg) && cg != null)
                        cg.alpha = _tabAnimAlpha;
                    activeRt.anchoredPosition = new Vector2(0f, _tabAnimY);
                    activeRt.localScale = new Vector3(_tabAnimScale, _tabAnimScale, 1f);
                }
            }

            foreach (var kv in _navPills)
            {
                if (kv.Value == null) continue;
                float targetScale = kv.Key == ActiveTabId ? 1.03f : 1f;
                float s = Mathf.Lerp(kv.Value.localScale.x, targetScale, expBlend);
                kv.Value.localScale = new Vector3(s, s, 1f);
            }

            if (_innerOrbitRing != null)
            {
                float ringScale = 1f + 0.035f * Mathf.Sin(t * 1.9f);
                _innerOrbitRing.localScale = new Vector3(ringScale, ringScale, 1f);
                _innerOrbitRing.localRotation = Quaternion.Euler(0f, 0f, t * 8f);
            }
            if (_outerOrbitRing != null)
                _outerOrbitRing.localRotation = Quaternion.Euler(0f, 0f, -t * 5f);

            if (_heroOrbitWrap != null)
                _heroOrbitWrap.anchoredPosition = new Vector2(0f, 16f + Mathf.Sin(t * 1.35f) * 14f);

            for (int i = 0; i < _ambientOrbs.Count; i++)
            {
                var rt = _ambientOrbs[i];
                if (rt == null) continue;
                Vector2 b = _ambientBasePos[i];
                rt.anchoredPosition = b + new Vector2(Mathf.Sin(t * 0.75f + i * 1.4f) * 14f, Mathf.Cos(t * 0.95f + i) * 18f);

                float age = t - _ambientPokeTimers[i];
                if (age >= 0f && age < 0.42f)
                {
                    float p = age / 0.42f;
                    float bounce = 1f + Mathf.Sin(p * Mathf.PI) * 0.34f;
                    rt.localScale = new Vector3(bounce, bounce, 1f);
                    rt.localRotation = Quaternion.Euler(0f, 0f, p * 360f);
                }
                else
                {
                    rt.localScale = Vector3.one;
                    rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.5f + i) * 7f);
                }
            }

            // Diagonal sheen sweep across primary 3D Play button every 4.2s
            if (_playCtaSheen != null)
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

            if (_evoTooltip != null && _evoTooltip.gameObject.activeSelf && t >= _evoTooltipHideAt)
                _evoTooltip.gameObject.SetActive(false);
        }

        // ============================================================
        // TAB 1: PLAY (EXPLORER HUB)
        // ============================================================
        private void BuildPlayTab(RectTransform parent)
        {
            var tab = UiKit.CreateEmptyRect(parent, "Tab_Play", Vector2.zero, Vector2.one);
            _tabPanels["play"] = tab;

            // 1. Hero Branding Header (top region inside viewport)
            var pillBadge = UiKit.CreateGlassPanel(tab, "ExplorerHubPill", new Vector2(0.5f, 1f), new Vector2(310f, 42f),
                new Color(0.05f, 0.25f, 0.38f, 0.72f), new Color(0.03f, 0.14f, 0.26f, 0.85f),
                new Color(0.22f, 0.74f, 0.97f, 0.35f), new Color(0.45f, 0.90f, 1f, 0.45f), 21);
            pillBadge.anchoredPosition = new Vector2(0f, -6f);
            UiKit.CreateIconImage(pillBadge, "HubDot", SpriteFactory.GetCircleSprite("hub_dot", Palette.NeonCyan, Palette.IceBlue),
                new Vector2(-116f, 0f), new Vector2(14f, 14f));
            UiKit.CreateTmp(pillBadge, "HubTxt", "EXPLORER HUB", 19f, FontStyles.Bold, Palette.NeonCyan,
                new Vector2(10f, 0f), new Vector2(240f, 32f));

            UiKit.CreateTmp(tab, "HomeTitleBig", "COSMOS MERGE", 74f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(0f, 595f), new Vector2(960f, 92f));
            UiKit.CreateTmp(tab, "HomeSubtitle", "Drop it, merge it, keep it rolling!", 27f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 528f), new Vector2(860f, 40f));

            // 2. Interactive Orbital Showcase Stage
            var stage = UiKit.CreateEmptyRect(tab, "OrbitalShowcaseStage", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            stage.sizeDelta = new Vector2(980f, 380f);
            stage.anchoredPosition = new Vector2(0f, 290f);

            _outerOrbitRing = UiKit.CreateIconImage(stage, "OuterOrbitRing", SpriteFactory.GetThinOrbitRingSprite(),
                new Vector2(0f, 14f), new Vector2(460f, 460f), new Color(0.39f, 0.40f, 0.95f, 0.20f)).rectTransform;
            _innerOrbitRing = UiKit.CreateIconImage(stage, "InnerOrbitRing", SpriteFactory.GetThinOrbitRingSprite(),
                new Vector2(0f, 14f), new Vector2(340f, 340f), new Color(0.22f, 0.74f, 0.97f, 0.30f)).rectTransform;

            // Ambient pokeable floating planets around hero planet
            var planetsTheme = GameManager.CreatePlanetsThemeRuntime();
            int[] ambTiers = { 1, 3, 8 };
            Vector2[] ambPos = { new Vector2(-340f, 95f), new Vector2(345f, 88f), new Vector2(330f, -95f) };
            float[] ambSizes = { 96f, 108f, 114f };
            for (int i = 0; i < ambTiers.Length; i++)
            {
                var tier = planetsTheme.GetTier(ambTiers[i]);
                var holder = UiKit.CreateEmptyRect(stage, $"AmbientOrb_{tier.displayName}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
                holder.sizeDelta = new Vector2(ambSizes[i], ambSizes[i]);
                holder.anchoredPosition = ambPos[i];

                var art = UiKit.CreateIconImage(holder, "OrbArt", SpriteFactory.GetTierSprite("planets", tier),
                    Vector2.zero, new Vector2(ambSizes[i], ambSizes[i]), new Color(1f, 1f, 1f, 0.88f));
                art.raycastTarget = true;
                var btn = holder.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.targetGraphic = art;
                int capturedIdx = i;
                int capturedTierIdx = tier.tierIndex;
                Color capturedCol = tier.accentColor;
                btn.onClick.AddListener(() => OnAmbientOrbPoked(stage, capturedIdx, capturedTierIdx, capturedCol));

                _ambientOrbs.Add(holder);
                _ambientBasePos.Add(ambPos[i]);
                _ambientPokeTimers.Add(-10f);
            }
            UnityEngine.Object.Destroy(planetsTheme);

            // Hero Target Planet in Center
            _heroOrbitWrap = UiKit.CreateEmptyRect(stage, "HeroPlanetWrapper", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _heroOrbitWrap.sizeDelta = new Vector2(270f, 270f);
            _heroOrbitWrap.anchoredPosition = new Vector2(0f, 16f);

            _heroGlowImg = UiKit.CreateIconImage(_heroOrbitWrap, "HeroGlow", SpriteFactory.GetSoftGlowSprite(),
                Vector2.zero, new Vector2(364f, 364f), new Color(0.22f, 0.74f, 0.97f, 0.42f));
            _heroPlanetImg = UiKit.CreateIconImage(_heroOrbitWrap, "HeroOrbSprite", null,
                Vector2.zero, new Vector2(260f, 260f), Color.white);
            _heroPlanetImg.raycastTarget = true;

            var heroBtn = _heroOrbitWrap.gameObject.AddComponent<Button>();
            heroBtn.transition = Selectable.Transition.None;
            heroBtn.targetGraphic = _heroPlanetImg;
            heroBtn.onClick.AddListener(OnHeroOrbTapped);

            var targetBadgePill = UiKit.CreateGlassPanel(stage, "HeroTargetPill", new Vector2(0.5f, 0f), new Vector2(300f, 42f),
                new Color(0.04f, 0.22f, 0.34f, 0.92f), new Color(0.02f, 0.12f, 0.22f, 0.96f),
                new Color(0.22f, 0.74f, 0.97f, 0.48f), new Color(0.65f, 0.95f, 1f, 0.55f), 21);
            targetBadgePill.anchoredPosition = new Vector2(0f, 4f);
            _heroTargetBadge = UiKit.CreateTmp(targetBadgePill, "TargetLabel", "TARGET: MARS", 20f, FontStyles.Bold, Palette.IceBlue,
                Vector2.zero, new Vector2(280f, 34f));

            // 3. Interactive Evolution Bar Glass Capsule + Floating Tooltip
            var evoContainer = UiKit.CreateEmptyRect(tab, "HomeEvoSection", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            evoContainer.sizeDelta = new Vector2(980f, 118f);
            evoContainer.anchoredPosition = new Vector2(0f, 38f);

            var evoGlass = UiKit.CreateGlassPanel(evoContainer, "EvoGlassCapsule", new Vector2(0.5f, 0.5f), new Vector2(970f, 88f),
                new Color(0.08f, 0.13f, 0.27f, 0.82f), new Color(0.04f, 0.06f, 0.15f, 0.90f),
                new Color(0.58f, 0.77f, 1f, 0.22f), new Color(1f, 1f, 1f, 0.28f), 28, withShadow: true, shadowAlpha: 0.40f);
            evoGlass.anchoredPosition = Vector2.zero;

            _evoRow = UiKit.CreateEmptyRect(evoGlass, "HomeEvoRow", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _evoRow.sizeDelta = new Vector2(936f, 76f);
            _evoRow.anchoredPosition = Vector2.zero;

            _evoTooltip = UiKit.CreateGlassPanel(evoContainer, "HomeEvoTooltip", new Vector2(0.5f, 1f), new Vector2(490f, 48f),
                new Color(0.06f, 0.10f, 0.22f, 0.96f), new Color(0.03f, 0.05f, 0.13f, 0.98f),
                Palette.NeonCyan, new Color(0.65f, 0.94f, 1f, 0.65f), 22);
            _evoTooltip.anchoredPosition = new Vector2(0f, 38f);
            _evoTooltipText = UiKit.CreateTmp(_evoTooltip, "TooltipTxt", "Mars  •  Tier 4  •  +16 pts", 20f, FontStyles.Bold, Palette.IceBlue,
                Vector2.zero, new Vector2(460f, 38f));
            _evoTooltip.gameObject.SetActive(false);

            // 4. Primary 3D Glass Hero Play Card
            var heroCard = UiKit.CreateGlassPanel(tab, "HeroPlayGlassCard", new Vector2(0.5f, 0.5f), new Vector2(970f, 520f),
                new Color(0.08f, 0.12f, 0.26f, 0.78f), new Color(0.035f, 0.055f, 0.135f, 0.88f),
                new Color(0.58f, 0.77f, 1f, 0.22f), new Color(1f, 1f, 1f, 0.34f), 36, withShadow: true, shadowAlpha: 0.48f);
            heroCard.anchoredPosition = new Vector2(0f, -310f);

            // Header row inside Play Card
            var advPill = UiKit.CreateRoundedPanel(heroCard, "AdventurePill", new Vector2(0.5f, 0.5f), new Vector2(180f, 36f),
                new Color(0.85f, 0.27f, 0.94f, 0.22f), 14);
            advPill.anchoredPosition = new Vector2(-340f, 206f);
            UiKit.CreateTmp(advPill, "AdvTxt", "ADVENTURE", 18f, FontStyles.Bold, Palette.NeonMagenta, Vector2.zero, new Vector2(170f, 30f));

            _cardLevelCounter = UiKit.CreateTmp(heroCard, "LevelOf30", "LEVEL 1 / 30", 24f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(-115f, 206f), new Vector2(220f, 36f), TextAlignmentOptions.Left);

            var progTrack = UiKit.CreateRoundedPanel(heroCard, "CampProgTrack", new Vector2(0.5f, 0.5f), new Vector2(220f, 16f),
                new Color(0.10f, 0.15f, 0.26f, 0.95f), 8);
            progTrack.anchoredPosition = new Vector2(315f, 206f);
            _cardProgressFill = UiKit.CreateRoundedPanel(progTrack, "Fill", new Vector2(0f, 0.5f), new Vector2(40f, 12f),
                Palette.NeonCyan, 6);
            _cardProgressFill.anchoredPosition = new Vector2(2f, 0f);

            // Mission details
            _cardMissionTitle = UiKit.CreateTmp(heroCard, "MissionTitle", "FIRST ORBIT", 38f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(-10f, 134f), new Vector2(860f, 52f), TextAlignmentOptions.Left);
            _cardMissionTargetIcon = UiKit.CreateIconImage(heroCard, "MissionTargetIco", null, new Vector2(-412f, 76f), new Vector2(54f, 54f));
            _cardMissionDesc = UiKit.CreateTmp(heroCard, "MissionDesc", "Create 1 Mars", 25f, FontStyles.Normal, Palette.UiTextMuted,
                new Vector2(38f, 76f), new Vector2(810f, 42f), TextAlignmentOptions.Left);

            // Primary 3D Tactile Green CTA + Sheen Sweep
            var playBtn = UiKit.CreateTactile3DButton(
                heroCard, "PlayButton", "PLAY LEVEL 1",
                topCol: Palette.Hex("#34D399"), botCol: Palette.Hex("#059669"),
                lipCol: Palette.Hex("#047857"), borderCol: new Color(0.43f, 0.95f, 0.75f, 0.65f),
                textCol: Palette.SpaceDeep,
                pos: new Vector2(0f, -24f), size: new Vector2(880f, 118f),
                onClick: OnPlayAdventureClicked, fontSize: 36f, withSheen: true,
                onSheenCreated: rt => _playCtaSheen = rt);
            _playCtaLabel = playBtn.GetComponentInChildren<TextMeshProUGUI>();
            UiKit.CreateIconImage(playBtn.GetComponent<RectTransform>(), "PlayIco", SpriteFactory.GetPlayArrowIcon(),
                new Vector2(-220f, 0f), new Vector2(50f, 50f), Palette.SpaceDeep);

            // Secondary 3D Glass CTA (Endless Mode)
            var endlessBtn = UiKit.CreateTactile3DButton(
                heroCard, "EndlessModeBtn", "",
                topCol: new Color(0.12f, 0.19f, 0.37f, 0.90f), botCol: new Color(0.06f, 0.10f, 0.22f, 0.95f),
                lipCol: new Color(0.03f, 0.05f, 0.11f, 0.98f), borderCol: new Color(0.49f, 0.70f, 1.0f, 0.28f),
                textCol: Palette.UiTextPrimary,
                pos: new Vector2(0f, -162f), size: new Vector2(880f, 92f),
                onClick: OnPlayEndlessClicked, fontSize: 28f, withSheen: false);
            var endFace = endlessBtn.GetComponent<RectTransform>();
            UiKit.CreateIconImage(endFace, "InfIco", SpriteFactory.GetInfinityIcon(),
                new Vector2(-372f, 0f), new Vector2(54f, 54f), Palette.NeonCyan);
            UiKit.CreateTmp(endFace, "EndlessTxt", "ENDLESS MODE", 27f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(-145f, 0f), new Vector2(360f, 44f), TextAlignmentOptions.Left);
            var bestPill = UiKit.CreateRoundedPanel(endFace, "BestPill", new Vector2(0.5f, 0.5f), new Vector2(240f, 46f),
                new Color(0.03f, 0.05f, 0.12f, 0.85f), 20);
            bestPill.anchoredPosition = new Vector2(288f, 0f);
            _endlessBestBadge = UiKit.CreateTmp(bestPill, "BestBadgeTxt", "BEST: 0", 21f, FontStyles.Bold, Palette.NeonCyan,
                Vector2.zero, new Vector2(224f, 38f));
        }

        // ============================================================
        // TAB 2: LEVELS (STAR MAP)
        // ============================================================
        private void BuildLevelsTab(RectTransform parent)
        {
            var tab = UiKit.CreateEmptyRect(parent, "Tab_Levels", Vector2.zero, Vector2.one);
            _tabPanels["levels"] = tab;

            UiKit.CreateTmp(tab, "LvlKicker", "GALACTIC CAMPAIGN", 22f, FontStyles.Bold, Palette.NeonCyan,
                new Vector2(-210f, 675f), new Vector2(520f, 34f), TextAlignmentOptions.Left);
            UiKit.CreateTmp(tab, "LvlHeading", "STAR MAP", 46f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(-210f, 622f), new Vector2(520f, 56f), TextAlignmentOptions.Left);

            var starPill = UiKit.CreateGlassPanel(tab, "StarSumPill", new Vector2(0.5f, 0.5f), new Vector2(220f, 58f),
                new Color(0.10f, 0.16f, 0.34f, 0.85f), new Color(0.05f, 0.08f, 0.18f, 0.92f),
                new Color(0.98f, 0.75f, 0.14f, 0.35f), new Color(1f, 1f, 1f, 0.3f), 28);
            starPill.anchoredPosition = new Vector2(360f, 642f);
            UiKit.CreateIconImage(starPill, "StarIco", SpriteFactory.GetStarSprite(),
                new Vector2(-62f, 0f), new Vector2(34f, 34f), Palette.AccentGold);
            _levelsStarSummary = UiKit.CreateTmp(starPill, "StarSumTxt", "0 / 90", 24f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(20f, 0f), new Vector2(140f, 44f));

            _levelsContent = CreateVerticalScroll(tab, "LevelsScroll", new Vector2(0f, -54f), new Vector2(990f, 1275f), spacing: 18f);
            tab.gameObject.SetActive(false);
        }

        private void RebuildLevelsTab()
        {
            ClearChildren(_levelsContent);
            var gm = GameManager.Instance;
            if (gm == null) return;
            var save = SaveService.Instance;
            int unlocked = save != null ? save.Data.highestUnlockedLevel : 1;
            bool vip = save != null && save.Data.isVipActive;
            int totalStars = save != null ? save.GetTotalCampaignStars() : 0;
            if (_levelsStarSummary != null) _levelsStarSummary.text = $"{totalStars} / 90";

            var levels = gm.CampaignLevels;
            for (int i = 0; i < levels.Count; i++)
            {
                var lvl = levels[i];
                if (i == 0) AddWorldHeader(_levelsContent, "WORLD 1: SOLAR SYSTEM (1–10)", Palette.NeonCyan);
                else if (i == 10) AddWorldHeader(_levelsContent, "WORLD 2: CUTE FRUITS (11–20)", Palette.SuccessMint);
                else if (i == 20) AddWorldHeader(_levelsContent, "WORLD 3: DEEP OCEAN (21–30)", Palette.IceBlue);

                bool canPlay = vip || lvl.levelNumber <= unlocked;
                int stars = save != null ? save.GetLevelStars(lvl.levelNumber) : 0;
                bool isCurrent = lvl.levelNumber == unlocked;

                Color border = isCurrent
                    ? new Color(0.22f, 0.74f, 0.97f, 0.75f)
                    : (stars > 0 ? new Color(0.06f, 0.84f, 0.63f, 0.42f) : new Color(0.58f, 0.77f, 1f, 0.16f));
                var card = UiKit.CreateGlassPanel(_levelsContent, $"MapCard_{lvl.levelNumber}",
                    new Vector2(0.5f, 0.5f), new Vector2(930f, 124f),
                    new Color(0.08f, 0.13f, 0.28f, canPlay ? 0.82f : 0.48f),
                    new Color(0.04f, 0.06f, 0.14f, canPlay ? 0.90f : 0.62f),
                    border, new Color(1f, 1f, 1f, canPlay ? 0.30f : 0.14f), 26);
                card.gameObject.AddComponent<LayoutElement>().preferredHeight = 124f;

                // Level Number Badge
                Color numBg = stars > 0
                    ? new Color(0.06f, 0.84f, 0.63f, 0.22f)
                    : (isCurrent ? Palette.NeonCyan : new Color(0.14f, 0.20f, 0.33f, 0.85f));
                var numBox = UiKit.CreateRoundedPanel(card, "NumBadge", new Vector2(0.5f, 0.5f), new Vector2(78f, 78f), numBg, 20);
                numBox.anchoredPosition = new Vector2(-404f, 0f);
                UiKit.CreateTmp(numBox, "NumTxt", lvl.levelNumber.ToString(), 30f, FontStyles.Bold,
                    isCurrent ? Palette.SpaceDeep : (stars > 0 ? Palette.SuccessMint : Palette.UiTextMuted),
                    Vector2.zero, new Vector2(70f, 44f));

                // Target Icon
                var tmpTheme = BuildTempTheme(lvl.themeId);
                var tgtTier = tmpTheme.GetTier(lvl.targetTierIndex);
                Sprite tgtSp = lvl.objectiveKind == ObjectiveKind.MeltCryoIce
                    ? SpriteFactory.GetIceCrystalIcon()
                    : SpriteFactory.GetTierSprite(lvl.themeId, tgtTier);
                UnityEngine.Object.Destroy(tmpTheme);
                UiKit.CreateIconImage(card, "TgtIco", tgtSp, new Vector2(-308f, 0f), new Vector2(82f, 82f),
                    canPlay ? (lvl.objectiveKind == ObjectiveKind.MeltCryoIce ? Palette.IceBlue : Color.white) : new Color(0.5f, 0.5f, 0.6f, 0.5f));

                // Title & Objective
                var tTxt = UiKit.CreateTmp(card, "Title", lvl.levelTitle.ToUpperInvariant(), 24f, FontStyles.Bold,
                    canPlay ? Palette.UiTextPrimary : Palette.UiTextMuted,
                    new Vector2(-46f, 22f), new Vector2(416f, 34f), TextAlignmentOptions.Left);
                tTxt.enableAutoSizing = true; tTxt.fontSizeMin = 17f; tTxt.fontSizeMax = 24f;

                var sTxt = UiKit.CreateTmp(card, "Obj", $"{lvl.objectiveSummary}  •  +{lvl.coinReward}C", 18f, FontStyles.Normal,
                    Palette.UiTextMuted, new Vector2(-46f, -20f), new Vector2(416f, 32f), TextAlignmentOptions.Left);
                sTxt.enableAutoSizing = true; sTxt.fontSizeMin = 14f; sTxt.fontSizeMax = 18f;

                // Mode Rule Tag
                string modeStr = lvl.playStyle == LevelPlayStyle.TimerRush
                    ? $"{Mathf.CeilToInt(lvl.timeLimitSeconds)}s RUSH"
                    : (lvl.playStyle == LevelPlayStyle.BossFinale ? $"BOSS • {lvl.maxDrops}D" : (lvl.maxDrops > 0 ? $"{lvl.maxDrops} DROPS" : "RELAXED"));
                Color modeCol = lvl.playStyle == LevelPlayStyle.TimerRush
                    ? Palette.DangerRed
                    : (lvl.playStyle == LevelPlayStyle.BossFinale ? Palette.VipPurple : (lvl.maxDrops > 0 ? Palette.NeonCyan : Palette.SuccessMint));
                var tag = UiKit.CreateRoundedPanel(card, "RulePill", new Vector2(0.5f, 0.5f), new Vector2(130f, 30f), modeCol, 12);
                tag.anchoredPosition = new Vector2(228f, -22f);
                UiKit.CreateTmp(tag, "RuleTxt", modeStr, 15f, FontStyles.Bold,
                    lvl.playStyle == LevelPlayStyle.TimerRush || lvl.playStyle == LevelPlayStyle.BossFinale ? Color.white : Palette.SpaceDeep,
                    Vector2.zero, new Vector2(124f, 26f));

                if (stars > 0)
                {
                    Sprite starSp = SpriteFactory.GetStarSprite();
                    for (int s = 0; s < 3; s++)
                    {
                        Color sCol = s < stars ? Palette.AccentGold : new Color(0.35f, 0.42f, 0.56f, 0.32f);
                        UiKit.CreateIconImage(card, $"Star_{s}", starSp,
                            new Vector2(198f + s * 30f, 24f), new Vector2(28f, 28f), sCol);
                    }
                }

                // Right CTA or Lock
                int capturedLvl = lvl.levelNumber;
                string capturedTitle = $"LEVEL {lvl.levelNumber}: {lvl.levelTitle.ToUpperInvariant()}";
                string capturedObj = lvl.objectiveSummary;
                if (canPlay)
                {
                    UiKit.CreateActionButton(card, "PlayLvlBtn", "PLAY", Palette.SuccessMint, Palette.SpaceDeep,
                        new Vector2(385f, 0f), new Vector2(132f, 64f), () => _onPlayLevel?.Invoke(capturedLvl, capturedTitle, capturedObj, tgtSp), 22f);
                }
                else
                {
                    UiKit.CreateIconImage(card, "Lock", SpriteFactory.GetLockIcon(),
                        new Vector2(385f, 0f), new Vector2(44f, 44f), Palette.UiTextMuted);
                }
            }
        }

        // ============================================================
        // TAB 3: ATLAS (2-COLUMN CELESTIAL ENCYCLOPEDIA)
        // ============================================================
        private void BuildAtlasTab(RectTransform parent)
        {
            var tab = UiKit.CreateEmptyRect(parent, "Tab_Atlas", Vector2.zero, Vector2.one);
            _tabPanels["atlas"] = tab;

            UiKit.CreateTmp(tab, "AtlasKicker", "CELESTIAL ENCYCLOPEDIA", 22f, FontStyles.Bold, Palette.NeonCyan,
                new Vector2(-190f, 675f), new Vector2(560f, 34f), TextAlignmentOptions.Left);
            UiKit.CreateTmp(tab, "AtlasHeading", "COSMIC ATLAS", 46f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(-190f, 622f), new Vector2(560f, 56f), TextAlignmentOptions.Left);

            var badge = UiKit.CreateGlassPanel(tab, "AtlasCountPill", new Vector2(0.5f, 0.5f), new Vector2(210f, 58f),
                new Color(0.10f, 0.16f, 0.34f, 0.85f), new Color(0.05f, 0.08f, 0.18f, 0.92f),
                new Color(0.22f, 0.74f, 0.97f, 0.35f), new Color(1f, 1f, 1f, 0.3f), 28);
            badge.anchoredPosition = new Vector2(365f, 642f);
            _atlasDiscoveredBadge = UiKit.CreateTmp(badge, "CountTxt", "0 / 33", 24f, FontStyles.Bold, Palette.NeonCyan,
                Vector2.zero, new Vector2(190f, 44f));

            var scrollGo = new GameObject("AtlasGridScroll");
            scrollGo.transform.SetParent(tab, false);
            var sRt = scrollGo.AddComponent<RectTransform>();
            sRt.sizeDelta = new Vector2(990f, 1275f);
            sRt.anchoredPosition = new Vector2(0f, -54f);
            var sr = scrollGo.AddComponent<ScrollRect>();
            sr.horizontal = false; sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.elasticity = 0.08f;
            sr.decelerationRate = 0.08f;
            sr.scrollSensitivity = 36f;

            var vp = UiKit.CreateEmptyRect(sRt, "Viewport", Vector2.zero, Vector2.one);
            vp.gameObject.AddComponent<RectMask2D>();
            var content = UiKit.CreateEmptyRect(vp, "Content", new Vector2(0f, 1f), new Vector2(1f, 1f));
            content.pivot = new Vector2(0.5f, 1f);
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(465f, 350f);
            grid.spacing = new Vector2(22f, 22f);
            grid.padding = new RectOffset(18, 18, 12, 32);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.viewport = vp;
            sr.content = content;
            _atlasGridContent = content;
            tab.gameObject.SetActive(false);
        }

        private void RebuildAtlasTab()
        {
            ClearChildren(_atlasGridContent);
            var save = SaveService.Instance;
            int found = 0, total = 0;

            ThemeConfig[] packs = { GameManager.CreatePlanetsThemeRuntime(), GameManager.CreateFruitsThemeRuntime(), GameManager.CreateOceanThemeRuntime() };
            foreach (var pack in packs)
            {
                for (int i = 0; i < pack.tiers.Count; i++)
                {
                    total++;
                    var t = pack.tiers[i];
                    string key = $"{pack.themeId}:{t.tierIndex}";
                    bool unlocked = i <= 1 || (save != null && save.Data.discoveredTiers.Contains(key));
                    if (unlocked) found++;

                    var card = UiKit.CreateGlassPanel(_atlasGridContent, $"AtlasCard_{key}", new Vector2(0.5f, 0.5f),
                        new Vector2(465f, 350f),
                        new Color(0.08f, 0.13f, 0.28f, unlocked ? 0.82f : 0.50f),
                        new Color(0.04f, 0.06f, 0.14f, unlocked ? 0.90f : 0.65f),
                        new Color(0.58f, 0.77f, 1f, unlocked ? 0.22f : 0.10f),
                        new Color(1f, 1f, 1f, unlocked ? 0.30f : 0.12f), 28);

                    UiKit.CreateIconImage(card, "Orb", SpriteFactory.GetTierSprite(pack.themeId, t),
                        new Vector2(0f, 92f), new Vector2(132f, 132f),
                        unlocked ? Color.white : new Color(0.15f, 0.17f, 0.25f, 0.72f));

                    UiKit.CreateTmp(card, "TierTag", $"{pack.themeTitle.ToUpperInvariant()} • TIER {t.tierIndex + 1}",
                        15f, FontStyles.Bold, Palette.NeonCyan, new Vector2(0f, 6f), new Vector2(420f, 24f));

                    UiKit.CreateTmp(card, "Name", unlocked ? t.displayName : "???",
                        26f, FontStyles.Bold, unlocked ? Palette.UiTextPrimary : Palette.UiTextMuted,
                        new Vector2(0f, -26f), new Vector2(420f, 34f));

                    var desc = UiKit.CreateTmp(card, "Desc", unlocked ? t.funFact : "Merge matching orbs to unlock!",
                        17f, FontStyles.Normal, Palette.UiTextMuted, new Vector2(0f, -84f), new Vector2(420f, 68f));
                    desc.textWrappingMode = TextWrappingModes.Normal;

                    var ptsPill = UiKit.CreateRoundedPanel(card, "PtsPill", new Vector2(0.5f, 0.5f), new Vector2(170f, 34f),
                        new Color(0.98f, 0.75f, 0.14f, 0.16f), 16);
                    ptsPill.anchoredPosition = new Vector2(0f, -142f);
                    UiKit.CreateTmp(ptsPill, "PtsTxt", $"+{t.scoreValue:N0} pts", 18f, FontStyles.Bold, Palette.AccentGold,
                        Vector2.zero, new Vector2(160f, 30f));
                }
            }
            for (int i = 0; i < packs.Length; i++) UnityEngine.Object.Destroy(packs[i]);
            if (_atlasDiscoveredBadge != null) _atlasDiscoveredBadge.text = $"{found} / {total}";
        }

        // ============================================================
        // TAB 4: RANKS (LEADERBOARD + TROPHIES TOGGLE)
        // ============================================================
        private void BuildRanksTab(RectTransform parent)
        {
            var tab = UiKit.CreateEmptyRect(parent, "Tab_Ranks", Vector2.zero, Vector2.one);
            _tabPanels["ranks"] = tab;

            UiKit.CreateTmp(tab, "RankKicker", "SEASON HALL OF FAME", 22f, FontStyles.Bold, Palette.NeonCyan,
                new Vector2(-200f, 675f), new Vector2(540f, 34f), TextAlignmentOptions.Left);
            UiKit.CreateTmp(tab, "RankHeading", "LEADERBOARD", 46f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(-200f, 622f), new Vector2(540f, 56f), TextAlignmentOptions.Left);

            // Global / Trophies Pill Toggle
            var filterPill = UiKit.CreateGlassPanel(tab, "RankFilterPill", new Vector2(0.5f, 0.5f), new Vector2(330f, 58f),
                new Color(0.08f, 0.13f, 0.28f, 0.85f), new Color(0.04f, 0.06f, 0.14f, 0.92f),
                new Color(0.58f, 0.77f, 1f, 0.22f), new Color(1f, 1f, 1f, 0.28f), 28);
            filterPill.anchoredPosition = new Vector2(305f, 642f);

            var gBtnRt = UiKit.CreateRoundedPanel(filterPill, "GlobalBtn", new Vector2(0.5f, 0.5f), new Vector2(154f, 44f), Palette.NeonCyan, 22);
            gBtnRt.anchoredPosition = new Vector2(-78f, 0f);
            _rankFilterGlobalBg = gBtnRt.GetComponent<Image>();
            _rankFilterGlobalTxt = UiKit.CreateTmp(gBtnRt, "Txt", "Global", 20f, FontStyles.Bold, Palette.SpaceDeep, Vector2.zero, new Vector2(140f, 34f));
            var gBtn = gBtnRt.gameObject.AddComponent<Button>();
            gBtn.transition = Selectable.Transition.None;
            gBtn.onClick.AddListener(() => { AudioManager.Instance?.PlayUiClick(); _showTrophiesSubtab = false; RebuildRanksTab(); });

            var tBtnRt = UiKit.CreateRoundedPanel(filterPill, "TrophiesBtn", new Vector2(0.5f, 0.5f), new Vector2(154f, 44f), Color.clear, 22);
            tBtnRt.anchoredPosition = new Vector2(78f, 0f);
            _rankFilterTrophiesBg = tBtnRt.GetComponent<Image>();
            _rankFilterTrophiesTxt = UiKit.CreateTmp(tBtnRt, "Txt", "Trophies", 20f, FontStyles.Bold, Palette.UiTextMuted, Vector2.zero, new Vector2(140f, 34f));
            var tBtn = tBtnRt.gameObject.AddComponent<Button>();
            tBtn.transition = Selectable.Transition.None;
            tBtn.onClick.AddListener(() => { AudioManager.Instance?.PlayUiClick(); _showTrophiesSubtab = true; RebuildRanksTab(); });

            _ranksContent = CreateVerticalScroll(tab, "RanksScroll", new Vector2(0f, -54f), new Vector2(990f, 1275f), spacing: 16f);
            tab.gameObject.SetActive(false);
        }

        private void RebuildRanksTab()
        {
            ClearChildren(_ranksContent);
            if (_rankFilterGlobalBg != null) _rankFilterGlobalBg.color = !_showTrophiesSubtab ? Palette.NeonCyan : Color.clear;
            if (_rankFilterTrophiesBg != null) _rankFilterTrophiesBg.color = _showTrophiesSubtab ? Palette.NeonCyan : Color.clear;
            if (_rankFilterGlobalTxt != null) _rankFilterGlobalTxt.color = !_showTrophiesSubtab ? Palette.SpaceDeep : Palette.UiTextMuted;
            if (_rankFilterTrophiesTxt != null) _rankFilterTrophiesTxt.color = _showTrophiesSubtab ? Palette.SpaceDeep : Palette.UiTextMuted;

            var svc = AchievementsAndLeaderboardService.Instance;
            if (svc == null) return;

            if (!_showTrophiesSubtab)
            {
                string themeId = GameManager.Instance != null && GameManager.Instance.ActiveTheme != null ? GameManager.Instance.ActiveTheme.themeId : "planets";
                var board = svc.GetLeaderboardForTheme(themeId);
                for (int i = 0; i < board.Count; i++)
                {
                    var e = board[i];
                    Color border = e.isLocalPlayer ? Palette.NeonCyan : new Color(0.58f, 0.77f, 1f, 0.16f);
                    var row = UiKit.CreateGlassPanel(_ranksContent, $"RankRow_{e.rank}", new Vector2(0.5f, 0.5f),
                        new Vector2(930f, 102f),
                        e.isLocalPlayer ? new Color(0.06f, 0.25f, 0.38f, 0.85f) : new Color(0.08f, 0.13f, 0.28f, 0.78f),
                        e.isLocalPlayer ? new Color(0.03f, 0.14f, 0.26f, 0.92f) : new Color(0.04f, 0.06f, 0.14f, 0.88f),
                        border, new Color(1f, 1f, 1f, 0.28f), 26);
                    row.gameObject.AddComponent<LayoutElement>().preferredHeight = 102f;

                    UiKit.CreateTmp(row, "Pos", $"#{e.rank}", 28f, FontStyles.Bold,
                        e.rank <= 3 ? Palette.AccentGold : Palette.UiTextMuted,
                        new Vector2(-395f, 0f), new Vector2(90f, 44f));
                    UiKit.CreateTmp(row, "Name", e.playerName, 27f, FontStyles.Bold,
                        e.isLocalPlayer ? Palette.NeonCyan : Palette.UiTextPrimary,
                        new Vector2(-60f, 0f), new Vector2(490f, 44f), TextAlignmentOptions.Left);
                    UiKit.CreateTmp(row, "Pts", $"{e.score:N0}", 28f, FontStyles.Bold, Palette.AccentGold,
                        new Vector2(335f, 0f), new Vector2(180f, 44f), TextAlignmentOptions.Right);
                }
            }
            else
            {
                var save = SaveService.Instance;
                var all = svc.AllAchievements;
                for (int i = 0; i < all.Count; i++)
                {
                    var a = all[i];
                    bool unlocked = save != null && save.HasAchievement(a.id);
                    var row = UiKit.CreateGlassPanel(_ranksContent, $"AchCard_{a.id}", new Vector2(0.5f, 0.5f),
                        new Vector2(930f, 114f),
                        new Color(0.08f, 0.13f, 0.28f, unlocked ? 0.86f : 0.60f),
                        new Color(0.04f, 0.06f, 0.14f, unlocked ? 0.92f : 0.72f),
                        unlocked ? new Color(0.06f, 0.84f, 0.63f, 0.45f) : new Color(0.58f, 0.77f, 1f, 0.16f),
                        new Color(1f, 1f, 1f, 0.28f), 26);
                    row.gameObject.AddComponent<LayoutElement>().preferredHeight = 114f;

                    UiKit.CreateIconImage(row, "Icon", unlocked ? SpriteFactory.GetCheckIcon() : SpriteFactory.GetStarSprite(),
                        new Vector2(-395f, 0f), new Vector2(62f, 62f), unlocked ? Palette.SuccessMint : Palette.AccentGold);
                    UiKit.CreateTmp(row, "Title", a.title.ToUpperInvariant(), 25f, FontStyles.Bold,
                        unlocked ? Palette.UiTextPrimary : Palette.UiTextMuted,
                        new Vector2(-45f, 18f), new Vector2(560f, 34f), TextAlignmentOptions.Left);
                    UiKit.CreateTmp(row, "Desc", a.description, 20f, FontStyles.Normal, Palette.UiTextMuted,
                        new Vector2(-45f, -18f), new Vector2(560f, 30f), TextAlignmentOptions.Left);
                    UiKit.CreateTmp(row, "Status", unlocked ? "UNLOCKED" : $"+{a.rewardCoins} C",
                        22f, FontStyles.Bold, unlocked ? Palette.SuccessMint : Palette.AccentGold,
                        new Vector2(345f, 0f), new Vector2(160f, 40f), TextAlignmentOptions.Right);
                }
            }
        }

        // ============================================================
        // TAB 5: VIP (EXPLORER PASS)
        // ============================================================
        private void BuildVipTab(RectTransform parent)
        {
            var tab = UiKit.CreateEmptyRect(parent, "Tab_Vip", Vector2.zero, Vector2.one);
            _tabPanels["vip"] = tab;

            var card = UiKit.CreateGlassPanel(tab, "VipPassCard", new Vector2(0.5f, 0.5f), new Vector2(960f, 1220f),
                new Color(0.11f, 0.12f, 0.28f, 0.86f), new Color(0.04f, 0.05f, 0.14f, 0.94f),
                new Color(0.98f, 0.75f, 0.14f, 0.42f), new Color(1f, 0.92f, 0.65f, 0.45f), 40, withShadow: true, shadowAlpha: 0.48f);
            card.anchoredPosition = new Vector2(0f, 10f);

            UiKit.CreateIconImage(card, "CrownAura", SpriteFactory.GetSoftGlowSprite(), new Vector2(0f, 445f), new Vector2(220f, 220f),
                new Color(0.98f, 0.75f, 0.14f, 0.48f));
            var crownTile = UiKit.CreateGlassPanel(card, "CrownTile", new Vector2(0.5f, 0.5f), new Vector2(158f, 158f),
                Palette.FeverGold, Palette.WarnAmber, Palette.AccentGold, Color.white, 36);
            crownTile.anchoredPosition = new Vector2(0f, 445f);
            UiKit.CreateIconImage(crownTile, "CrownIco", SpriteFactory.GetCrownIcon(), Vector2.zero, new Vector2(98f, 98f), Palette.SpaceDeep);

            UiKit.CreateTmp(card, "VipTag", "PREMIUM MEMBERSHIP", 21f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 336f), new Vector2(720f, 34f));
            UiKit.CreateTmp(card, "VipName", "VIP EXPLORER", 56f, FontStyles.Bold, Palette.UiTextPrimary,
                new Vector2(0f, 276f), new Vector2(780f, 68f));
            _vipTabStatus = UiKit.CreateTmp(card, "VipDesc", "Unlock the ultimate cosmic merging experience!", 25f, FontStyles.Normal,
                Palette.UiTextMuted, new Vector2(0f, 214f), new Vector2(820f, 40f));

            var perks = new (string title, string sub, Color col)[]
            {
                ("100% Ad-Free Space", "Zero banner or level-end interruptions", Palette.SuccessMint),
                ("Unlimited Power-Ups", "Use Black Hole, Meteor, Shake & Upgrade free", Palette.AccentGold),
                ("All 30 Levels & 3 Worlds", "Instant access to Planets, Fruits & Deep Ocean", Palette.NeonCyan),
                ("Instant Free Revives", "Continue any run without waiting for ads", Palette.NeonMagenta)
            };
            float[] py = { 104f, -14f, -132f, -250f };
            for (int i = 0; i < perks.Length; i++)
            {
                var p = perks[i];
                var row = UiKit.CreateRoundedPanel(card, $"Perk_{i}", new Vector2(0.5f, 0.5f), new Vector2(840f, 100f),
                    new Color(0.05f, 0.08f, 0.18f, 0.78f), 22);
                row.anchoredPosition = new Vector2(0f, py[i]);
                UiKit.CreateIconImage(row, "Check", SpriteFactory.GetCheckIcon(), new Vector2(-362f, 0f), new Vector2(50f, 50f), p.col);
                UiKit.CreateTmp(row, "PTitle", p.title, 25f, FontStyles.Bold, Palette.UiTextPrimary,
                    new Vector2(36f, 16f), new Vector2(690f, 34f), TextAlignmentOptions.Left);
                UiKit.CreateTmp(row, "PSub", p.sub, 20f, FontStyles.Normal, Palette.UiTextMuted,
                    new Vector2(36f, -18f), new Vector2(690f, 28f), TextAlignmentOptions.Left);
            }

            var buyBtn = UiKit.CreateTactile3DButton(card, "VipTabSubscribeBtn", "ACTIVATE VIP — $2.99/MO",
                Palette.FeverGold, Palette.WarnAmber, Palette.Hex("#B45309"), Palette.AccentGold, Palette.SpaceDeep,
                new Vector2(0f, -400f), new Vector2(820f, 114f),
                () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    _onPurchaseVip?.Invoke((ok, msg) =>
                    {
                        if (_vipTabStatus != null) _vipTabStatus.text = msg;
                        RefreshVipTabLabels();
                    });
                }, 32f, withSheen: false);
            _vipTabBtnLabel = buyBtn.GetComponentInChildren<TextMeshProUGUI>();

            UiKit.CreateActionButton(card, "VipTabRestoreBtn", "RESTORE PURCHASES", Palette.UiPanelElevated, Palette.UiTextMuted,
                new Vector2(0f, -522f), new Vector2(480f, 70f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    _onRestoreVip?.Invoke((ok, msg) =>
                    {
                        if (_vipTabStatus != null) _vipTabStatus.text = msg;
                        RefreshVipTabLabels();
                    });
                }, 23f);

            tab.gameObject.SetActive(false);
        }

        // ============================================================
        // FLOATING BOTTOM GLASS NAVIGATION DOCK
        // ============================================================
        private void BuildBottomFloatingDock(RectTransform titlePanel)
        {
            var dock = UiKit.CreateGlassPanel(titlePanel, "FloatingBottomNavDock", new Vector2(0.5f, 0f), new Vector2(1000f, 134f),
                new Color(0.08f, 0.13f, 0.28f, 0.86f), new Color(0.03f, 0.05f, 0.14f, 0.94f),
                new Color(0.58f, 0.77f, 1f, 0.22f), new Color(1f, 1f, 1f, 0.34f), 64, withShadow: true, shadowAlpha: 0.50f);
            dock.anchoredPosition = new Vector2(0f, 34f);

            var tabs = new (string id, string goName, string label, Sprite icon)[]
            {
                ("play", "NavPlayBtn", "Play", SpriteFactory.GetHomeIcon()),
                ("levels", "OpenMapBtn", "Levels", SpriteFactory.GetMapIcon()),
                ("atlas", "OpenAtlasBtn", "Atlas", SpriteFactory.GetGlobeGridIcon()),
                ("ranks", "OpenRanksBtn", "Ranks", SpriteFactory.GetTrophyIcon()),
                ("vip", "OpenVipMainBtn", "VIP", SpriteFactory.GetCrownIcon()),
            };

            float[] xs = { -376f, -188f, 0f, 188f, 376f };
            for (int i = 0; i < tabs.Length; i++)
            {
                var td = tabs[i];
                var pill = UiKit.CreateRoundedPanel(dock, td.goName, new Vector2(0.5f, 0.5f), new Vector2(176f, 104f),
                    Color.clear, 50);
                pill.anchoredPosition = new Vector2(xs[i], 0f);
                _navHighlights[td.id] = pill.GetComponent<Image>();
                _navPills[td.id] = pill;

                var ico = UiKit.CreateIconImage(pill, "Icon", td.icon, new Vector2(0f, 18f), new Vector2(54f, 54f), Palette.UiTextMuted);
                var lbl = UiKit.CreateTmp(pill, "Label", td.label, 21f, FontStyles.Bold, Palette.UiTextMuted,
                    new Vector2(0f, -29f), new Vector2(160f, 30f));
                _navIcons[td.id] = ico;
                _navLabels[td.id] = lbl;

                var btn = pill.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                UiKit.AttachSpringPress(pill.gameObject, 0.93f);
                string capturedTab = td.id;
                btn.onClick.AddListener(() => SwitchTab(capturedTab));
            }
        }

        // ============================================================
        // REFRESH & INTERACTIONS
        // ============================================================
        private void RefreshPlayTab()
        {
            var gm = GameManager.Instance;
            var save = SaveService.Instance;
            if (gm == null || gm.ActiveTheme == null) return;

            var theme = gm.ActiveTheme;
            int highestLvl = save != null ? save.Data.highestUnlockedLevel : 1;
            int idx = gm.CampaignLevels.Count > 0 ? Mathf.Clamp(highestLvl - 1, 0, gm.CampaignLevels.Count - 1) : 0;
            LevelConfig lvl = gm.CampaignLevels.Count > 0 ? gm.CampaignLevels[idx] : null;

            int heroTierIdx = lvl != null ? lvl.targetTierIndex : Mathf.Min(5, theme.MaxTierIndex);
            var heroTier = theme.GetTier(heroTierIdx);
            Sprite heroSp = lvl != null && lvl.objectiveKind == ObjectiveKind.MeltCryoIce
                ? SpriteFactory.GetIceCrystalIcon()
                : SpriteFactory.GetTierSprite(theme.themeId, heroTier);

            if (_heroPlanetImg != null)
            {
                _heroPlanetImg.sprite = heroSp;
                _heroPlanetImg.color = lvl != null && lvl.objectiveKind == ObjectiveKind.MeltCryoIce ? Palette.IceBlue : Color.white;
            }
            if (_heroGlowImg != null && heroTier != null)
            {
                Color gc = heroTier.primaryColor;
                gc.a = 0.44f;
                _heroGlowImg.color = gc;
            }
            if (_heroTargetBadge != null && heroTier != null)
            {
                string tgtName = lvl != null && lvl.objectiveKind == ObjectiveKind.MeltCryoIce
                    ? "CRYO ICE"
                    : heroTier.displayName.ToUpperInvariant();
                _heroTargetBadge.text = $"TARGET: {tgtName}";
            }

            if (lvl != null)
            {
                if (_cardLevelCounter != null) _cardLevelCounter.text = $"LEVEL {lvl.levelNumber} <color=#64748B>/ 30</color>";
                if (_cardProgressFill != null)
                {
                    float frac = Mathf.Clamp01(lvl.levelNumber / 30f);
                    _cardProgressFill.sizeDelta = new Vector2(Mathf.Max(20f, 214f * frac), 12f);
                }
                if (_cardMissionTitle != null) _cardMissionTitle.text = lvl.levelTitle.ToUpperInvariant();
                if (_cardMissionTargetIcon != null) _cardMissionTargetIcon.sprite = heroSp;
                if (_cardMissionDesc != null) _cardMissionDesc.text = lvl.objectiveSummary;
                if (_playCtaLabel != null) _playCtaLabel.text = $"PLAY LEVEL {lvl.levelNumber}";
            }

            if (_endlessBestBadge != null)
            {
                int best = save != null ? save.GetBestScore(theme.themeId) : gm.BestScore;
                _endlessBestBadge.text = $"BEST: {best:N0}";
            }

            _selectedEvoTier = heroTierIdx;
            RebuildHomeEvoRow(theme);
        }

        private void RebuildHomeEvoRow(ThemeConfig theme)
        {
            if (_evoRow == null || theme == null) return;
            ClearChildren(_evoRow);

            // Show 7 iconic progression tiers across the theme (0, 1, 3, 5, 7, 8, 10) at fixed symmetric offsets
            int[] pick = { 0, 1, 3, 5, 7, 8, 10 };
            const float step = 128f;
            for (int i = 0; i < pick.Length; i++)
            {
                int tIdx = Mathf.Clamp(pick[i], 0, theme.MaxTierIndex);
                var t = theme.GetTier(tIdx);
                bool highlighted = tIdx == _selectedEvoTier || (i == pick.Length - 1 && _selectedEvoTier == theme.MaxTierIndex);
                float x = (i - 3) * step;

                var slot = UiKit.CreateRoundedPanel(_evoRow, $"EvoPill_{tIdx}", new Vector2(0.5f, 0.5f),
                    new Vector2(82f, 70f),
                    highlighted ? new Color(0.22f, 0.74f, 0.97f, 0.28f) : Color.clear, 20);
                slot.anchoredPosition = new Vector2(x, 0f);

                float orbSz = highlighted ? 68f : 58f;
                var img = UiKit.CreateIconImage(slot, "Orb", SpriteFactory.GetTierSprite(theme.themeId, t),
                    Vector2.zero, new Vector2(orbSz, orbSz));
                img.color = new Color(1f, 1f, 1f, highlighted ? 1f : 0.88f);

                var btn = slot.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                var capturedTier = t;
                btn.onClick.AddListener(() => ShowEvoTooltip(capturedTier));

                if (i < pick.Length - 1)
                {
                    UiKit.CreateTmp(_evoRow, $"Sep_{i}", ">", 22f, FontStyles.Bold, new Color(0.58f, 0.64f, 0.75f, 0.80f),
                        new Vector2(x + step * 0.5f, 0f), new Vector2(24f, 40f));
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

        private void OnAmbientOrbPoked(RectTransform stage, int orbIdx, int tierIdx, Color accent)
        {
            if (orbIdx >= 0 && orbIdx < _ambientPokeTimers.Count)
                _ambientPokeTimers[orbIdx] = Time.unscaledTime;
            if (orbIdx >= 0 && orbIdx < _ambientOrbs.Count)
                _onSpawnRipple?.Invoke(stage, _ambientOrbs[orbIdx].anchoredPosition, accent);
            AudioManager.Instance?.PlayPlanetPoke(tierIdx);
        }

        private void OnHeroOrbTapped()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.ActiveTheme == null) return;
            var save = SaveService.Instance;
            int highest = save != null ? save.Data.highestUnlockedLevel : 1;
            int idx = gm.CampaignLevels.Count > 0 ? Mathf.Clamp(highest - 1, 0, gm.CampaignLevels.Count - 1) : 0;
            int tierIdx = gm.CampaignLevels.Count > 0 ? gm.CampaignLevels[idx].targetTierIndex : 5;
            ShowEvoTooltip(gm.ActiveTheme.GetTier(tierIdx));
            if (_heroOrbitWrap != null)
                _onSpawnRipple?.Invoke(_heroOrbitWrap.parent as RectTransform, _heroOrbitWrap.anchoredPosition, Palette.NeonCyan);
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
            _onPlayLevel?.Invoke(lvlNum, title, sub, _heroPlanetImg != null ? _heroPlanetImg.sprite : null);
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

        private void RefreshVipTabLabels()
        {
            bool vip = MonetizationCoordinator.Instance != null && MonetizationCoordinator.Instance.IsVipActive;
            if (_vipTabBtnLabel != null)
            {
                string price = MonetizationCoordinator.Instance != null ? MonetizationCoordinator.Instance.GetMonthlyPriceLabel() : "$2.99 / mo";
                _vipTabBtnLabel.text = vip ? "VIP ACTIVE" : $"ACTIVATE VIP — {price}";
            }
            if (_vipTabStatus != null && vip)
                _vipTabStatus.text = "Your VIP Explorer Pass is Active — Enjoy Ad-Free Play!";
        }

        private static RectTransform CreateVerticalScroll(RectTransform parent, string name, Vector2 pos, Vector2 size, float spacing)
        {
            var scrollGo = new GameObject(name);
            scrollGo.transform.SetParent(parent, false);
            var sRt = scrollGo.AddComponent<RectTransform>();
            sRt.sizeDelta = size;
            sRt.anchoredPosition = pos;
            var sr = scrollGo.AddComponent<ScrollRect>();
            sr.horizontal = false; sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.elasticity = 0.08f;
            sr.decelerationRate = 0.08f;
            sr.scrollSensitivity = 36f;

            var vp = UiKit.CreateEmptyRect(sRt, "Viewport", Vector2.zero, Vector2.one);
            vp.gameObject.AddComponent<RectMask2D>();
            var content = UiKit.CreateEmptyRect(vp, "Content", new Vector2(0f, 1f), new Vector2(1f, 1f));
            content.pivot = new Vector2(0.5f, 1f);
            var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = spacing;
            vlg.padding = new RectOffset(14, 14, 8, 28);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.viewport = vp;
            sr.content = content;
            return content;
        }

        private static void AddWorldHeader(RectTransform parent, string title, Color col)
        {
            var rt = UiKit.CreateEmptyRect(parent, "WorldHdr", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            rt.sizeDelta = new Vector2(930f, 44f);
            rt.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
            UiKit.CreateTmp(rt, "Label", title, 22f, FontStyles.Bold, col, Vector2.zero, new Vector2(910f, 38f), TextAlignmentOptions.Left);
        }

        private static ThemeConfig BuildTempTheme(string themeId)
        {
            if (themeId == "fruits") return GameManager.CreateFruitsThemeRuntime();
            if (themeId == "ocean") return GameManager.CreateOceanThemeRuntime();
            return GameManager.CreatePlanetsThemeRuntime();
        }

        private static void ClearChildren(RectTransform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i);
                child.gameObject.SetActive(false);
                child.SetParent(null, false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
        }
    }
}
