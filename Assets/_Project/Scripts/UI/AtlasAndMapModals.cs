using System;
using CosmosMerge.Audio;
using CosmosMerge.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CosmosMerge.UI
{
    /// <summary>
    /// Builds and refreshes the Level Map (World 1 & World 2) and Cosmic Atlas
    /// (EdTech Encyclopedia) modals shown from the Full-Screen Home Page.
    /// </summary>
    public class AtlasAndMapModals
    {
        private readonly RectTransform _mapPanel;
        private readonly RectTransform _mapContent;
        private readonly RectTransform _atlasPanel;
        private readonly RectTransform _atlasContent;
        private readonly TextMeshProUGUI _atlasHeaderStats;
        private readonly Action<int> _onSelectLevel;
        private readonly Action<string> _onSelectThemeEndless;

        public bool IsAnyOpen => (_mapPanel != null && _mapPanel.gameObject.activeSelf) ||
                                 (_atlasPanel != null && _atlasPanel.gameObject.activeSelf);

        public AtlasAndMapModals(RectTransform root, Action<int> onSelectLevel, Action<string> onSelectThemeEndless)
        {
            _onSelectLevel = onSelectLevel;
            _onSelectThemeEndless = onSelectThemeEndless;

            // 1. Level Map Modal
            _mapPanel = UiKit.CreatePanel(root, "LevelMapModal", Vector2.zero, Vector2.one, Palette.ScrimDark);
            var mapCard = UiKit.CreateNeonBorderPanel(_mapPanel, "MapCard", new Vector2(0.5f, 0.5f),
                new Vector2(960f, 1480f), Palette.SpaceVioletDeep, Palette.NeonCyan, 32);

            UiKit.CreateTmp(mapCard, "MapHeading", "ADVENTURE MAP (20 LEVELS)", 40f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 665f), new Vector2(880f, 60f));
            UiKit.CreateTmp(mapCard, "MapSub", "Complete Level 5 or unlock Fruits to explore World 2!", 24f, FontStyles.Normal, Palette.UiTextMuted,
                new Vector2(0f, 610f), new Vector2(880f, 38f));

            _mapContent = CreateScrollList(mapCard, "MapScroll", new Vector2(0f, -10f), new Vector2(900f, 1100f));

            UiKit.CreateActionButton(mapCard, "CloseMapBtn", "BACK TO HOME", Palette.UiPanelElevated, Palette.UiTextPrimary,
                new Vector2(0f, -650f), new Vector2(420f, 84f), CloseAll, 28f);
            _mapPanel.gameObject.SetActive(false);

            // 2. Cosmic Atlas Modal (EdTech Encyclopedia)
            _atlasPanel = UiKit.CreatePanel(root, "CosmicAtlasModal", Vector2.zero, Vector2.one, Palette.ScrimDark);
            var atlasCard = UiKit.CreateNeonBorderPanel(_atlasPanel, "AtlasCard", new Vector2(0.5f, 0.5f),
                new Vector2(960f, 1480f), Palette.SpaceVioletDeep, Palette.NeonMagenta, 32);

            UiKit.CreateTmp(atlasCard, "AtlasHeading", "COSMIC ATLAS & FUN FACTS", 40f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 665f), new Vector2(880f, 60f));
            _atlasHeaderStats = UiKit.CreateTmp(atlasCard, "AtlasStats", "Discovered: 0 / 22", 26f, FontStyles.Bold, Palette.NeonCyan,
                new Vector2(0f, 610f), new Vector2(880f, 38f));

            _atlasContent = CreateScrollList(atlasCard, "AtlasScroll", new Vector2(0f, -10f), new Vector2(900f, 1100f));

            UiKit.CreateActionButton(atlasCard, "CloseAtlasBtn", "CLOSE ATLAS", Palette.UiPanelElevated, Palette.UiTextPrimary,
                new Vector2(0f, -650f), new Vector2(420f, 84f), CloseAll, 28f);
            _atlasPanel.gameObject.SetActive(false);
        }

        public void OpenLevelMap()
        {
            AudioManager.Instance?.PlayUiClick();
            CloseAllSilent();
            RebuildLevelMap();
            _mapPanel.gameObject.SetActive(true);
        }

        public void OpenCosmicAtlas()
        {
            AudioManager.Instance?.PlayUiClick();
            CloseAllSilent();
            RebuildAtlas();
            _atlasPanel.gameObject.SetActive(true);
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
        }

        private void RebuildLevelMap()
        {
            ClearChildren(_mapContent);
            var gm = GameManager.Instance;
            if (gm == null) return;

            var save = SaveService.Instance;
            int unlocked = save != null ? save.Data.highestUnlockedLevel : 1;
            bool vip = save != null && save.Data.isVipActive;

            var levels = gm.CampaignLevels;
            for (int i = 0; i < levels.Count; i++)
            {
                var lvl = levels[i];
                if (i == 0 || i == 10)
                {
                    AddSectionBanner(_mapContent,
                        i == 0 ? "WORLD 1: SOLAR SYSTEM ADVENTURE (1–10)" : "WORLD 2: TROPICAL FRUITS FIESTA (11–20)",
                        i == 0 ? Palette.NeonCyan : Palette.SuccessMint);
                }

                bool canPlay = vip || lvl.levelNumber <= unlocked;
                int stars = save != null ? save.GetLevelStars(lvl.levelNumber) : 0;

                var row = UiKit.CreateRoundedPanel(_mapContent, $"LvlRow_{lvl.levelNumber}",
                    new Vector2(0.5f, 0.5f), new Vector2(850f, 116f),
                    canPlay ? Palette.UiPanelElevated : Palette.UiPanel, 22);
                var le = row.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = 850f;
                le.preferredHeight = 116f;

                var theme = lvl.themeId == "fruits" ? GameManager.CreateFruitsThemeRuntime() : GameManager.CreatePlanetsThemeRuntime();
                var targetTier = theme.GetTier(lvl.targetTierIndex);
                Sprite targetSp = SpriteFactory.GetTierSprite(theme.themeId, targetTier);
                UnityEngine.Object.Destroy(theme);

                UiKit.CreateIconImage(row, "TargetIcon", targetSp, new Vector2(-360f, 0f), new Vector2(82f, 82f),
                    canPlay ? Color.white : new Color(0.5f, 0.5f, 0.5f, 0.65f));

                UiKit.CreateTmp(row, "Title", $"LEVEL {lvl.levelNumber}: {lvl.levelTitle.ToUpperInvariant()}",
                    26f, FontStyles.Bold, canPlay ? Palette.UiTextPrimary : Palette.UiTextMuted,
                    new Vector2(-45f, 20f), new Vector2(510f, 36f), TextAlignmentOptions.Left);

                string goalLine = $"{lvl.objectiveSummary}  •  +{lvl.coinReward} Coins";
                UiKit.CreateTmp(row, "Sub", goalLine, 21f, FontStyles.Normal, Palette.AccentGold,
                    new Vector2(-45f, -18f), new Vector2(510f, 32f), TextAlignmentOptions.Left);

                string starStr = stars > 0 ? $"{stars}/3 STARS" : (canPlay ? "READY" : "LOCKED");
                UiKit.CreateTmp(row, "Stars", starStr, 22f, FontStyles.Bold,
                    stars > 0 ? Palette.AccentGold : (canPlay ? Palette.SuccessMint : Palette.UiTextMuted),
                    new Vector2(210f, 22f), new Vector2(140f, 34f));

                int capturedLevel = lvl.levelNumber;
                var playBtn = UiKit.CreateActionButton(row, "GoBtn", canPlay ? "PLAY" : "LOCKED",
                    canPlay ? Palette.SuccessMint : Palette.JarWall,
                    canPlay ? Palette.SpaceDeep : Palette.UiTextMuted,
                    new Vector2(335f, -4f), new Vector2(140f, 64f), () =>
                    {
                        if (!canPlay) return;
                        CloseAllSilent();
                        _onSelectLevel?.Invoke(capturedLevel);
                    }, 24f);
                playBtn.interactable = canPlay;
            }

            AddSectionBanner(_mapContent, "SANDBOX: ENDLESS HIGH-SCORE RUNS", Palette.VipPurple);
            var endlessRow = UiKit.CreateRoundedPanel(_mapContent, "EndlessQuickRow",
                new Vector2(0.5f, 0.5f), new Vector2(850f, 108f), Palette.UiPanelElevated, 22);
            endlessRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 108f;

            UiKit.CreateActionButton(endlessRow, "EndlessPlanets", "ENDLESS: PLANETS", Palette.JarTrim, Palette.UiTextPrimary,
                new Vector2(-205f, 0f), new Vector2(380f, 74f), () =>
                {
                    CloseAllSilent();
                    _onSelectThemeEndless?.Invoke("planets");
                }, 24f);

            UiKit.CreateActionButton(endlessRow, "EndlessFruits", "ENDLESS: FRUITS", Palette.VipPurple, Palette.UiTextPrimary,
                new Vector2(205f, 0f), new Vector2(380f, 74f), () =>
                {
                    CloseAllSilent();
                    _onSelectThemeEndless?.Invoke("fruits");
                }, 24f);
        }

        private void RebuildAtlas()
        {
            ClearChildren(_atlasContent);
            var save = SaveService.Instance;
            int discoveredCount = 0;
            int totalCount = 0;

            var planets = GameManager.CreatePlanetsThemeRuntime();
            var fruits = GameManager.CreateFruitsThemeRuntime();
            ThemeConfig[] packs = { planets, fruits };

            foreach (var pack in packs)
            {
                AddSectionBanner(_atlasContent, pack.themeTitle.ToUpperInvariant(),
                    pack.themeId == "planets" ? Palette.NeonCyan : Palette.SuccessMint);

                for (int i = 0; i < pack.tiers.Count; i++)
                {
                    totalCount++;
                    var tier = pack.tiers[i];
                    string key = $"{pack.themeId}:{tier.tierIndex}";
                    bool unlocked = i <= 1 || (save != null && save.Data.discoveredTiers.Contains(key));
                    if (unlocked) discoveredCount++;

                    var card = UiKit.CreateRoundedPanel(_atlasContent, $"Atlas_{key}",
                        new Vector2(0.5f, 0.5f), new Vector2(850f, 128f),
                        unlocked ? Palette.UiPanelElevated : Palette.UiPanel, 22);
                    card.gameObject.AddComponent<LayoutElement>().preferredHeight = 128f;

                    Sprite sp = SpriteFactory.GetTierSprite(pack.themeId, tier);
                    UiKit.CreateIconImage(card, "OrbIcon", sp, new Vector2(-355f, 0f), new Vector2(96f, 96f),
                        unlocked ? Color.white : new Color(0.15f, 0.15f, 0.2f, 0.7f));

                    string title = unlocked
                        ? $"#{tier.tierIndex + 1}  {tier.displayName.ToUpperInvariant()}  ({tier.scoreValue} PTS)"
                        : $"#{tier.tierIndex + 1}  ??? (MERGE TO DISCOVER)";
                    UiKit.CreateTmp(card, "Name", title, 25f, FontStyles.Bold,
                        unlocked ? Palette.AccentGold : Palette.UiTextMuted,
                        new Vector2(40f, 34f), new Vector2(670f, 34f), TextAlignmentOptions.Left);

                    string fact = unlocked ? tier.funFact : "Merge two identical orbs of the previous tier to reveal this cosmic secret!";
                    var factTmp = UiKit.CreateTmp(card, "Fact", fact, 21f, FontStyles.Normal,
                        unlocked ? Palette.UiTextPrimary : Palette.UiTextMuted,
                        new Vector2(40f, -18f), new Vector2(670f, 68f), TextAlignmentOptions.Left);
                    factTmp.textWrappingMode = TextWrappingModes.Normal;
                }
            }

            UnityEngine.Object.Destroy(planets);
            UnityEngine.Object.Destroy(fruits);

            if (_atlasHeaderStats != null)
                _atlasHeaderStats.text = $"DISCOVERED: {discoveredCount} / {totalCount}  •  LEARN AS YOU MERGE!";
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
            vlg.spacing = 14f;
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
            rt.sizeDelta = new Vector2(850f, 48f);
            rt.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
            UiKit.CreateTmp(rt, "Label", text, 24f, FontStyles.Bold, color, Vector2.zero, new Vector2(840f, 44f));
        }

        private static void ClearChildren(RectTransform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(parent.GetChild(i).gameObject);
        }
    }
}
