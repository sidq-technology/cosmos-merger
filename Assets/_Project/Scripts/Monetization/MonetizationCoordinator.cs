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

        public bool IsVipActive => SaveService.Instance != null && SaveService.Instance.Data.isVipActive;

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

        public void TryShowInterstitialOnGameOver()
        {
            if (IsVipActive) return;
            if (SaveService.Instance != null && SaveService.Instance.Data.gamesPlayed < 2) return;
            AdProvider?.ShowInterstitialIfReady("game_over");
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
