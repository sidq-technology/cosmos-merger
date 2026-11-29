using System;
using System.Collections.Generic;
using UnityEngine;

namespace CosmosMerge.Core
{
    public enum GameMode
    {
        Endless,
        AdventureLevel
    }

    public enum LevelPlayStyle
    {
        RelaxedOnboarding, // No timer, unlimited drops (gentle tutorial & world warm-ups)
        ClassicPuzzle,     // Timer-free, tactical Drop Limit (~65-70% of campaign)
        TimerRush,         // Unlimited drops + Countdown Timer (~25% speed levels)
        BossFinale         // World finale showdown (generous move budget + obstacles)
    }

    public enum ObjectiveKind
    {
        CreateTarget,      // Reach targetTierIndex x targetCount
        DualTarget,        // Reach Primary AND Secondary tier counts
        MeltCryoIce        // Thaw frozenOrbCount cryo orbs in the jar
    }

    [Serializable]
    public class LevelConfig
    {
        public int levelNumber;
        public string worldTitle;
        public string themeId;
        public string levelTitle;
        public string objectiveSummary;
        public LevelPlayStyle playStyle = LevelPlayStyle.ClassicPuzzle;
        public ObjectiveKind objectiveKind = ObjectiveKind.CreateTarget;
        public int targetTierIndex;
        public int targetCount = 1;
        public int secondaryTierIndex = -1;
        public int secondaryTargetCount;
        public int maxDrops; // 0 = unlimited drops
        public float jarWidthScale = 1f;
        public float orbBounciness = 0.16f;
        public float orbGravityScale = 1.45f;
        public float lateralWaveForce;
        public int[] preSpawnTiers;
        public bool hasFrozenOrb;
        public int frozenOrbCount;
        public int stoneBlockerCount;
        public float timeLimitSeconds; // >0 ONLY on TimerRush levels
        public int coinReward = 50;

        /// <summary>
        /// Computes fair countdown seconds strictly for TimerRush levels;
        /// RelaxedOnboarding, ClassicPuzzle, and BossFinale remain timer-free (0s).
        /// </summary>
        public static float ComputeTimeLimitForLevel(LevelConfig lvl)
        {
            if (lvl == null || lvl.playStyle != LevelPlayStyle.TimerRush)
                return 0f;

            float baseSec = 78f + lvl.targetTierIndex * 10f;
            if (lvl.targetCount > 1) baseSec += 20f;
            if (lvl.objectiveKind == ObjectiveKind.DualTarget) baseSec += 15f;
            if (lvl.frozenOrbCount > 0 || lvl.hasFrozenOrb) baseSec += 12f;
            if (lvl.stoneBlockerCount > 0) baseSec += 12f;
            if (lvl.jarWidthScale < 0.95f) baseSec += 12f;
            return Mathf.Clamp(Mathf.Round(baseSec / 5f) * 5f, 115f, 195f);
        }

        private static LevelConfig Create(
            int num, string world, string theme, string title, string summary,
            LevelPlayStyle style, int targetTier, int count = 1, int maxDrops = 0,
            int reward = 60, float bounce = 0.16f, float width = 1f, float gravity = 1.45f,
            float wave = 0f, int[] preSpawn = null, int iceCount = 0, int stoneCount = 0,
            ObjectiveKind objKind = ObjectiveKind.CreateTarget, int secTier = -1, int secCount = 0)
        {
            return new LevelConfig
            {
                levelNumber = num,
                worldTitle = world,
                themeId = theme,
                levelTitle = title,
                objectiveSummary = summary,
                playStyle = style,
                objectiveKind = objKind,
                targetTierIndex = targetTier,
                targetCount = count,
                secondaryTierIndex = secTier,
                secondaryTargetCount = secCount,
                maxDrops = maxDrops,
                orbBounciness = bounce,
                jarWidthScale = width,
                orbGravityScale = gravity,
                lateralWaveForce = wave,
                preSpawnTiers = preSpawn,
                hasFrozenOrb = iceCount > 0,
                frozenOrbCount = iceCount,
                stoneBlockerCount = stoneCount,
                coinReward = reward
            };
        }

        public static List<LevelConfig> BuildDefaultCampaignLevels()
        {
            const string w1 = "Solar System", t1 = "planets";
            const string w2 = "Tropical Fruits", t2 = "fruits";
            const string w3 = "Deep Ocean", t3 = "ocean";

            var list = new List<LevelConfig>
            {
                // --- WORLD 1: SOLAR SYSTEM ADVENTURE (1 - 10) ---
                // Levels 1-5 form a gentle onboarding curve: L1-3 zero limits -> L4 first Drop limit -> L5 first Timer Rush
                Create(1, w1, t1, "First Orbit", "Create 1 Mars",
                    LevelPlayStyle.RelaxedOnboarding, targetTier: 3, reward: 50),
                Create(2, w1, t1, "Blue Marble", "Create 1 Earth",
                    LevelPlayStyle.RelaxedOnboarding, targetTier: 5, reward: 65),
                Create(3, w1, t1, "Chain Orbit", "Create 1 Neptune (Chain Pre-Spawns!)",
                    LevelPlayStyle.RelaxedOnboarding, targetTier: 6, reward: 80, preSpawn: new[] { 0, 1, 1, 2 }),
                Create(4, w1, t1, "Drop Tactician", "Create 1 Neptune in 38 Drops",
                    LevelPlayStyle.ClassicPuzzle, targetTier: 6, maxDrops: 38, reward: 95),
                Create(5, w1, t1, "Cosmic Rush", "Create 1 Uranus Before Time Runs Out!",
                    LevelPlayStyle.TimerRush, targetTier: 7, reward: 120, bounce: 0.22f),
                Create(6, w1, t1, "Cryo Thaw", "Melt 3 Frozen Orbs via Nearby Merges!",
                    LevelPlayStyle.ClassicPuzzle, targetTier: 3, count: 3, maxDrops: 36, reward: 130,
                    preSpawn: new[] { 0, 1 }, iceCount: 3, objKind: ObjectiveKind.MeltCryoIce),
                Create(7, w1, t1, "Twin Rings", "Create 2 Uranus",
                    LevelPlayStyle.ClassicPuzzle, targetTier: 7, count: 2, maxDrops: 44, reward: 145,
                    bounce: 0.24f, preSpawn: new[] { 1, 2 }),
                Create(8, w1, t1, "Meteor Blockade", "Create 1 Saturn + 2 Mars",
                    LevelPlayStyle.ClassicPuzzle, targetTier: 8, count: 1, maxDrops: 46, reward: 165,
                    preSpawn: new[] { 0, 1 }, stoneCount: 2,
                    objKind: ObjectiveKind.DualTarget, secTier: 3, secCount: 2),
                Create(9, w1, t1, "Zero-G Sprint", "Create 1 Jupiter in Low Gravity!",
                    LevelPlayStyle.TimerRush, targetTier: 9, reward: 190, width: 0.90f, gravity: 1.05f, iceCount: 1),
                Create(10, w1, t1, "Solar Crown", "Boss: Forge the Blazing Sun!",
                    LevelPlayStyle.BossFinale, targetTier: 10, maxDrops: 60, reward: 320,
                    preSpawn: new[] { 2, 3, 1 }, iceCount: 1, stoneCount: 1),

                // --- WORLD 2: TROPICAL FRUITS FIESTA (11 - 20) ---
                Create(11, w2, t2, "Berry Start", "Create 1 Tangerine",
                    LevelPlayStyle.RelaxedOnboarding, targetTier: 3, reward: 70),
                Create(12, w2, t2, "Citrus Pair", "Create 1 Kiwi + 2 Strawberry",
                    LevelPlayStyle.ClassicPuzzle, targetTier: 5, count: 1, maxDrops: 38, reward: 95,
                    preSpawn: new[] { 0, 1, 1 }, objKind: ObjectiveKind.DualTarget, secTier: 2, secCount: 2),
                Create(13, w2, t2, "Bouncy Orchard", "Create 1 Peach in 38 Drops",
                    LevelPlayStyle.ClassicPuzzle, targetTier: 6, maxDrops: 38, reward: 115, bounce: 0.26f),
                Create(14, w2, t2, "Stone Seeds", "Shatter Pit Rocks & Make 1 Apple",
                    LevelPlayStyle.ClassicPuzzle, targetTier: 7, maxDrops: 42, reward: 130,
                    preSpawn: new[] { 0, 1 }, stoneCount: 2),
                Create(15, w2, t2, "Juice Rush", "Speed Challenge: Create 1 Pineapple!",
                    LevelPlayStyle.TimerRush, targetTier: 8, reward: 160, bounce: 0.20f),
                Create(16, w2, t2, "Chilled Harvest", "Melt 3 Frozen Berries!",
                    LevelPlayStyle.ClassicPuzzle, targetTier: 3, count: 3, maxDrops: 38, reward: 150,
                    preSpawn: new[] { 1, 2 }, iceCount: 3, objKind: ObjectiveKind.MeltCryoIce),
                Create(17, w2, t2, "Smoothie Order", "Create 1 Apple + 2 Kiwi",
                    LevelPlayStyle.ClassicPuzzle, targetTier: 7, count: 1, maxDrops: 44, reward: 170,
                    bounce: 0.22f, objKind: ObjectiveKind.DualTarget, secTier: 5, secCount: 2),
                Create(18, w2, t2, "Orchard Blitz", "Create 1 Melon Before Time's Up!",
                    LevelPlayStyle.TimerRush, targetTier: 9, reward: 195, stoneCount: 1, preSpawn: new[] { 1, 2 }),
                Create(19, w2, t2, "Narrow Crate", "Create 1 Melon in Tight Basket",
                    LevelPlayStyle.ClassicPuzzle, targetTier: 9, maxDrops: 46, reward: 220,
                    width: 0.90f, iceCount: 1, stoneCount: 1),
                Create(20, w2, t2, "Grand Watermelon", "Boss: Create the Giant Watermelon!",
                    LevelPlayStyle.BossFinale, targetTier: 10, maxDrops: 60, reward: 360,
                    preSpawn: new[] { 2, 3, 1 }, iceCount: 1, stoneCount: 1),

                // --- WORLD 3: DEEP OCEAN ODYSSEY (21 - 30) ---
                Create(21, w3, t3, "Coral Reef", "Create 1 Sea Turtle",
                    LevelPlayStyle.RelaxedOnboarding, targetTier: 3, reward: 85),
                Create(22, w3, t3, "Kelp Pair", "Create 1 Octopus + 2 Clownfish",
                    LevelPlayStyle.ClassicPuzzle, targetTier: 4, count: 1, maxDrops: 38, reward: 110,
                    preSpawn: new[] { 0, 1 }, objKind: ObjectiveKind.DualTarget, secTier: 1, secCount: 2),
                Create(23, w3, t3, "Coral Reef Rock", "Break Coral Stones & Make 1 Penguin",
                    LevelPlayStyle.ClassicPuzzle, targetTier: 5, maxDrops: 40, reward: 135,
                    bounce: 0.24f, stoneCount: 2),
                Create(24, w3, t3, "Dolphin Current", "Tidal Wave Rush: Create 1 Dolphin!",
                    LevelPlayStyle.TimerRush, targetTier: 6, reward: 165, gravity: 1.15f, wave: 0.45f),
                Create(25, w3, t3, "Glacier Melt", "Melt 3 Ice Orbs & Clear the Reef!",
                    LevelPlayStyle.ClassicPuzzle, targetTier: 3, count: 3, maxDrops: 40, reward: 175,
                    preSpawn: new[] { 1, 2 }, iceCount: 3, stoneCount: 1, objKind: ObjectiveKind.MeltCryoIce),
                Create(26, w3, t3, "Pod Harmony", "Create 1 Manta Ray + 2 Sea Turtles",
                    LevelPlayStyle.ClassicPuzzle, targetTier: 7, count: 1, maxDrops: 46, reward: 195,
                    bounce: 0.22f, objKind: ObjectiveKind.DualTarget, secTier: 3, secCount: 2),
                Create(27, w3, t3, "Orca Trench", "Create 1 Orca Whale in Narrow Trench",
                    LevelPlayStyle.ClassicPuzzle, targetTier: 9, maxDrops: 48, reward: 225,
                    width: 0.90f, stoneCount: 2),
                Create(28, w3, t3, "Abyssal Surge", "Low-G Speed Dive: Create 1 Orca!",
                    LevelPlayStyle.TimerRush, targetTier: 9, reward: 250,
                    gravity: 1.05f, wave: 0.35f, iceCount: 1),
                Create(29, w3, t3, "Hammerhead Storm", "Tidal Blitz: Create 1 Hammerhead + 1 Penguin",
                    LevelPlayStyle.TimerRush, targetTier: 8, count: 1, reward: 280,
                    width: 0.90f, wave: 0.40f, stoneCount: 1, objKind: ObjectiveKind.DualTarget, secTier: 5, secCount: 1),
                Create(30, w3, t3, "Leviathan Crown", "Boss: Merge up to the Blue Whale!",
                    LevelPlayStyle.BossFinale, targetTier: 10, maxDrops: 62, reward: 450,
                    preSpawn: new[] { 2, 3, 1 }, iceCount: 2, stoneCount: 1)
            };

            for (int i = 0; i < list.Count; i++)
                list[i].timeLimitSeconds = ComputeTimeLimitForLevel(list[i]);

            return list;
        }
    }
}
