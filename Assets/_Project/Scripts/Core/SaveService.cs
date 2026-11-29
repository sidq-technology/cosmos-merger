using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace CosmosMerge.Core
{
    [Serializable]
    public class PlayerProgressData
    {
        public int bestScorePlanets;
        public int bestScoreFruits;
        public int bestScoreOcean;
        public int coins = 150;
        public string activeThemeId = "planets";
        public List<string> unlockedThemes = new List<string> { "planets" };
        public List<string> discoveredTiers = new List<string>();
        public List<string> unlockedAchievements = new List<string>();
        public int totalMerges;
        public int maxComboReached;
        public int highestUnlockedLevel = 1;
        public List<int> levelStars = new List<int>();
        public long lastDailyClaimUtcTicks;
        public bool hasCompletedFirstDropTutorial;
        public bool hapticsEnabled = true;
        public bool isMusicMuted;
        public float musicVolume = 0.78f;
        public float sfxVolume = 0.88f;
        public bool isVipActive;
        public int gamesPlayed;
        // Legacy fields preserved only for backward JsonUtility compatibility
        public int shakeCharges = 2;
        public int popCharges = 2;
        public int claimedStarChests;
        public int levelsCompletedTotal;
    }

    /// <summary>
    /// Handles local offline-safe persistence and optional Unity Cloud Save sync.
    /// </summary>
    public class SaveService : MonoBehaviour
    {
        private const string PrefsKey = "CosmosMerge_Progress_v2";

        public static SaveService Instance { get; private set; }
        public PlayerProgressData Data { get; private set; }

        public event Action OnDataChanged;

        private bool _cloudSyncInFlight;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadLocal();
        }

        private async void Start()
        {
            await SyncFromCloudIfEnabledAsync();
        }

        public void LoadLocal()
        {
            string raw = PlayerPrefs.GetString(PrefsKey, string.Empty);
            if (!string.IsNullOrEmpty(raw))
            {
                try
                {
                    Data = JsonUtility.FromJson<PlayerProgressData>(raw) ?? new PlayerProgressData();
                }
                catch
                {
                    Data = new PlayerProgressData();
                }
            }
            else
            {
                Data = new PlayerProgressData();
            }

            if (Data.unlockedThemes == null) Data.unlockedThemes = new List<string> { "planets" };
            if (!Data.unlockedThemes.Contains("planets")) Data.unlockedThemes.Add("planets");
            if (Data.discoveredTiers == null) Data.discoveredTiers = new List<string>();
            if (Data.unlockedAchievements == null) Data.unlockedAchievements = new List<string>();
        }

        public void SaveLocal(bool alsoSyncCloud = false)
        {
            string json = JsonUtility.ToJson(Data);
            PlayerPrefs.SetString(PrefsKey, json);
            PlayerPrefs.Save();
            OnDataChanged?.Invoke();

            if (alsoSyncCloud && !_cloudSyncInFlight)
            {
                _ = SaveToCloudIfEnabledAsync();
            }
        }

        public int GetBestScore(string themeId)
        {
            if (themeId == "fruits") return Data.bestScoreFruits;
            if (themeId == "ocean") return Data.bestScoreOcean;
            return Data.bestScorePlanets;
        }

        public bool TrySetBestScore(string themeId, int score)
        {
            if (themeId == "fruits")
            {
                if (score <= Data.bestScoreFruits) return false;
                Data.bestScoreFruits = score;
            }
            else if (themeId == "ocean")
            {
                if (score <= Data.bestScoreOcean) return false;
                Data.bestScoreOcean = score;
            }
            else
            {
                if (score <= Data.bestScorePlanets) return false;
                Data.bestScorePlanets = score;
            }

            SaveLocal(alsoSyncCloud: true);
            return true;
        }

        public bool IsThemeUnlocked(string themeId)
        {
            if (Data.isVipActive || themeId == "planets") return true;
            return Data.unlockedThemes != null && Data.unlockedThemes.Contains(themeId);
        }

        public void UnlockTheme(string themeId)
        {
            if (Data.unlockedThemes == null) Data.unlockedThemes = new List<string>();
            if (!Data.unlockedThemes.Contains(themeId))
            {
                Data.unlockedThemes.Add(themeId);
                SaveLocal(alsoSyncCloud: true);
            }
        }

        public bool MarkDiscovered(string themeId, int tierIndex)
        {
            string key = $"{themeId}:{tierIndex}";
            if (Data.discoveredTiers.Contains(key)) return false;
            Data.discoveredTiers.Add(key);
            SaveLocal(alsoSyncCloud: false);
            return true;
        }

        public void SetVipActive(bool active)
        {
            if (Data.isVipActive == active) return;
            Data.isVipActive = active;
            SaveLocal(alsoSyncCloud: true);
        }

        public bool SpendCoins(int amount)
        {
            if (Data.isVipActive) return true;
            if (amount <= 0) return true;
            if (Data.coins < amount) return false;
            Data.coins -= amount;
            SaveLocal(alsoSyncCloud: false);
            return true;
        }

        public void AddCoins(int amount, bool syncCloud = false)
        {
            if (amount <= 0) return;
            Data.coins += amount;
            SaveLocal(alsoSyncCloud: syncCloud);
        }

        public int GetLevelStars(int levelNumber)
        {
            if (Data.levelStars == null) return 0;
            int idx = levelNumber - 1;
            if (idx < 0 || idx >= Data.levelStars.Count) return 0;
            return Data.levelStars[idx];
        }

        public const int StarsPerMilestoneChest = 10;
        public const int StarChestCoinReward = 150;

        public int GetTotalCampaignStars()
        {
            if (Data.levelStars == null) return 0;
            int total = 0;
            for (int i = 0; i < Data.levelStars.Count; i++)
                total += Mathf.Clamp(Data.levelStars[i], 0, 3);
            return total;
        }

        public int NextChestStarTarget() => (Data.claimedStarChests + 1) * StarsPerMilestoneChest;

        public bool CanClaimStarChest() => GetTotalCampaignStars() >= NextChestStarTarget();

        public int ClaimStarChest()
        {
            if (!CanClaimStarChest()) return 0;
            Data.claimedStarChests++;
            Data.coins += StarChestCoinReward;
            SaveLocal(alsoSyncCloud: true);
            return StarChestCoinReward;
        }

        public void RecordLevelWin(int levelNumber, int starsEarned, int coinReward)
        {
            starsEarned = Mathf.Clamp(starsEarned, 1, 3);
            if (Data.levelStars == null) Data.levelStars = new List<int>();
            int idx = levelNumber - 1;
            while (Data.levelStars.Count <= idx) Data.levelStars.Add(0);
            if (starsEarned > Data.levelStars[idx])
                Data.levelStars[idx] = starsEarned;

            if (levelNumber >= Data.highestUnlockedLevel && levelNumber < 30)
                Data.highestUnlockedLevel = levelNumber + 1;

            // Unlock World 2 (Fruits) at Level 5 and World 3 (Ocean) at Level 15
            if (levelNumber >= 5)
                UnlockTheme("fruits");
            if (levelNumber >= 15)
                UnlockTheme("ocean");

            Data.coins += Mathf.Max(0, coinReward);
            Data.levelsCompletedTotal++;
            SaveLocal(alsoSyncCloud: true);
        }

        public bool HasAchievement(string achievementId)
        {
            return Data.unlockedAchievements != null && Data.unlockedAchievements.Contains(achievementId);
        }

        public bool UnlockAchievement(string achievementId, int bonusCoins)
        {
            if (string.IsNullOrEmpty(achievementId)) return false;
            if (Data.unlockedAchievements == null) Data.unlockedAchievements = new List<string>();
            if (Data.unlockedAchievements.Contains(achievementId)) return false;

            Data.unlockedAchievements.Add(achievementId);
            Data.coins += Mathf.Max(0, bonusCoins);
            SaveLocal(alsoSyncCloud: true);
            return true;
        }

        public bool CanClaimDailyBonus()
        {
            long nowTicks = DateTime.UtcNow.Ticks;
            if (Data.lastDailyClaimUtcTicks <= 0) return true;
            var elapsed = TimeSpan.FromTicks(nowTicks - Data.lastDailyClaimUtcTicks);
            return elapsed.TotalHours >= 20.0;
        }

        public int ClaimDailyBonus()
        {
            if (!CanClaimDailyBonus()) return 0;
            Data.lastDailyClaimUtcTicks = DateTime.UtcNow.Ticks;
            const int bonus = 100;
            Data.coins += bonus;
            SaveLocal(alsoSyncCloud: true);
            return bonus;
        }

        public void SetHapticsEnabled(bool enabled)
        {
            Data.hapticsEnabled = enabled;
            SaveLocal(alsoSyncCloud: false);
        }

        private async Task SyncFromCloudIfEnabledAsync()
        {
            try
            {
                if (!await LiveOps.IsEnabledAsync()) return;
                var cloudData = await PlayerSave.LoadAsync<PlayerProgressData>(null);
                if (cloudData == null) return;

                // Merge conservatively so offline progress is never overwritten
                Data.bestScorePlanets = Mathf.Max(Data.bestScorePlanets, cloudData.bestScorePlanets);
                Data.bestScoreFruits = Mathf.Max(Data.bestScoreFruits, cloudData.bestScoreFruits);
                Data.coins = Mathf.Max(Data.coins, cloudData.coins);
                Data.isVipActive = Data.isVipActive || cloudData.isVipActive;

                if (cloudData.unlockedThemes != null)
                {
                    foreach (var t in cloudData.unlockedThemes)
                        if (!Data.unlockedThemes.Contains(t)) Data.unlockedThemes.Add(t);
                }
                if (cloudData.discoveredTiers != null)
                {
                    foreach (var d in cloudData.discoveredTiers)
                        if (!Data.discoveredTiers.Contains(d)) Data.discoveredTiers.Add(d);
                }

                SaveLocal(alsoSyncCloud: false);
            }
            catch
            {
                // Offline-safe: ignore cloud errors
            }
        }

        private async Task SaveToCloudIfEnabledAsync()
        {
            _cloudSyncInFlight = true;
            try
            {
                if (!await LiveOps.IsEnabledAsync()) return;
                await PlayerSave.SaveAsync(Data);
            }
            catch
            {
                // Offline-safe
            }
            finally
            {
                _cloudSyncInFlight = false;
            }
        }
    }
}
