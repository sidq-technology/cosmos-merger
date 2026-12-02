using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace CosmosMerge.Core
{
    [Serializable]
    public class PlayerProgressData
    {
        public int schemaVersion = 2;
        public int bestScorePlanets;
        public int bestScoreFruits;
        public int bestScoreOcean;
        public int coins = 150;
        public string activeThemeId = "planets";
        public List<string> unlockedThemes = new List<string> { "planets" };
        public List<string> discoveredTiers = new List<string>();
        public List<string> unlockedAchievements = new List<string>();
        public List<int> coinRewardClaimedLevels = new List<int>();
        public int totalMerges;
        public int maxComboReached;
        public int highestUnlockedLevel = 1;
        public List<int> levelStars = new List<int>();
        public long lastDailyClaimUtcTicks;
        public long vipExpiryUtcTicks;
        public bool hasCompletedFirstDropTutorial;
        public bool hasAcceptedPrivacyAndAgeGate;
        public bool hapticsEnabled = true;
        public bool reducedMotion;
        public bool colorblindTierBadges;
        public bool largeText;
        public bool isMusicMuted;
        public int selectedMusicTrack;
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
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }
            Instance = this;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);
            LoadLocal();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void InitializeForTests() => Awake();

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
            if (Data.coinRewardClaimedLevels == null) Data.coinRewardClaimedLevels = new List<int>();
            if (Data.levelStars == null) Data.levelStars = new List<int>();
            MigrateSchemaIfNeeded(Data);
            RefreshVipValidity();
        }

        public static void MigrateSchemaIfNeeded(PlayerProgressData data)
        {
            if (data == null) return;
            if (data.schemaVersion < 2)
            {
                // Preserve already-starred levels as first-clear claimed when upgrading from v1
                if (data.levelStars != null && data.coinRewardClaimedLevels != null)
                {
                    for (int i = 0; i < data.levelStars.Count; i++)
                    {
                        int lvl = i + 1;
                        if (data.levelStars[i] > 0 && !data.coinRewardClaimedLevels.Contains(lvl))
                            data.coinRewardClaimedLevels.Add(lvl);
                    }
                }
                data.schemaVersion = 2;
            }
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
            if (IsVipActiveNow() || themeId == "planets") return true;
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

        private const long VipGraceHours = 48;

        public bool IsVipActiveNow() => IsVipActiveNow(DateTime.UtcNow.Ticks);

        public bool IsVipActiveNow(long nowUtcTicks)
        {
            if (Data == null || !Data.isVipActive) return false;
            if (Data.vipExpiryUtcTicks > 0 && nowUtcTicks > Data.vipExpiryUtcTicks + TimeSpan.FromHours(VipGraceHours).Ticks)
            {
                Data.isVipActive = false;
                SaveLocal(false);
                return false;
            }
            return true;
        }

        public bool RefreshVipValidity() => IsVipActiveNow();

        public void SetVipActive(bool active, long expiryUtcTicks = 0)
        {
            bool changed = Data.isVipActive != active || (expiryUtcTicks > 0 && expiryUtcTicks > Data.vipExpiryUtcTicks);
            if (!changed) return;
            Data.isVipActive = active;
            if (!active) Data.vipExpiryUtcTicks = 0;
            else if (expiryUtcTicks > Data.vipExpiryUtcTicks) Data.vipExpiryUtcTicks = expiryUtcTicks;
            SaveLocal(alsoSyncCloud: true);
        }

        public bool CanAffordCoins(int amount)
        {
            if (IsVipActiveNow()) return true;
            return amount <= 0 || Data.coins >= amount;
        }

        public bool SpendCoins(int amount)
        {
            if (IsVipActiveNow()) return true;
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

        /// <summary>Records level completion; grants level coinReward ONLY on first clear to prevent replay coin farming.</summary>
        public int RecordLevelWin(int levelNumber, int starsEarned, int coinReward)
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

            if (Data.coinRewardClaimedLevels == null) Data.coinRewardClaimedLevels = new List<int>();
            int awarded = 0;
            if (!Data.coinRewardClaimedLevels.Contains(levelNumber))
            {
                Data.coinRewardClaimedLevels.Add(levelNumber);
                awarded = Mathf.Max(0, coinReward);
                Data.coins += awarded;
            }

            Data.levelsCompletedTotal++;
            SaveLocal(alsoSyncCloud: true);
            return awarded;
        }

        public void SetPrivacyAndAgeAccepted(bool accepted)
        {
            Data.hasAcceptedPrivacyAndAgeGate = accepted;
            SaveLocal(alsoSyncCloud: true);
        }

        public void ResetAllProgress()
        {
            PlayerPrefs.DeleteKey(PrefsKey);
            Data = new PlayerProgressData { schemaVersion = 2 };
            SaveLocal(alsoSyncCloud: false);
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

        public void SetReducedMotion(bool enabled)
        {
            Data.reducedMotion = enabled;
            SaveLocal(alsoSyncCloud: false);
        }

        public void SetColorblindTierBadges(bool enabled)
        {
            Data.colorblindTierBadges = enabled;
            SaveLocal(alsoSyncCloud: false);
        }

        public void SetLargeText(bool enabled)
        {
            Data.largeText = enabled;
            SaveLocal(alsoSyncCloud: false);
        }

        private async Task SyncFromCloudIfEnabledAsync()
        {
            try
            {
                if (!await LiveOps.IsEnabledAsync()) return;
                var cloudData = await PlayerSave.LoadAsync<PlayerProgressData>(null);
                if (cloudData == null) return;

                MergeCloudProgress(Data, cloudData);
                RefreshVipValidity();
                SaveLocal(alsoSyncCloud: false);
            }
            catch
            {
                // Offline-safe: ignore cloud errors
            }
        }

        /// <summary>Merges all progression, scores, stars, achievements, and claims conservatively without regressing either device.</summary>
        public static void MergeCloudProgress(PlayerProgressData local, PlayerProgressData cloud)
        {
            if (local == null || cloud == null) return;
            MigrateSchemaIfNeeded(local);
            MigrateSchemaIfNeeded(cloud);

            local.bestScorePlanets = Mathf.Max(local.bestScorePlanets, cloud.bestScorePlanets);
            local.bestScoreFruits = Mathf.Max(local.bestScoreFruits, cloud.bestScoreFruits);
            local.bestScoreOcean = Mathf.Max(local.bestScoreOcean, cloud.bestScoreOcean);
            local.coins = Mathf.Max(local.coins, cloud.coins);
            local.totalMerges = Mathf.Max(local.totalMerges, cloud.totalMerges);
            local.maxComboReached = Mathf.Max(local.maxComboReached, cloud.maxComboReached);
            local.highestUnlockedLevel = Mathf.Max(local.highestUnlockedLevel, cloud.highestUnlockedLevel);
            local.claimedStarChests = Mathf.Max(local.claimedStarChests, cloud.claimedStarChests);
            local.levelsCompletedTotal = Mathf.Max(local.levelsCompletedTotal, cloud.levelsCompletedTotal);
            local.gamesPlayed = Mathf.Max(local.gamesPlayed, cloud.gamesPlayed);
            if (cloud.lastDailyClaimUtcTicks > local.lastDailyClaimUtcTicks)
                local.lastDailyClaimUtcTicks = cloud.lastDailyClaimUtcTicks;

            local.isVipActive = local.isVipActive || cloud.isVipActive;
            if (cloud.vipExpiryUtcTicks > local.vipExpiryUtcTicks)
                local.vipExpiryUtcTicks = cloud.vipExpiryUtcTicks;
            local.hasCompletedFirstDropTutorial = local.hasCompletedFirstDropTutorial || cloud.hasCompletedFirstDropTutorial;
            local.hasAcceptedPrivacyAndAgeGate = local.hasAcceptedPrivacyAndAgeGate || cloud.hasAcceptedPrivacyAndAgeGate;
            local.reducedMotion = local.reducedMotion || cloud.reducedMotion;
            local.colorblindTierBadges = local.colorblindTierBadges || cloud.colorblindTierBadges;
            local.largeText = local.largeText || cloud.largeText;

            MergeIntListMax(ref local.levelStars, cloud.levelStars);
            MergeSetUnion(ref local.unlockedThemes, cloud.unlockedThemes);
            MergeSetUnion(ref local.discoveredTiers, cloud.discoveredTiers);
            MergeSetUnion(ref local.unlockedAchievements, cloud.unlockedAchievements);
            MergeSetUnion(ref local.coinRewardClaimedLevels, cloud.coinRewardClaimedLevels);
            local.schemaVersion = Mathf.Max(local.schemaVersion, 2);
        }

        private static void MergeIntListMax(ref List<int> dst, List<int> src)
        {
            if (src == null) return;
            if (dst == null) dst = new List<int>();
            for (int i = 0; i < src.Count; i++)
            {
                while (dst.Count <= i) dst.Add(0);
                if (src[i] > dst[i]) dst[i] = src[i];
            }
        }

        private static void MergeSetUnion<T>(ref List<T> dst, List<T> src)
        {
            if (src == null) return;
            if (dst == null) dst = new List<T>();
            for (int i = 0; i < src.Count; i++)
            {
                if (!dst.Contains(src[i])) dst.Add(src[i]);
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
