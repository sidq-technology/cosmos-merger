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

        /// <summary>Mass conservation unit: Tier 0 = 1, Tier n = 2^n.</summary>
        public static int MassOfTier(int tierIndex) => 1 << Mathf.Clamp(tierIndex, 0, 10);

        /// <summary>Returns the inclusive [minTier, maxTier] drop pool for a given campaign level or sandbox.</summary>
        public static (int minTier, int maxTier) GetDropTierRange(LevelConfig lvl)
        {
            if (lvl == null) return (0, 3);
            if (lvl.playStyle == LevelPlayStyle.BossFinale) return (1, 4);
            if (lvl.targetTierIndex >= 8 || (lvl.levelNumber >= 7 && lvl.maxDrops > 0 && RequiredMassForLevel(lvl) >= 240))
                return (1, 3);
            return (0, 3);
        }

        /// <summary>Minimum conserved mass required to craft a level's stated objective(s).</summary>
        public static int RequiredMassForLevel(LevelConfig lvl)
        {
            if (lvl == null) return 0;
            if (lvl.objectiveKind == ObjectiveKind.MeltCryoIce)
            {
                // Melting cryo orbs relies on adjacent merges (at least ~4 mass per cryo target as baseline)
                int ice = lvl.frozenOrbCount > 0 ? lvl.frozenOrbCount : lvl.targetCount;
                return Mathf.Max(8, ice * 6);
            }

            int total = MassOfTier(lvl.targetTierIndex) * Mathf.Max(1, lvl.targetCount);
            if (lvl.objectiveKind == ObjectiveKind.DualTarget && lvl.secondaryTierIndex >= 0 && lvl.secondaryTargetCount > 0)
                total += MassOfTier(lvl.secondaryTierIndex) * lvl.secondaryTargetCount;
            return total;
        }

        /// <summary>Pre-spawned non-blocker mass placed in the jar at level start.</summary>
        public static int PreSpawnMass(LevelConfig lvl)
        {
            if (lvl == null) return 0;
            int m = 0;
            if (lvl.preSpawnTiers != null)
            {
                for (int i = 0; i < lvl.preSpawnTiers.Length; i++)
                    m += MassOfTier(lvl.preSpawnTiers[i]);
            }
            return m;
        }

        /// <summary>Best-case conserved mass obtainable within maxDrops (returns int.MaxValue when unlimited).</summary>
        public static int MaxObtainableMass(LevelConfig lvl)
        {
            if (lvl == null || lvl.maxDrops <= 0) return int.MaxValue;
            var (_, maxTier) = GetDropTierRange(lvl);
            return PreSpawnMass(lvl) + lvl.maxDrops * MassOfTier(maxTier);
        }

        /// <summary>Expected conserved mass under uniform drop distribution from GetDropTierRange.</summary>
        public static float ExpectedObtainableMass(LevelConfig lvl)
        {
            if (lvl == null || lvl.maxDrops <= 0) return float.MaxValue;
            var (minTier, maxTier) = GetDropTierRange(lvl);
            float sum = 0f;
            int count = (maxTier - minTier) + 1;
            for (int t = minTier; t <= maxTier; t++)
                sum += MassOfTier(t);
            float avgPerDrop = sum / Mathf.Max(1, count);
            return PreSpawnMass(lvl) + lvl.maxDrops * avgPerDrop;
        }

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
                // Rebalanced so every drop-limited level comfortably exceeds 1.15x expected & 1.6x max mass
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
                    LevelPlayStyle.ClassicPuzzle, targetTier: 7, count: 2, maxDrops: 62, reward: 145,
                    bounce: 0.24f, preSpawn: new[] { 2, 3, 3 }), // req=256, T1-3 avg=4.67 => exp=310, max=516
                Create(8, w1, t1, "Meteor Blockade", "Create 1 Saturn + 2 Mars",
                    LevelPlayStyle.ClassicPuzzle, targetTier: 8, count: 1, maxDrops: 64, reward: 165,
                    preSpawn: new[] { 2, 3, 4 }, stoneCount: 2,
                    objKind: ObjectiveKind.DualTarget, secTier: 3, secCount: 2), // req=272 => exp=327, max=540
                Create(9, w1, t1, "Zero-G Sprint", "Create 1 Jupiter in Low Gravity!",
                    LevelPlayStyle.TimerRush, targetTier: 9, reward: 190, width: 0.90f, gravity: 1.05f, iceCount: 1),
                Create(10, w1, t1, "Solar Crown", "Boss: Crown the Giant Jupiter!",
                    LevelPlayStyle.BossFinale, targetTier: 9, maxDrops: 76, reward: 320,
                    preSpawn: new[] { 3, 4, 2 }, iceCount: 1, stoneCount: 1), // req=512, Boss T1-4 avg=7.5 => exp=598, max=1244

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
                    preSpawn: new[] { 1, 2 }, stoneCount: 2),
                Create(15, w2, t2, "Juice Rush", "Speed Challenge: Create 1 Pineapple!",
                    LevelPlayStyle.TimerRush, targetTier: 8, reward: 160, bounce: 0.20f),
                Create(16, w2, t2, "Chilled Harvest", "Melt 3 Frozen Berries!",
                    LevelPlayStyle.ClassicPuzzle, targetTier: 3, count: 3, maxDrops: 38, reward: 150,
                    preSpawn: new[] { 1, 2 }, iceCount: 3, objKind: ObjectiveKind.MeltCryoIce),
                Create(17, w2, t2, "Smoothie Order", "Create 1 Apple + 2 Kiwi",
                    LevelPlayStyle.ClassicPuzzle, targetTier: 7, count: 1, maxDrops: 56, reward: 170,
                    bounce: 0.22f, preSpawn: new[] { 2, 2 },
                    objKind: ObjectiveKind.DualTarget, secTier: 5, secCount: 2), // req=192 => exp=269, max=456
                Create(18, w2, t2, "Orchard Blitz", "Create 1 Melon Before Time's Up!",
                    LevelPlayStyle.TimerRush, targetTier: 9, reward: 195, stoneCount: 1, preSpawn: new[] { 1, 2 }),
                Create(19, w2, t2, "Narrow Crate", "Create 1 Pineapple in Tight Basket",
                    LevelPlayStyle.ClassicPuzzle, targetTier: 8, maxDrops: 60, reward: 220,
                    width: 0.90f, preSpawn: new[] { 2, 3, 4 }, iceCount: 1, stoneCount: 1), // req=256 => exp=308, max=508
                Create(20, w2, t2, "Grand Harvest", "Boss: Forge the Royal Melon!",
                    LevelPlayStyle.BossFinale, targetTier: 9, maxDrops: 76, reward: 360,
                    preSpawn: new[] { 3, 4, 2 }, iceCount: 1, stoneCount: 1), // req=512 => exp=598, max=1244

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
                    LevelPlayStyle.ClassicPuzzle, targetTier: 7, count: 1, maxDrops: 50, reward: 195,
                    bounce: 0.22f, preSpawn: new[] { 2, 3 },
                    objKind: ObjectiveKind.DualTarget, secTier: 3, secCount: 2),
                Create(27, w3, t3, "Hammerhead Trench", "Create 1 Hammerhead in Narrow Trench",
                    LevelPlayStyle.ClassicPuzzle, targetTier: 8, maxDrops: 62, reward: 225,
                    width: 0.90f, preSpawn: new[] { 2, 3, 4 }, stoneCount: 2), // req=256 => exp=317, max=524
                Create(28, w3, t3, "Abyssal Surge", "Low-G Speed Dive: Create 1 Orca!",
                    LevelPlayStyle.TimerRush, targetTier: 9, reward: 250,
                    gravity: 1.05f, wave: 0.35f, iceCount: 1),
                Create(29, w3, t3, "Hammerhead Storm", "Tidal Blitz: Create 1 Hammerhead + 1 Penguin",
                    LevelPlayStyle.TimerRush, targetTier: 8, count: 1, reward: 280,
                    width: 0.90f, wave: 0.40f, stoneCount: 1, objKind: ObjectiveKind.DualTarget, secTier: 5, secCount: 1),
                Create(30, w3, t3, "Leviathan Crown", "Boss: Rule the Reef with an Orca!",
                    LevelPlayStyle.BossFinale, targetTier: 9, maxDrops: 80, reward: 450,
                    preSpawn: new[] { 3, 4, 5 }, iceCount: 2, stoneCount: 1) // req=512, preSpawn=56 => exp=656, max=1336
            };

            for (int i = 0; i < list.Count; i++)
                list[i].timeLimitSeconds = ComputeTimeLimitForLevel(list[i]);

            return list;
        }
    }
}
