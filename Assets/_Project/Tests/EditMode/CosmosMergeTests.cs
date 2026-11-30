using NUnit.Framework;
using CosmosMerge.Core;
using CosmosMerge.Monetization;

namespace CosmosMerge.Tests
{
    public class CosmosMergeTests
    {
        [Test]
        public void PlanetsTheme_HasElevenAscendingTiersWithFacts()
        {
            var theme = GameManager.CreatePlanetsThemeRuntime();
            Assert.AreEqual("planets", theme.themeId);
            Assert.IsTrue(theme.unlockedByDefault);
            Assert.AreEqual(11, theme.tiers.Count);

            float prevRadius = 0f;
            int prevScore = 0;
            for (int i = 0; i < theme.tiers.Count; i++)
            {
                var t = theme.tiers[i];
                Assert.AreEqual(i, t.tierIndex);
                Assert.Greater(t.radius, prevRadius, $"Tier {i} radius must increase");
                Assert.Greater(t.scoreValue, prevScore, $"Tier {i} score must increase");
                Assert.IsFalse(string.IsNullOrWhiteSpace(t.displayName));
                Assert.IsFalse(string.IsNullOrWhiteSpace(t.funFact));
                prevRadius = t.radius;
                prevScore = t.scoreValue;
            }
            UnityEngine.Object.DestroyImmediate(theme);
        }

        [Test]
        public void FruitsTheme_HasElevenAscendingTiersWithFacts()
        {
            var theme = GameManager.CreateFruitsThemeRuntime();
            Assert.AreEqual("fruits", theme.themeId);
            Assert.IsFalse(theme.unlockedByDefault);
            Assert.AreEqual(11, theme.tiers.Count);

            float prevRadius = 0f;
            for (int i = 0; i < theme.tiers.Count; i++)
            {
                var t = theme.tiers[i];
                Assert.Greater(t.radius, prevRadius);
                Assert.IsFalse(string.IsNullOrWhiteSpace(t.funFact));
                prevRadius = t.radius;
            }
            UnityEngine.Object.DestroyImmediate(theme);
        }

        [Test]
        public void EaseCurves_ReturnExactEndpoints()
        {
            Assert.AreEqual(0f, Ease.OutCubic(0f), 0.001f);
            Assert.AreEqual(1f, Ease.OutCubic(1f), 0.001f);
            Assert.AreEqual(0f, Ease.OutBack(0f), 0.001f);
            Assert.AreEqual(1f, Ease.OutBack(1f), 0.001f);
            Assert.AreEqual(0f, Ease.OutElastic(0f), 0.001f);
            Assert.AreEqual(1f, Ease.OutElastic(1f), 0.001f);
        }

        [Test]
        public void PlayerProgressDefaults_AreValid()
        {
            var data = new PlayerProgressData();
            Assert.AreEqual("planets", data.activeThemeId);
            Assert.Contains("planets", data.unlockedThemes);
            Assert.IsFalse(data.isVipActive);
            Assert.Greater(data.shakeCharges, 0);
            Assert.Greater(data.popCharges, 0);
            Assert.GreaterOrEqual(data.coins, 150);
            Assert.AreEqual(1, data.highestUnlockedLevel);
            Assert.IsTrue(data.hapticsEnabled);
            Assert.AreEqual(0, data.levelsCompletedTotal);
            Assert.AreEqual("vip_monthly_pass", SubscriptionService.VipMonthlyProductId);
        }

        [Test]
        public void LevelCompleteAdPacing_MatchesThirdThenEverySecondWin()
        {
            Assert.IsFalse(MonetizationCoordinator.ShouldShowLevelCompleteInterstitial(0));
            Assert.IsFalse(MonetizationCoordinator.ShouldShowLevelCompleteInterstitial(1));
            Assert.IsFalse(MonetizationCoordinator.ShouldShowLevelCompleteInterstitial(2));
            Assert.IsTrue(MonetizationCoordinator.ShouldShowLevelCompleteInterstitial(3));
            Assert.IsFalse(MonetizationCoordinator.ShouldShowLevelCompleteInterstitial(4));
            Assert.IsTrue(MonetizationCoordinator.ShouldShowLevelCompleteInterstitial(5));
            Assert.IsFalse(MonetizationCoordinator.ShouldShowLevelCompleteInterstitial(6));
            Assert.IsTrue(MonetizationCoordinator.ShouldShowLevelCompleteInterstitial(7));
        }

        [Test]
        public void OceanTheme_HasElevenAscendingTiersWithFacts()
        {
            var theme = GameManager.CreateOceanThemeRuntime();
            Assert.AreEqual("ocean", theme.themeId);
            Assert.IsFalse(theme.unlockedByDefault);
            Assert.AreEqual(11, theme.tiers.Count);

            float prevRadius = 0f;
            for (int i = 0; i < theme.tiers.Count; i++)
            {
                var t = theme.tiers[i];
                Assert.Greater(t.radius, prevRadius);
                Assert.IsFalse(string.IsNullOrWhiteSpace(t.funFact));
                prevRadius = t.radius;
            }
            UnityEngine.Object.DestroyImmediate(theme);
        }

        [Test]
        public void CampaignLevels_HaveThirtyValidLevelsAcrossThreeWorlds()
        {
            var levels = LevelConfig.BuildDefaultCampaignLevels();
            Assert.AreEqual(30, levels.Count);

            for (int i = 0; i < levels.Count; i++)
            {
                var lvl = levels[i];
                Assert.AreEqual(i + 1, lvl.levelNumber);
                Assert.IsFalse(string.IsNullOrWhiteSpace(lvl.levelTitle));
                Assert.IsFalse(string.IsNullOrWhiteSpace(lvl.objectiveSummary));
                Assert.Greater(lvl.coinReward, 0);
                Assert.GreaterOrEqual(lvl.targetTierIndex, 0);
                Assert.LessOrEqual(lvl.targetTierIndex, 10);

                if (lvl.playStyle == LevelPlayStyle.RelaxedOnboarding)
                {
                    Assert.AreEqual(0f, lvl.timeLimitSeconds, 0.01f, $"L{lvl.levelNumber} Relaxed must be timer-free");
                    Assert.AreEqual(0, lvl.maxDrops, $"L{lvl.levelNumber} Relaxed must have unlimited drops");
                }
                else if (lvl.playStyle == LevelPlayStyle.TimerRush)
                {
                    Assert.AreEqual(0, lvl.maxDrops, $"L{lvl.levelNumber} TimerRush must have unlimited drops");
                    Assert.GreaterOrEqual(lvl.timeLimitSeconds, 115f, $"L{lvl.levelNumber} TimerRush must have countdown");
                }
                else if (lvl.playStyle == LevelPlayStyle.BossFinale)
                {
                    Assert.AreEqual(0f, lvl.timeLimitSeconds, 0.01f, $"L{lvl.levelNumber} Boss uses drop limit, not timer");
                    Assert.Greater(lvl.maxDrops, 50, $"L{lvl.levelNumber} Boss must have generous move limit");
                    Assert.AreEqual(10, lvl.targetTierIndex, $"L{lvl.levelNumber} Boss targets top tier");
                }
                else
                {
                    Assert.AreEqual(0f, lvl.timeLimitSeconds, 0.01f, $"L{lvl.levelNumber} ClassicPuzzle stays timer-free");
                    Assert.Greater(lvl.maxDrops, 0, $"L{lvl.levelNumber} ClassicPuzzle must use drop limit");
                }

                if (lvl.objectiveKind == ObjectiveKind.DualTarget)
                {
                    Assert.GreaterOrEqual(lvl.secondaryTierIndex, 0);
                    Assert.Greater(lvl.secondaryTargetCount, 0);
                }

                if (i < 10)
                    Assert.AreEqual("planets", lvl.themeId);
                else if (i < 20)
                    Assert.AreEqual("fruits", lvl.themeId);
                else
                    Assert.AreEqual("ocean", lvl.themeId);
            }

            // Smooth Level 1-5 onboarding guarantees
            Assert.AreEqual(LevelPlayStyle.RelaxedOnboarding, levels[0].playStyle);
            Assert.AreEqual(LevelPlayStyle.RelaxedOnboarding, levels[1].playStyle);
            Assert.AreEqual(LevelPlayStyle.RelaxedOnboarding, levels[2].playStyle);
            Assert.AreEqual(LevelPlayStyle.ClassicPuzzle, levels[3].playStyle);
            Assert.AreEqual(LevelPlayStyle.TimerRush, levels[4].playStyle);
        }

        [Test]
        public void SpriteFactory_GeneratesCrispVectorIconsAndThemeOrbs()
        {
            Assert.IsNotNull(SpriteFactory.GetCoinIcon());
            Assert.IsNotNull(SpriteFactory.GetGiftIcon());
            Assert.IsNotNull(SpriteFactory.GetCrownIcon());
            Assert.IsNotNull(SpriteFactory.GetSpeakerIcon());
            Assert.IsNotNull(SpriteFactory.GetMusicNoteIcon());
            Assert.IsNotNull(SpriteFactory.GetVibrationIcon());
            Assert.IsNotNull(SpriteFactory.GetMapIcon());
            Assert.IsNotNull(SpriteFactory.GetTelescopeIcon());
            Assert.IsNotNull(SpriteFactory.GetTrophyIcon());
            Assert.IsNotNull(SpriteFactory.GetPlayArrowIcon());
            Assert.IsNotNull(SpriteFactory.GetInfinityIcon());
            Assert.IsNotNull(SpriteFactory.GetHomeIcon());
            Assert.IsNotNull(SpriteFactory.GetRefreshIcon());
            Assert.IsNotNull(SpriteFactory.GetLockIcon());
            Assert.IsNotNull(SpriteFactory.GetClockIcon());
            Assert.IsNotNull(SpriteFactory.GetSwapIcon());
            Assert.IsNotNull(SpriteFactory.GetHandPointerIcon());
            Assert.IsNotNull(SpriteFactory.GetSparkleIcon());
            Assert.IsNotNull(SpriteFactory.GetDropOrbIcon());
            Assert.IsNotNull(SpriteFactory.GetChestIcon());
            Assert.IsNotNull(SpriteFactory.GetIceCrystalIcon());
            Assert.IsNotNull(SpriteFactory.GetGlobeGridIcon());
            Assert.IsNotNull(SpriteFactory.GetCheckIcon());
            Assert.IsNotNull(SpriteFactory.GetThinOrbitRingSprite());
            Assert.IsNotNull(SpriteFactory.GetSheenStripSprite());
            Assert.IsNotNull(SpriteFactory.GetGlassPanelSprite("test_glass", UnityEngine.Color.blue, UnityEngine.Color.black, UnityEngine.Color.cyan, UnityEngine.Color.white, 24));
            Assert.IsNotNull(SpriteFactory.GetSoftShadowSprite(32));
            Assert.IsNotNull(SpriteFactory.GetStoneBlockerSprite("planets", 2));
            Assert.IsNotNull(SpriteFactory.GetStoneBlockerSprite("ocean", 1));

            var fruits = GameManager.CreateFruitsThemeRuntime();
            var ocean = GameManager.CreateOceanThemeRuntime();
            for (int i = 0; i <= 10; i++)
            {
                Assert.IsNotNull(SpriteFactory.BuildGlossyFruitSpriteHighRes(fruits.GetTier(i), 64));
                Assert.IsNotNull(SpriteFactory.BuildPbrOceanOrbSpriteHighRes(ocean.GetTier(i), 64));
            }
            UnityEngine.Object.DestroyImmediate(fruits);
            UnityEngine.Object.DestroyImmediate(ocean);
        }
    }
}
