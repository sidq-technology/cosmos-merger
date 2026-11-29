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
    /// and Achievements / Leaderboard Hall of Fame modals.
    /// </summary>
    public class AtlasAndMapModals
    {
        private readonly RectTransform _mapPanel;
        private readonly RectTransform _mapContent;
        private readonly RectTransform _atlasPanel;
        private readonly RectTransform _atlasContent;
        private readonly TextMeshProUGUI _atlasHeaderStats;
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
            _mapPanel = UiKit.CreatePanel(root, "LevelMapModal", Vector2.zero, Vector2.one, Palette.ScrimDark);
            var mapCard = UiKit.CreateNeonBorderPanel(_mapPanel, "MapCard", new Vector2(0.5f, 0.5f),
                new Vector2(960f, 1500f), Palette.SpaceVioletDeep, Palette.NeonCyan, 32);

            UiKit.CreateTmp(mapCard, "MapHeading", "ADVENTURE MAP (30 LEVELS)", 40f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 675f), new Vector2(880f, 60f));
            UiKit.CreateTmp(mapCard, "MapSub", "Solar System (1-10) • Fruits (11-20) • Deep Ocean (21-30)", 23f, FontStyles.Normal, Palette.UiTextMuted,
                new Vector2(0f, 620f), new Vector2(880f, 38f));

            _mapContent = CreateScrollList(mapCard, "MapScroll", new Vector2(0f, -10f), new Vector2(900f, 1120f));

            UiKit.CreateActionButton(mapCard, "CloseMapBtn", "BACK TO HOME", Palette.UiPanelElevated, Palette.UiTextPrimary,
                new Vector2(0f, -660f), new Vector2(420f, 84f), CloseAll, 28f);
            _mapPanel.gameObject.SetActive(false);

            // 2. Cosmic Atlas Modal (EdTech Encyclopedia across all 3 Worlds)
            _atlasPanel = UiKit.CreatePanel(root, "CosmicAtlasModal", Vector2.zero, Vector2.one, Palette.ScrimDark);
            var atlasCard = UiKit.CreateNeonBorderPanel(_atlasPanel, "AtlasCard", new Vector2(0.5f, 0.5f),
                new Vector2(960f, 1500f), Palette.SpaceVioletDeep, Palette.NeonMagenta, 32);

            UiKit.CreateTmp(atlasCard, "AtlasHeading", "COSMIC ATLAS & FUN FACTS", 40f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 675f), new Vector2(880f, 60f));
            _atlasHeaderStats = UiKit.CreateTmp(atlasCard, "AtlasStats", "Discovered: 0 / 33", 25f, FontStyles.Bold, Palette.NeonCyan,
                new Vector2(0f, 620f), new Vector2(880f, 38f));

            _atlasContent = CreateScrollList(atlasCard, "AtlasScroll", new Vector2(0f, -10f), new Vector2(900f, 1120f));

            UiKit.CreateActionButton(atlasCard, "CloseAtlasBtn", "CLOSE ATLAS", Palette.UiPanelElevated, Palette.UiTextPrimary,
                new Vector2(0f, -660f), new Vector2(420f, 84f), CloseAll, 28f);
            _atlasPanel.gameObject.SetActive(false);

            // 3. Trophies & Leaderboard Hall of Fame Modal
            _hallPanel = UiKit.CreatePanel(root, "HallOfFameModal", Vector2.zero, Vector2.one, Palette.ScrimDark);
            var hallCard = UiKit.CreateNeonBorderPanel(_hallPanel, "HallCard", new Vector2(0.5f, 0.5f),
                new Vector2(960f, 1500f), Palette.SpaceVioletDeep, Palette.AccentGold, 32);

            UiKit.CreateTmp(hallCard, "HallHeading", "TROPHIES & LEADERBOARD", 40f, FontStyles.Bold, Palette.AccentGold,
                new Vector2(0f, 675f), new Vector2(880f, 60f));
            UiKit.CreateTmp(hallCard, "HallSub", "Unlock achievements for bonus Coins & climb Endless Ranks!", 23f, FontStyles.Normal, Palette.UiTextMuted,
                new Vector2(0f, 620f), new Vector2(880f, 38f));

            _hallContent = CreateScrollList(hallCard, "HallScroll", new Vector2(0f, -10f), new Vector2(900f, 1120f));

            UiKit.CreateActionButton(hallCard, "CloseHallBtn", "BACK TO HOME", Palette.UiPanelElevated, Palette.UiTextPrimary,
                new Vector2(0f, -660f), new Vector2(420f, 84f), CloseAll, 28f);
            _hallPanel.gameObject.SetActive(false);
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
            bool vip = save != null && save.Data.isVipActive;

            var levels = gm.CampaignLevels;
            for (int i = 0; i < levels.Count; i++)
            {
                var lvl = levels[i];
                if (i == 0)
                    AddSectionBanner(_mapContent, "WORLD 1: SOLAR SYSTEM ADVENTURE (1-10)", Palette.NeonCyan);
                else if (i == 10)
                    AddSectionBanner(_mapContent, "WORLD 2: TROPICAL FRUITS FIESTA (11-20)", Palette.SuccessMint);
                else if (i == 20)
                    AddSectionBanner(_mapContent, "WORLD 3: DEEP OCEAN ODYSSEY (21-30)", Palette.IceBlue);

                bool canPlay = vip || lvl.levelNumber <= unlocked;
                int stars = save != null ? save.GetLevelStars(lvl.levelNumber) : 0;

                var row = UiKit.CreateRoundedPanel(_mapContent, $"LvlRow_{lvl.levelNumber}",
                    new Vector2(0.5f, 0.5f), new Vector2(850f, 116f),
                    canPlay ? Palette.UiPanelElevated : Palette.UiPanel, 22);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 116f;

                var theme = BuildTempTheme(lvl.themeId);
                var targetTier = theme.GetTier(lvl.targetTierIndex);
                Sprite targetSp = lvl.objectiveKind == ObjectiveKind.MeltCryoIce
                    ? SpriteFactory.GetIceCrystalIcon()
                    : SpriteFactory.GetTierSprite(theme.themeId, targetTier);
                UnityEngine.Object.Destroy(theme);

                UiKit.CreateIconImage(row, "TargetIcon", targetSp, new Vector2(-360f, 0f), new Vector2(82f, 82f),
                    canPlay ? (lvl.objectiveKind == ObjectiveKind.MeltCryoIce ? Palette.IceBlue : Color.white) : new Color(0.5f, 0.5f, 0.5f, 0.65f));

                var titleTmp = UiKit.CreateTmp(row, "Title", $"LEVEL {lvl.levelNumber}: {lvl.levelTitle.ToUpperInvariant()}",
                    23f, FontStyles.Bold, canPlay ? Palette.UiTextPrimary : Palette.UiTextMuted,
                    new Vector2(-92f, 22f), new Vector2(416f, 34f), TextAlignmentOptions.Left);
                titleTmp.enableAutoSizing = true;
                titleTmp.fontSizeMin = 17f;
                titleTmp.fontSizeMax = 23f;

                string goalLine = $"{lvl.objectiveSummary}  •  +{lvl.coinReward}C";
                var subTmp = UiKit.CreateTmp(row, "Sub", goalLine, 18f, FontStyles.Normal, Palette.AccentGold,
                    new Vector2(-92f, -20f), new Vector2(416f, 32f), TextAlignmentOptions.Left);
                subTmp.enableAutoSizing = true;
                subTmp.fontSizeMin = 14f;
                subTmp.fontSizeMax = 18f;

                string starStr = stars > 0 ? $"{stars}/3 STARS" : (canPlay ? "READY" : "LOCKED");
                UiKit.CreateTmp(row, "Stars", starStr, 20f, FontStyles.Bold,
                    stars > 0 ? Palette.AccentGold : (canPlay ? Palette.SuccessMint : Palette.UiTextMuted),
                    new Vector2(198f, 24f), new Vector2(148f, 30f));

                string modeTag = lvl.playStyle == LevelPlayStyle.TimerRush
                    ? $"{Mathf.CeilToInt(lvl.timeLimitSeconds)}s RUSH"
                    : (lvl.playStyle == LevelPlayStyle.BossFinale
                        ? $"BOSS • {lvl.maxDrops}D"
                        : (lvl.maxDrops > 0 ? $"{lvl.maxDrops} DROPS" : "RELAXED"));
                Color tagCol = lvl.playStyle == LevelPlayStyle.TimerRush
                    ? Palette.DangerRed
                    : (lvl.playStyle == LevelPlayStyle.BossFinale ? Palette.VipPurple : (lvl.maxDrops > 0 ? Palette.NeonCyan : Palette.SuccessMint));
                var tagPill = UiKit.CreateRoundedPanel(row, "ModeTag", new Vector2(0.5f, 0.5f), new Vector2(136f, 28f), tagCol, 12);
                tagPill.anchoredPosition = new Vector2(198f, -20f);
                UiKit.CreateTmp(tagPill, "ModeTxt", modeTag, 16f, FontStyles.Bold,
                    lvl.playStyle == LevelPlayStyle.TimerRush || lvl.playStyle == LevelPlayStyle.BossFinale ? Color.white : Palette.SpaceDeep,
                    Vector2.zero, new Vector2(128f, 24f));

                int capturedLevel = lvl.levelNumber;
                var playBtn = UiKit.CreateActionButton(row, "GoBtn", canPlay ? "PLAY" : "LOCKED",
                    canPlay ? Palette.SuccessMint : Palette.JarWall,
                    canPlay ? Palette.SpaceDeep : Palette.UiTextMuted,
                    new Vector2(335f, -4f), new Vector2(140f, 64f), () =>
                    {
                        if (!canPlay) return;
                        CloseAllSilent();
                        _onSelectLevel?.Invoke(capturedLevel);
                    }, 23f);
                playBtn.interactable = canPlay;
            }

            AddSectionBanner(_mapContent, "SANDBOX: ENDLESS HIGH-SCORE RUNS", Palette.VipPurple);
            AddEndlessUnlockRow("planets", "ENDLESS: PLANETS", Palette.JarTrim);
            AddEndlessUnlockRow("fruits", "ENDLESS: FRUITS", Palette.VipPurple);
            AddEndlessUnlockRow("ocean", "ENDLESS: OCEAN", Palette.NeonCyan);
        }

        private void AddEndlessUnlockRow(string themeId, string title, Color btnColor)
        {
            var save = SaveService.Instance;
            bool unlocked = save == null || save.IsThemeUnlocked(themeId);
            string label = unlocked ? title : $"{title} (AD / VIP)";

            var row = UiKit.CreateRoundedPanel(_mapContent, $"EndlessRow_{themeId}",
                new Vector2(0.5f, 0.5f), new Vector2(850f, 92f), Palette.UiPanelElevated, 20);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 92f;

            UiKit.CreateActionButton(row, $"Endless_{themeId}", label, btnColor, Palette.UiTextPrimary,
                Vector2.zero, new Vector2(780f, 68f), () =>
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
            var ocean = GameManager.CreateOceanThemeRuntime();
            ThemeConfig[] packs = { planets, fruits, ocean };

            foreach (var pack in packs)
            {
                Color hdrCol = pack.themeId == "planets"
                    ? Palette.NeonCyan
                    : (pack.themeId == "fruits" ? Palette.SuccessMint : Palette.IceBlue);
                AddSectionBanner(_atlasContent, pack.themeTitle.ToUpperInvariant(), hdrCol);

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

                    string fact = unlocked ? tier.funFact : "Merge two identical orbs of the previous tier to reveal this fact!";
                    var factTmp = UiKit.CreateTmp(card, "Fact", fact, 21f, FontStyles.Normal,
                        unlocked ? Palette.UiTextPrimary : Palette.UiTextMuted,
                        new Vector2(40f, -18f), new Vector2(670f, 68f), TextAlignmentOptions.Left);
                    factTmp.textWrappingMode = TextWrappingModes.Normal;
                }
            }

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

            AddSectionBanner(_hallContent, "ACHIEVEMENTS (COINS REWARDS)", Palette.AccentGold);
            var all = svc.AllAchievements;
            for (int i = 0; i < all.Count; i++)
            {
                var a = all[i];
                bool unlocked = save != null && save.HasAchievement(a.id);
                var row = UiKit.CreateRoundedPanel(_hallContent, $"Ach_{a.id}",
                    new Vector2(0.5f, 0.5f), new Vector2(850f, 96f),
                    unlocked ? Palette.UiPanelElevated : Palette.UiPanel, 20);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 96f;

                UiKit.CreateIconImage(row, "AchStar", SpriteFactory.GetStarSprite(), new Vector2(-365f, 0f), new Vector2(56f, 56f),
                    unlocked ? Palette.AccentGold : new Color(0.3f, 0.3f, 0.4f, 0.45f));

                UiKit.CreateTmp(row, "AchTitle", a.title.ToUpperInvariant(), 24f, FontStyles.Bold,
                    unlocked ? Palette.UiTextPrimary : Palette.UiTextMuted,
                    new Vector2(-35f, 16f), new Vector2(530f, 32f), TextAlignmentOptions.Left);
                UiKit.CreateTmp(row, "AchDesc", a.description, 20f, FontStyles.Normal, Palette.UiTextMuted,
                    new Vector2(-35f, -18f), new Vector2(530f, 28f), TextAlignmentOptions.Left);

                UiKit.CreateTmp(row, "AchStatus", unlocked ? "UNLOCKED" : $"+{a.rewardCoins} C",
                    22f, FontStyles.Bold, unlocked ? Palette.SuccessMint : Palette.AccentGold,
                    new Vector2(315f, 0f), new Vector2(180f, 40f));
            }

            string activeTheme = GameManager.Instance != null && GameManager.Instance.ActiveTheme != null
                ? GameManager.Instance.ActiveTheme.themeId
                : "planets";
            AddSectionBanner(_hallContent, $"ENDLESS LEADERBOARD ({activeTheme.ToUpperInvariant()})", Palette.NeonCyan);

            var board = svc.GetLeaderboardForTheme(activeTheme);
            for (int i = 0; i < board.Count; i++)
            {
                var entry = board[i];
                var row = UiKit.CreateRoundedPanel(_hallContent, $"Rank_{entry.rank}",
                    new Vector2(0.5f, 0.5f), new Vector2(850f, 76f),
                    entry.isLocalPlayer ? Palette.JarTrim : Palette.UiPanel, 18);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 76f;

                UiKit.CreateTmp(row, "Pos", $"#{entry.rank}", 26f, FontStyles.Bold,
                    entry.rank <= 3 ? Palette.AccentGold : Palette.UiTextMuted,
                    new Vector2(-360f, 0f), new Vector2(80f, 40f));
                UiKit.CreateTmp(row, "Player", entry.playerName, 25f, FontStyles.Bold,
                    entry.isLocalPlayer ? Palette.UiTextPrimary : Palette.UiTextMuted,
                    new Vector2(-20f, 0f), new Vector2(480f, 40f), TextAlignmentOptions.Left);
                UiKit.CreateTmp(row, "Pts", $"{entry.score} PTS", 26f, FontStyles.Bold, Palette.SuccessMint,
                    new Vector2(305f, 0f), new Vector2(200f, 40f));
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
            UiKit.CreateTmp(rt, "Label", text, 23f, FontStyles.Bold, color, Vector2.zero, new Vector2(840f, 44f));
        }

        private static void ClearChildren(RectTransform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(parent.GetChild(i).gameObject);
        }
    }
}
