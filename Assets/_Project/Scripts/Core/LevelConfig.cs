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

    [Serializable]
    public class LevelConfig
    {
        public int levelNumber;
        public string worldTitle;
        public string themeId;
        public string levelTitle;
        public string objectiveSummary;
        public int targetTierIndex;
        public int targetCount = 1;
        public int maxDrops; // 0 = unlimited drops
        public float jarWidthScale = 1f;
        public float orbBounciness = 0.16f;
        public int[] preSpawnTiers;
        public bool hasFrozenOrb;
        public float timeLimitSeconds; // 0 = relaxed (no timer)
        public int coinReward = 50;

        /// <summary>
        /// Computes fair, complexity-scaled countdown seconds:
        /// Level 1-2 stay relaxed (0s); Level 3-30 scale with target tier, freeze, and boss complexity.
        /// </summary>
        public static float ComputeTimeLimitForLevel(LevelConfig lvl)
        {
            if (lvl == null || lvl.levelNumber <= 2) return 0f;
            float baseSec = 60f + lvl.targetTierIndex * 11f;
            if (lvl.targetCount > 1) baseSec += 20f;
            if (lvl.hasFrozenOrb) baseSec += 15f;
            if (lvl.jarWidthScale < 0.95f) baseSec += 10f;
            return Mathf.Clamp(Mathf.Round(baseSec / 5f) * 5f, 95f, 210f);
        }

        public static List<LevelConfig> BuildDefaultCampaignLevels()
        {
            var list = new List<LevelConfig>
            {
                // World 1: Solar System Adventure (Levels 1 - 10)
                new LevelConfig
                {
                    levelNumber = 1, worldTitle = "Solar System", themeId = "planets",
                    levelTitle = "First Orbit", objectiveSummary = "Create 1 Mars",
                    targetTierIndex = 3, targetCount = 1, maxDrops = 0,
                    coinReward = 50
                },
                new LevelConfig
                {
                    levelNumber = 2, worldTitle = "Solar System", themeId = "planets",
                    levelTitle = "Blue Marble", objectiveSummary = "Create 1 Earth",
                    targetTierIndex = 5, targetCount = 1, maxDrops = 0,
                    coinReward = 60
                },
                new LevelConfig
                {
                    levelNumber = 3, worldTitle = "Solar System", themeId = "planets",
                    levelTitle = "Elastic Space", objectiveSummary = "Create 1 Neptune (Bouncy Physics!)",
                    targetTierIndex = 6, targetCount = 1, maxDrops = 0,
                    orbBounciness = 0.28f, coinReward = 75
                },
                new LevelConfig
                {
                    levelNumber = 4, worldTitle = "Solar System", themeId = "planets",
                    levelTitle = "Asteroid Field", objectiveSummary = "Create 1 Uranus",
                    targetTierIndex = 7, targetCount = 1, maxDrops = 0,
                    preSpawnTiers = new[] { 0, 1, 0, 2 }, coinReward = 90
                },
                new LevelConfig
                {
                    levelNumber = 5, worldTitle = "Solar System", themeId = "planets",
                    levelTitle = "Ring Master", objectiveSummary = "Create 1 Saturn in 35 Drops",
                    targetTierIndex = 8, targetCount = 1, maxDrops = 35,
                    preSpawnTiers = new[] { 1, 2 }, coinReward = 150
                },
                new LevelConfig
                {
                    levelNumber = 6, worldTitle = "Solar System", themeId = "planets",
                    levelTitle = "Cryo Moon", objectiveSummary = "Create 1 Saturn (Break the Ice!)",
                    targetTierIndex = 8, targetCount = 1, maxDrops = 0,
                    preSpawnTiers = new[] { 0, 1 }, hasFrozenOrb = true, coinReward = 110
                },
                new LevelConfig
                {
                    levelNumber = 7, worldTitle = "Solar System", themeId = "planets",
                    levelTitle = "Twin Rings", objectiveSummary = "Create 2 Uranus",
                    targetTierIndex = 7, targetCount = 2, maxDrops = 0,
                    orbBounciness = 0.24f, coinReward = 120
                },
                new LevelConfig
                {
                    levelNumber = 8, worldTitle = "Solar System", themeId = "planets",
                    levelTitle = "Gas Colossus", objectiveSummary = "Create 1 Jupiter",
                    targetTierIndex = 9, targetCount = 1, maxDrops = 0,
                    jarWidthScale = 0.90f, preSpawnTiers = new[] { 1, 2, 1 }, coinReward = 150
                },
                new LevelConfig
                {
                    levelNumber = 9, worldTitle = "Solar System", themeId = "planets",
                    levelTitle = "Red Storm Limit", objectiveSummary = "Create 1 Jupiter in 42 Drops",
                    targetTierIndex = 9, targetCount = 1, maxDrops = 42,
                    jarWidthScale = 0.90f, hasFrozenOrb = true, coinReward = 180
                },
                new LevelConfig
                {
                    levelNumber = 10, worldTitle = "Solar System", themeId = "planets",
                    levelTitle = "Solar Crown", objectiveSummary = "Forge the Blazing Sun!",
                    targetTierIndex = 10, targetCount = 1, maxDrops = 55,
                    preSpawnTiers = new[] { 2, 3, 1 }, hasFrozenOrb = true, coinReward = 300
                },

                // World 2: Tropical Fruits Fiesta (Levels 11 - 20)
                new LevelConfig
                {
                    levelNumber = 11, worldTitle = "Tropical Fruits", themeId = "fruits",
                    levelTitle = "Berry Start", objectiveSummary = "Create 1 Tangerine",
                    targetTierIndex = 3, targetCount = 1, maxDrops = 0,
                    coinReward = 60
                },
                new LevelConfig
                {
                    levelNumber = 12, worldTitle = "Tropical Fruits", themeId = "fruits",
                    levelTitle = "Citrus Squeeze", objectiveSummary = "Create 1 Kiwi",
                    targetTierIndex = 5, targetCount = 1, maxDrops = 0,
                    coinReward = 75
                },
                new LevelConfig
                {
                    levelNumber = 13, worldTitle = "Tropical Fruits", themeId = "fruits",
                    levelTitle = "Bouncy Orchard", objectiveSummary = "Create 1 Peach (Bouncy!)",
                    targetTierIndex = 6, targetCount = 1, maxDrops = 0,
                    orbBounciness = 0.28f, coinReward = 90
                },
                new LevelConfig
                {
                    levelNumber = 14, worldTitle = "Tropical Fruits", themeId = "fruits",
                    levelTitle = "Apple Harvest", objectiveSummary = "Create 1 Apple",
                    targetTierIndex = 7, targetCount = 1, maxDrops = 0,
                    preSpawnTiers = new[] { 0, 1, 2 }, coinReward = 100
                },
                new LevelConfig
                {
                    levelNumber = 15, worldTitle = "Tropical Fruits", themeId = "fruits",
                    levelTitle = "Tropical Burst", objectiveSummary = "Create 1 Pineapple in 36 Drops",
                    targetTierIndex = 8, targetCount = 1, maxDrops = 36,
                    coinReward = 160
                },
                new LevelConfig
                {
                    levelNumber = 16, worldTitle = "Tropical Fruits", themeId = "fruits",
                    levelTitle = "Chilled Melon", objectiveSummary = "Create 1 Pineapple (Thaw Ice!)",
                    targetTierIndex = 8, targetCount = 1, maxDrops = 0,
                    preSpawnTiers = new[] { 1, 2 }, hasFrozenOrb = true, coinReward = 130
                },
                new LevelConfig
                {
                    levelNumber = 17, worldTitle = "Tropical Fruits", themeId = "fruits",
                    levelTitle = "Double Crunch", objectiveSummary = "Create 2 Apples",
                    targetTierIndex = 7, targetCount = 2, maxDrops = 0,
                    orbBounciness = 0.25f, coinReward = 140
                },
                new LevelConfig
                {
                    levelNumber = 18, worldTitle = "Tropical Fruits", themeId = "fruits",
                    levelTitle = "Emerald Melon", objectiveSummary = "Create 1 Melon",
                    targetTierIndex = 9, targetCount = 1, maxDrops = 0,
                    jarWidthScale = 0.90f, preSpawnTiers = new[] { 1, 2, 1 }, coinReward = 170
                },
                new LevelConfig
                {
                    levelNumber = 19, worldTitle = "Tropical Fruits", themeId = "fruits",
                    levelTitle = "Juice Rush", objectiveSummary = "Create 1 Melon in 42 Drops",
                    targetTierIndex = 9, targetCount = 1, maxDrops = 42,
                    jarWidthScale = 0.90f, hasFrozenOrb = true, coinReward = 200
                },
                new LevelConfig
                {
                    levelNumber = 20, worldTitle = "Tropical Fruits", themeId = "fruits",
                    levelTitle = "Grand Watermelon", objectiveSummary = "Create the Giant Watermelon!",
                    targetTierIndex = 10, targetCount = 1, maxDrops = 55,
                    preSpawnTiers = new[] { 2, 3, 1 }, hasFrozenOrb = true, coinReward = 350
                },

                // World 3: Deep Ocean Odyssey (Levels 21 - 30)
                new LevelConfig
                {
                    levelNumber = 21, worldTitle = "Deep Ocean", themeId = "ocean",
                    levelTitle = "Coral Reef", objectiveSummary = "Create 1 Sea Turtle",
                    targetTierIndex = 3, targetCount = 1, maxDrops = 0,
                    coinReward = 70
                },
                new LevelConfig
                {
                    levelNumber = 22, worldTitle = "Deep Ocean", themeId = "ocean",
                    levelTitle = "Kelp Forest", objectiveSummary = "Create 1 Octopus",
                    targetTierIndex = 4, targetCount = 1, maxDrops = 0,
                    coinReward = 85
                },
                new LevelConfig
                {
                    levelNumber = 23, worldTitle = "Deep Ocean", themeId = "ocean",
                    levelTitle = "Wave Hopper", objectiveSummary = "Create 1 Penguin (Bouncy Tides!)",
                    targetTierIndex = 5, targetCount = 1, maxDrops = 0,
                    orbBounciness = 0.28f, coinReward = 100
                },
                new LevelConfig
                {
                    levelNumber = 24, worldTitle = "Deep Ocean", themeId = "ocean",
                    levelTitle = "Dolphin Cove", objectiveSummary = "Create 1 Dolphin",
                    targetTierIndex = 6, targetCount = 1, maxDrops = 0,
                    preSpawnTiers = new[] { 0, 1, 2 }, coinReward = 115
                },
                new LevelConfig
                {
                    levelNumber = 25, worldTitle = "Deep Ocean", themeId = "ocean",
                    levelTitle = "Manta Current", objectiveSummary = "Create 1 Manta Ray in 36 Drops",
                    targetTierIndex = 7, targetCount = 1, maxDrops = 36,
                    coinReward = 170
                },
                new LevelConfig
                {
                    levelNumber = 26, worldTitle = "Deep Ocean", themeId = "ocean",
                    levelTitle = "Glacier Bay", objectiveSummary = "Create 1 Hammerhead (Thaw Ice!)",
                    targetTierIndex = 8, targetCount = 1, maxDrops = 0,
                    preSpawnTiers = new[] { 1, 2 }, hasFrozenOrb = true, coinReward = 150
                },
                new LevelConfig
                {
                    levelNumber = 27, worldTitle = "Deep Ocean", themeId = "ocean",
                    levelTitle = "Twin Dolphins", objectiveSummary = "Create 2 Dolphins",
                    targetTierIndex = 6, targetCount = 2, maxDrops = 0,
                    orbBounciness = 0.25f, coinReward = 160
                },
                new LevelConfig
                {
                    levelNumber = 28, worldTitle = "Deep Ocean", themeId = "ocean",
                    levelTitle = "Orca Trench", objectiveSummary = "Create 1 Orca Whale",
                    targetTierIndex = 9, targetCount = 1, maxDrops = 0,
                    jarWidthScale = 0.90f, preSpawnTiers = new[] { 1, 2, 1 }, coinReward = 190
                },
                new LevelConfig
                {
                    levelNumber = 29, worldTitle = "Deep Ocean", themeId = "ocean",
                    levelTitle = "Abyssal Surge", objectiveSummary = "Create 1 Orca in 42 Drops",
                    targetTierIndex = 9, targetCount = 1, maxDrops = 42,
                    jarWidthScale = 0.90f, hasFrozenOrb = true, coinReward = 240
                },
                new LevelConfig
                {
                    levelNumber = 30, worldTitle = "Deep Ocean", themeId = "ocean",
                    levelTitle = "Leviathan Crown", objectiveSummary = "Merge up to the Blue Whale!",
                    targetTierIndex = 10, targetCount = 1, maxDrops = 55,
                    preSpawnTiers = new[] { 2, 3, 1 }, hasFrozenOrb = true, coinReward = 450
                }
            };
            for (int i = 0; i < list.Count; i++)
                list[i].timeLimitSeconds = ComputeTimeLimitForLevel(list[i]);
            return list;
        }
    }
}
