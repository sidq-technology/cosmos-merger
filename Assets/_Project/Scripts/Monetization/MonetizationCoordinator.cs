using System;
using CosmosMerge.Core;
using UnityEngine;

namespace CosmosMerge.Monetization
{
    public interface IAdProvider
    {
        bool IsRewardedReady { get; }
        void ShowRewarded(string placement, Action<bool> onComplete);
        void ShowInterstitialIfReady(string placement);
        void SetBannerVisible(bool visible);
    }

    public interface ISubscriptionProvider
    {
        bool IsReady { get; }
        string FormattedMonthlyPrice { get; }
        void PurchaseMonthlyVip(Action<bool, string> onResult);
        void RestorePurchases(Action<bool, string> onResult);
    }

    /// <summary>
    /// Decouples UI/gameplay monetization hooks from the concrete LevelPlay & Unity IAP SDKs
    /// so gameplay can be developed and tested cleanly before and after SDK integration.
    /// </summary>
    public class MonetizationCoordinator : MonoBehaviour
    {
        public static MonetizationCoordinator Instance { get; private set; }

        public IAdProvider AdProvider { get; private set; }
        public ISubscriptionProvider SubscriptionProvider { get; private set; }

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

        public void RegisterAdProvider(IAdProvider provider) => AdProvider = provider;
        public void RegisterSubscriptionProvider(ISubscriptionProvider provider) => SubscriptionProvider = provider;

        public bool IsVipActive => SaveService.Instance != null && SaveService.Instance.IsVipActiveNow();

        public string GetMonthlyPriceLabel()
        {
            return SubscriptionProvider != null && !string.IsNullOrEmpty(SubscriptionProvider.FormattedMonthlyPrice)
                ? SubscriptionProvider.FormattedMonthlyPrice
                : "$2.99 / mo";
        }

        public void RequestRewarded(string placement, Action<bool> onComplete)
        {
            if (IsVipActive)
            {
                onComplete?.Invoke(true);
                return;
            }

            if (AdProvider != null)
            {
                AdProvider.ShowRewarded(placement, onComplete);
                return;
            }

            // Fallback in early prototype before LevelPlay package is attached
            onComplete?.Invoke(false);
        }

        /// <summary>
        /// Level-complete pacing: first 2 wins stay 100% ad-free, 1st ad at 3rd completion,
        /// then every 2 completed levels (3, 5, 7, 9...).
        /// </summary>
        public static bool ShouldShowLevelCompleteInterstitial(int totalCompletedLevels)
        {
            return totalCompletedLevels >= 3 && (totalCompletedLevels - 3) % 2 == 0;
        }

        public void TryShowInterstitialOnGameOver()
        {
            if (IsVipActive) return;
            if (SaveService.Instance != null && SaveService.Instance.Data.gamesPlayed < 2) return;
            AdProvider?.ShowInterstitialIfReady("game_over");
        }

        public void TryShowInterstitialOnLevelComplete()
        {
            if (IsVipActive) return;
            int wins = SaveService.Instance != null ? SaveService.Instance.Data.levelsCompletedTotal : 0;
            if (!ShouldShowLevelCompleteInterstitial(wins)) return;
            AdProvider?.ShowInterstitialIfReady("level_complete");
        }

        public void SetTopBannerVisible(bool visible)
        {
            AdProvider?.SetBannerVisible(!IsVipActive && visible);
        }

        public void PurchaseMonthlyVip(Action<bool, string> onResult)
        {
            if (SubscriptionProvider != null)
            {
                SubscriptionProvider.PurchaseMonthlyVip(onResult);
                return;
            }

            onResult?.Invoke(false, "Google Play Billing is not yet initialized.");
        }

        public void RestorePurchases(Action<bool, string> onResult)
        {
            if (SubscriptionProvider != null)
            {
                SubscriptionProvider.RestorePurchases(onResult);
                return;
            }

            onResult?.Invoke(false, "Google Play Billing is not yet initialized.");
        }
    }
}
