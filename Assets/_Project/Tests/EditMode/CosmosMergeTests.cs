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
            Assert.AreEqual(0, data.selectedMusicTrack);
            Assert.AreEqual(3, CosmosMerge.Audio.AudioManager.MusicTrackNames.Length);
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
                    Assert.GreaterOrEqual(lvl.targetTierIndex, 8, $"L{lvl.levelNumber} Boss must target >= Tier 8");
                    Assert.LessOrEqual(lvl.targetTierIndex, 10);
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
            Assert.IsNotNull(SpriteFactory.GetPauseIcon());
            Assert.IsNotNull(SpriteFactory.GetCloseIcon());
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

        [Test]
        public void CampaignLevels_AllThirtyPassMassBudgetAndDropSimulation()
        {
            var failures = CosmosMerge.Editor.ReleaseBuildTools.FindMassBudgetFailures();
            Assert.IsEmpty(failures, string.Join("\n", failures));

            var levels = LevelConfig.BuildDefaultCampaignLevels();
            foreach (var lvl in levels)
            {
                if (lvl.maxDrops <= 0) continue;
                int req = LevelConfig.RequiredMassForLevel(lvl);
                var (minDrop, maxDrop) = LevelConfig.GetDropTierRange(lvl);
                Assert.GreaterOrEqual(maxDrop, minDrop);

                // Deterministic Monte Carlo across 200 seeds: average obtainable mass must beat requirement
                var rng = new System.Random(1000 + lvl.levelNumber);
                long totalSimMass = 0;
                const int trials = 200;
                for (int t = 0; t < trials; t++)
                {
                    int runMass = LevelConfig.PreSpawnMass(lvl);
                    for (int d = 0; d < lvl.maxDrops; d++)
                        runMass += LevelConfig.MassOfTier(rng.Next(minDrop, maxDrop + 1));
                    totalSimMass += runMass;
                }
                double avgSimMass = totalSimMass / (double)trials;
                Assert.Greater(avgSimMass, req, $"L{lvl.levelNumber} simulated average mass {avgSimMass:F1} <= required {req}");
            }
        }

        [Test]
        public void MergeConservation_MassDoublesAcrossAllTiers()
        {
            for (int tier = 0; tier < 10; tier++)
            {
                int mBefore = LevelConfig.MassOfTier(tier) + LevelConfig.MassOfTier(tier);
                int mAfter = LevelConfig.MassOfTier(tier + 1);
                Assert.AreEqual(mBefore, mAfter, $"Tier {tier} -> {tier + 1} violated mass conservation");
            }
        }

        [Test]
        public void Economy_FirstClearRewardOnly_ZeroCoinsOnReplayOrGameOver()
        {
            var go = new UnityEngine.GameObject("TestSave");
            var gmGo = new UnityEngine.GameObject("TestGM");
            try
            {
                var save = go.AddComponent<SaveService>();
                save.InitializeForTests();
                save.ResetAllProgress();
                int startCoins = save.Data.coins;

                int firstAward = save.RecordLevelWin(1, 3, 50);
                Assert.AreEqual(50, firstAward);
                Assert.AreEqual(startCoins + 50, save.Data.coins);

                int replayAward = save.RecordLevelWin(1, 3, 50);
                Assert.AreEqual(0, replayAward);
                Assert.AreEqual(startCoins + 50, save.Data.coins);

                // Failure via GameManager.TriggerGameOver must grant 0 coins
                var gm = gmGo.AddComponent<GameManager>();
                gm.InitializeForTests();
                gm.StartLevel(1);
                gm.AddScore(500);
                int coinsBeforeLoss = save.Data.coins;
                gm.TriggerGameOver();
                Assert.AreEqual(GameState.Ended, gm.State);
                Assert.AreEqual(coinsBeforeLoss, save.Data.coins, "Game over must not pay coins");
                gm.ReturnToTitle();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gmGo);
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void DualTargetObjective_RequiresBothPrimaryAndSecondary()
        {
            var gmGo = new UnityEngine.GameObject("TestGM_Dual");
            try
            {
                var gm = gmGo.AddComponent<GameManager>();
                gm.InitializeForTests();
                gm.StartLevel(8); // DualTarget: Saturn (Tier 8 x 1) + Mars (Tier 3 x 2)

                Assert.IsFalse(gm.IsCurrentObjectiveComplete());
                gm.SetObjectiveProgressForTests(1, 0);
                Assert.IsFalse(gm.IsCurrentObjectiveComplete(), "DualTarget must NOT be complete while secondary target is unmet");

                gm.SetObjectiveProgressForTests(1, 2);
                Assert.IsTrue(gm.IsCurrentObjectiveComplete(), "DualTarget should complete only when BOTH primary and secondary are met");
                gm.ReturnToTitle();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gmGo);
            }
        }

        [Test]
        public void PowerUpController_ZeroValidBlackHoleTargetsDoesNotSpendCoins()
        {
            var saveGo = new UnityEngine.GameObject("TestSave_PU");
            var gmGo = new UnityEngine.GameObject("TestGM_PU");
            var puGo = new UnityEngine.GameObject("TestPU");
            try
            {
                var save = saveGo.AddComponent<SaveService>();
                save.InitializeForTests();
                save.ResetAllProgress();
                int initialCoins = save.Data.coins;

                var gm = gmGo.AddComponent<GameManager>();
                gm.InitializeForTests();
                gm.StartLevel(6); // Level 6 has frozen orbs

                var pu = puGo.AddComponent<CosmosMerge.Gameplay.PowerUpController>();

                // Clear non-frozen orbs so only frozen orbs remain in jar
                var active = gm.ActiveItems;
                for (int i = active.Count - 1; i >= 0; i--)
                {
                    if (!active[i].IsFrozen)
                    {
                        var item = active[i];
                        gm.RemoveItem(item);
                        UnityEngine.Object.DestroyImmediate(item.gameObject);
                    }
                }

                Assert.IsFalse(pu.CanExecuteNow(CosmosMerge.Gameplay.PowerUpKind.BlackHoleClear));
                bool executed = true;
                pu.RequestPowerUp(CosmosMerge.Gameplay.PowerUpKind.BlackHoleClear, ok => executed = ok);
                Assert.IsFalse(executed);
                Assert.AreEqual(initialCoins, save.Data.coins, "Failed/no-target Black Hole must never consume coins");
                gm.ReturnToTitle();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(puGo);
                UnityEngine.Object.DestroyImmediate(gmGo);
                UnityEngine.Object.DestroyImmediate(saveGo);
            }
        }

        [Test]
        public void VipEntitlement_RespectsExpiryAndGraceWindow()
        {
            var go = new UnityEngine.GameObject("TestSave_VIP");
            try
            {
                var save = go.AddComponent<SaveService>();
                save.InitializeForTests();
                save.ResetAllProgress();

                long expiry = new System.DateTime(2026, 6, 1, 0, 0, 0, System.DateTimeKind.Utc).Ticks;
                save.SetVipActive(true, expiry);

                // Active before expiry
                Assert.IsTrue(save.IsVipActiveNow(expiry - System.TimeSpan.FromDays(1).Ticks));
                // Active within 48h grace window
                Assert.IsTrue(save.IsVipActiveNow(expiry + System.TimeSpan.FromHours(24).Ticks));
                // Expired past 48h grace window
                Assert.IsFalse(save.IsVipActiveNow(expiry + System.TimeSpan.FromHours(49).Ticks));
                Assert.IsFalse(save.Data.isVipActive);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void CloudSaveMerge_PreservesAllFieldsIncludingStarsAchievementsAndOceanScore()
        {
            var local = new PlayerProgressData
            {
                schemaVersion = 1,
                bestScorePlanets = 1200,
                bestScoreOcean = 500,
                coins = 200,
                highestUnlockedLevel = 6,
                levelStars = new System.Collections.Generic.List<int> { 3, 2, 1 },
                lastDailyClaimUtcTicks = 1000
            };
            local.unlockedAchievements.Add("first_merge");

            var cloud = new PlayerProgressData
            {
                schemaVersion = 2,
                bestScorePlanets = 900,
                bestScoreOcean = 2400,
                bestScoreFruits = 1800,
                coins = 350,
                highestUnlockedLevel = 14,
                claimedStarChests = 2,
                levelsCompletedTotal = 18,
                hasCompletedFirstDropTutorial = true,
                hasAcceptedPrivacyAndAgeGate = true,
                lastDailyClaimUtcTicks = 99999,
                levelStars = new System.Collections.Generic.List<int> { 2, 3, 3, 2 }
            };
            cloud.unlockedAchievements.Add("mars_explorer");
            cloud.coinRewardClaimedLevels.Add(14);

            SaveService.MergeCloudProgress(local, cloud);

            Assert.AreEqual(2, local.schemaVersion);
            Assert.AreEqual(1200, local.bestScorePlanets);
            Assert.AreEqual(2400, local.bestScoreOcean);
            Assert.AreEqual(1800, local.bestScoreFruits);
            Assert.AreEqual(350, local.coins);
            Assert.AreEqual(14, local.highestUnlockedLevel);
            Assert.AreEqual(2, local.claimedStarChests);
            Assert.AreEqual(18, local.levelsCompletedTotal);
            Assert.IsTrue(local.hasCompletedFirstDropTutorial);
            Assert.IsTrue(local.hasAcceptedPrivacyAndAgeGate);
            Assert.AreEqual(99999, local.lastDailyClaimUtcTicks);
            Assert.AreEqual(3, local.levelStars[0]);
            Assert.AreEqual(3, local.levelStars[1]);
            Assert.AreEqual(3, local.levelStars[2]);
            Assert.AreEqual(2, local.levelStars[3]);
            Assert.Contains("first_merge", local.unlockedAchievements);
            Assert.Contains("mars_explorer", local.unlockedAchievements);
            Assert.Contains(14, local.coinRewardClaimedLevels);
            Assert.Contains(1, local.coinRewardClaimedLevels); // Migrated from v1 starred L1
        }

        [Test]
        public void ReleaseManifestPatcher_EnforcesAllowBackupFalse()
        {
            string raw = "<manifest><application android:allowBackup=\"true\" android:label=\"App\"/></manifest>";
            string patched = CosmosMerge.Editor.ReleaseBuildTools.PatchAllowBackupFalse(raw);
            Assert.IsTrue(patched.Contains("android:allowBackup=\"false\""));
            Assert.IsFalse(patched.Contains("android:allowBackup=\"true\""));

            string rawMissing = "<manifest><application android:label=\"App\"/></manifest>";
            string patchedMissing = CosmosMerge.Editor.ReleaseBuildTools.PatchAllowBackupFalse(rawMissing);
            Assert.IsTrue(patchedMissing.Contains("android:allowBackup=\"false\""));
        }

        [Test]
        public void DangerLine_TriggersAtFullVisualRadius()
        {
            Assert.IsFalse(CosmosMerge.Gameplay.DangerLineDetector.IsItemOverDangerLine(2.0f, 0.50f, 2.65f));
            Assert.IsTrue(CosmosMerge.Gameplay.DangerLineDetector.IsItemOverDangerLine(2.20f, 0.50f, 2.65f),
                "Orb whose top edge (2.20 + 0.50 = 2.70) crosses 2.65 must trigger danger line");
        }

        [Test]
        public void HudObjectiveFormatter_CoversSingleCryoAndDualTargets()
        {
            var planets = GameManager.CreatePlanetsThemeRuntime();
            try
            {
                var single = new LevelConfig
                {
                    objectiveKind = ObjectiveKind.CreateTarget,
                    targetTierIndex = 4,
                    targetCount = 1
                };
                Assert.AreEqual($"{planets.GetTier(4).displayName} 0/1",
                    CosmosMerge.UI.GameShellUI.FormatObjectiveText(single, planets, 0, 0));

                var dual = new LevelConfig
                {
                    objectiveKind = ObjectiveKind.DualTarget,
                    targetTierIndex = 3,
                    targetCount = 1,
                    secondaryTierIndex = 1,
                    secondaryTargetCount = 2
                };
                Assert.AreEqual($"{planets.GetTier(3).displayName} 1/1  •  {planets.GetTier(1).displayName} 1/2",
                    CosmosMerge.UI.GameShellUI.FormatObjectiveText(dual, planets, 1, 1));

                var cryo = new LevelConfig
                {
                    objectiveKind = ObjectiveKind.MeltCryoIce,
                    targetCount = 3
                };
                Assert.AreEqual("Melt Ice 2/3", CosmosMerge.UI.GameShellUI.FormatObjectiveText(cryo, planets, 2, 0));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(planets);
            }
        }

        [Test]
        public void ReducedMotion_PersistsAndMergesAcrossDevices()
        {
            var go = new UnityEngine.GameObject("TestSave_Motion");
            try
            {
                var save = go.AddComponent<SaveService>();
                save.InitializeForTests();
                save.ResetAllProgress();
                Assert.IsFalse(save.Data.reducedMotion);

                save.SetReducedMotion(true);
                Assert.IsTrue(save.Data.reducedMotion);

                var local = new PlayerProgressData { schemaVersion = 2, reducedMotion = false };
                var cloud = new PlayerProgressData { schemaVersion = 2, reducedMotion = true };
                SaveService.MergeCloudProgress(local, cloud);
                Assert.IsTrue(local.reducedMotion);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void SafeAreaAndMapScroll_HandleMultiAspectScreens()
        {
            // 20:9 tall phone with top cutout (120px) + bottom gesture bar (84px)
            var (minTall, maxTall) = CosmosMerge.UI.SafeAreaFitter.ComputeSafeAnchors(new UnityEngine.Rect(0f, 84f, 1080f, 2196f), 1080, 2400);
            Assert.AreEqual(0.035f, minTall.y, 0.001f);
            Assert.AreEqual(0.95f, maxTall.y, 0.001f);

            // 4:3 tablet full-bleed
            var (minTab, maxTab) = CosmosMerge.UI.SafeAreaFitter.ComputeSafeAnchors(new UnityEngine.Rect(0f, 0f, 1536f, 2048f), 1536, 2048);
            Assert.AreEqual(0f, minTab.y, 0.001f);
            Assert.AreEqual(1f, maxTab.y, 0.001f);

            // Auto-scroll keeps early levels near top (1.0) and mid/late levels scrolled further down (<0.6)
            float topNorm = CosmosMerge.UI.AtlasAndMapModals.ComputeMapScrollNormalizedPosition(1, 30);
            float midNorm = CosmosMerge.UI.AtlasAndMapModals.ComputeMapScrollNormalizedPosition(15, 30);
            float endNorm = CosmosMerge.UI.AtlasAndMapModals.ComputeMapScrollNormalizedPosition(30, 30);
            Assert.AreEqual(1f, topNorm, 0.001f);
            Assert.Less(midNorm, topNorm);
            Assert.AreEqual(0f, endNorm, 0.001f);
        }

        [Test]
        public void Loc_ProvidesStringsAndLegalUrls()
        {
            Assert.IsFalse(string.IsNullOrEmpty(Loc.PrivacyPolicyUrl));
            Assert.IsFalse(string.IsNullOrEmpty(Loc.TermsOfServiceUrl));
            Assert.AreEqual("SETTINGS", Loc.Get("settings.title"));
            Assert.AreEqual("PLAY LEVEL 8", Loc.Format("home.play_level", 8));
        }

        [Test]
        public void Accessibility_TierBadgesAndLargeTextPersistAndMerge()
        {
            var go = new UnityEngine.GameObject("TestSave_Access");
            try
            {
                var save = go.AddComponent<SaveService>();
                save.InitializeForTests();
                save.ResetAllProgress();

                Assert.IsFalse(save.Data.colorblindTierBadges);
                Assert.IsFalse(save.Data.largeText);
                Assert.AreEqual(1f, CosmosMerge.UI.UiKit.GetTextScaleFactor(), 0.001f);

                save.SetColorblindTierBadges(true);
                save.SetLargeText(true);
                Assert.IsTrue(save.Data.colorblindTierBadges);
                Assert.IsTrue(save.Data.largeText);
                Assert.Greater(CosmosMerge.UI.UiKit.GetTextScaleFactor(), 1.05f);

                var local = new PlayerProgressData { schemaVersion = 2 };
                var cloud = new PlayerProgressData { schemaVersion = 2, colorblindTierBadges = true, largeText = true };
                SaveService.MergeCloudProgress(local, cloud);
                Assert.IsTrue(local.colorblindTierBadges);
                Assert.IsTrue(local.largeText);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
