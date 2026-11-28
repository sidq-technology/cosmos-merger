using System;
using System.Collections.Generic;
using CosmosMerge.Audio;
using CosmosMerge.Core;
using UnityEngine;

namespace CosmosMerge.Core
{
    [Serializable]
    public class AchievementDefinition
    {
        public string id;
        public string title;
        public string description;
        public int rewardCoins;
    }

    public class LeaderboardEntry
    {
        public int rank;
        public string playerName;
        public int score;
        public bool isLocalPlayer;
    }

    /// <summary>
    /// Tracks milestone achievements (with coin rewards & toast events) and builds
    /// per-theme Endless Hall of Fame leaderboards synced with SaveService.
    /// </summary>
    public class AchievementsAndLeaderboardService : MonoBehaviour
    {
        public static AchievementsAndLeaderboardService Instance { get; private set; }

        public event Action<AchievementDefinition> OnAchievementUnlocked;

        private static readonly AchievementDefinition[] Definitions =
        {
            new AchievementDefinition { id = "first_merge", title = "Cosmic Spark", description = "Perform your first merge!", rewardCoins = 25 },
            new AchievementDefinition { id = "mars_explorer", title = "Red Planet Reach", description = "Discover Mars or clear Level 1", rewardCoins = 40 },
            new AchievementDefinition { id = "combo_king", title = "Chain Reaction", description = "Trigger a x4 merge combo", rewardCoins = 50 },
            new AchievementDefinition { id = "saturn_lord", title = "Lord of the Rings", description = "Merge all the way to Saturn", rewardCoins = 75 },
            new AchievementDefinition { id = "solar_crown", title = "Solar Champion", description = "Complete World 1 (Level 10)", rewardCoins = 120 },
            new AchievementDefinition { id = "orchard_vip", title = "Fruit Fiesta", description = "Unlock World 2 & clear Level 15", rewardCoins = 100 },
            new AchievementDefinition { id = "ocean_guardian", title = "Deep Sea Explorer", description = "Enter World 3 (Deep Ocean)", rewardCoins = 120 },
            new AchievementDefinition { id = "grand_master", title = "Galaxy Legend", description = "Score 2,000+ in Endless Mode", rewardCoins = 150 }
        };

        public IReadOnlyList<AchievementDefinition> AllAchievements => Definitions;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void RecordMerge(string themeId, int newTierIndex, int comboCount)
        {
            var save = SaveService.Instance;
            if (save != null)
            {
                save.Data.totalMerges++;
                if (comboCount > save.Data.maxComboReached)
                    save.Data.maxComboReached = comboCount;
            }

            TryUnlock("first_merge");
            if (comboCount >= 4) TryUnlock("combo_king");
            if (themeId == "planets" && newTierIndex >= 3) TryUnlock("mars_explorer");
            if (themeId == "planets" && newTierIndex >= 8) TryUnlock("saturn_lord");
            if (themeId == "ocean") TryUnlock("ocean_guardian");
        }

        public void RecordScore(int score)
        {
            if (score >= 2000)
                TryUnlock("grand_master");
        }

        public void RecordLevelCleared(int levelNumber)
        {
            if (levelNumber >= 1) TryUnlock("mars_explorer");
            if (levelNumber >= 10) TryUnlock("solar_crown");
            if (levelNumber >= 15) TryUnlock("orchard_vip");
            if (levelNumber >= 21) TryUnlock("ocean_guardian");
        }

        private void TryUnlock(string id)
        {
            var save = SaveService.Instance;
            if (save == null) return;

            for (int i = 0; i < Definitions.Length; i++)
            {
                if (Definitions[i].id == id && save.UnlockAchievement(id, Definitions[i].rewardCoins))
                {
                    AudioManager.Instance?.PlayDiscoverySting();
                    OnAchievementUnlocked?.Invoke(Definitions[i]);
                    break;
                }
            }
        }

        public List<LeaderboardEntry> GetLeaderboardForTheme(string themeId)
        {
            int localScore = SaveService.Instance != null ? SaveService.Instance.GetBestScore(themeId) : 0;
            string playerTag = "YOU (Explorer)";
            var raw = new List<(string name, int score, bool isLocal)>
            {
                ("NovaPilot_UK", 4250, false),
                ("StarGazer_JP", 3180, false),
                ("LunaCraft_CA", 2240, false),
                ("CometKid_DE", 1450, false),
                ("OrbitFox_BR", 780, false),
                ("AstroBee_IN", 320, false),
                (playerTag, localScore, true)
            };

            raw.Sort((a, b) => b.score.CompareTo(a.score));

            var result = new List<LeaderboardEntry>(raw.Count);
            for (int i = 0; i < raw.Count; i++)
            {
                result.Add(new LeaderboardEntry
                {
                    rank = i + 1,
                    playerName = raw[i].name,
                    score = raw[i].score,
                    isLocalPlayer = raw[i].isLocal
                });
            }
            return result;
        }
    }
}
