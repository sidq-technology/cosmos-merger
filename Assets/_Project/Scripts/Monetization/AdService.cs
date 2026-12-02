using System;
using System.Collections.Concurrent;
using CosmosMerge.Core;
using Unity.Services.LevelPlay;
using UnityEngine;

namespace CosmosMerge.Monetization
{
    /// <summary>
    /// LevelPlay mediation manager for Rewarded (Shake, Pop, Meteor, Upgrade, Revive, Theme Unlock)
    /// and frequency-capped Interstitial ads on Game Over, with main-thread callback marshaling.
    /// </summary>
    public class AdService : MonoBehaviour, IAdProvider
    {
        [Header("LevelPlay Credentials (Replace before store release)")]
        [SerializeField] private string appKey = "REPLACE_WITH_LEVELPLAY_APP_KEY";
        [SerializeField] private string rewardedAdUnitId = "REPLACE_WITH_REWARDED_UNIT_ID";
        [SerializeField] private string interstitialAdUnitId = "REPLACE_WITH_INTERSTITIAL_UNIT_ID";
        [SerializeField] private string bannerAdUnitId = "REPLACE_WITH_BANNER_UNIT_ID";

        [Header("Frequency Capping")]
        [SerializeField] private float minSecondsBetweenInterstitials = 120f;

        [Serializable]
        private class AdRuntimeConfigDto
        {
            public string appKey;
            public string rewardedAdUnitId;
            public string interstitialAdUnitId;
            public string bannerAdUnitId;
        }

        private LevelPlayRewardedAd _rewardedAd;
        private LevelPlayInterstitialAd _interstitialAd;
        private LevelPlayBannerAd _bannerAd;
        private bool _adUnitsCreated;
        private bool _bannerVisibleWanted = true;
        private bool _rewardEarnedInCurrentShow;
        private float _lastInterstitialTime = -999f;

        private Action<bool> _pendingRewardCallback;
        private string _activeRewardPlacement;
        private readonly ConcurrentQueue<Action> _mainThreadQueue = new ConcurrentQueue<Action>();

        public bool IsRewardedReady => _rewardedAd != null && _rewardedAd.IsAdReady();

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            ApplyRuntimeConfigOverrides();
        }

        private void ApplyRuntimeConfigOverrides()
        {
            var asset = Resources.Load<TextAsset>("Config/AdRuntimeConfig");
            if (asset == null || string.IsNullOrWhiteSpace(asset.text)) return;
            try
            {
                var cfg = JsonUtility.FromJson<AdRuntimeConfigDto>(asset.text);
                if (cfg == null) return;
                if (!string.IsNullOrWhiteSpace(cfg.appKey)) appKey = cfg.appKey.Trim();
                if (!string.IsNullOrWhiteSpace(cfg.rewardedAdUnitId)) rewardedAdUnitId = cfg.rewardedAdUnitId.Trim();
                if (!string.IsNullOrWhiteSpace(cfg.interstitialAdUnitId)) interstitialAdUnitId = cfg.interstitialAdUnitId.Trim();
                if (!string.IsNullOrWhiteSpace(cfg.bannerAdUnitId)) bannerAdUnitId = cfg.bannerAdUnitId.Trim();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[AdService] Failed reading AdRuntimeConfig: {e.Message}");
            }
        }

        private void Update()
        {
            while (_mainThreadQueue.TryDequeue(out var act))
                act?.Invoke();
        }

        private void EnqueueMainThread(Action action)
        {
            if (action != null)
                _mainThreadQueue.Enqueue(action);
        }

        private void Start()
        {
            MonetizationCoordinator.Instance?.RegisterAdProvider(this);

            LevelPlay.OnInitSuccess += OnInitSuccess;
            LevelPlay.OnInitFailed += OnInitFailed;

            Debug.Log("[AdService] Initializing LevelPlay SDK...");
            LevelPlay.Init(appKey);

#if UNITY_EDITOR
            // In Editor play mode, mock ads work once build target is Android/iOS even if OnInitSuccess is delayed
            CreateAndLoadAdUnits();
#endif
        }

        private void OnDestroy()
        {
            LevelPlay.OnInitSuccess -= OnInitSuccess;
            LevelPlay.OnInitFailed -= OnInitFailed;

            if (_rewardedAd != null)
            {
                _rewardedAd.OnAdLoaded -= OnRewardedLoaded;
                _rewardedAd.OnAdLoadFailed -= OnRewardedLoadFailed;
                _rewardedAd.OnAdDisplayed -= OnRewardedDisplayed;
                _rewardedAd.OnAdDisplayFailed -= OnRewardedDisplayFailed;
                _rewardedAd.OnAdRewarded -= OnRewardedEarned;
                _rewardedAd.OnAdClosed -= OnRewardedClosed;
                _rewardedAd.OnAdClicked -= OnRewardedClicked;
                _rewardedAd.OnAdInfoChanged -= OnRewardedInfoChanged;
                _rewardedAd.OnAdImpressionDataReady -= OnImpressionDataReady;
            }

            if (_interstitialAd != null)
            {
                _interstitialAd.OnAdLoaded -= OnInterstitialLoaded;
                _interstitialAd.OnAdLoadFailed -= OnInterstitialLoadFailed;
                _interstitialAd.OnAdDisplayed -= OnInterstitialDisplayed;
                _interstitialAd.OnAdDisplayFailed -= OnInterstitialDisplayFailed;
                _interstitialAd.OnAdClicked -= OnInterstitialClicked;
                _interstitialAd.OnAdClosed -= OnInterstitialClosed;
                _interstitialAd.OnAdInfoChanged -= OnInterstitialInfoChanged;
                _interstitialAd.OnAdImpressionDataReady -= OnImpressionDataReady;
                _interstitialAd.DestroyAd();
            }

            if (_bannerAd != null)
            {
                _bannerAd.OnAdLoaded -= OnBannerLoaded;
                _bannerAd.OnAdLoadFailed -= OnBannerLoadFailed;
                _bannerAd.OnAdImpressionDataReady -= OnImpressionDataReady;
                _bannerAd.DestroyAd();
            }
        }

        public void ShowRewarded(string placement, Action<bool> onComplete)
        {
            if (_rewardedAd == null || !_rewardedAd.IsAdReady())
            {
                Debug.LogWarning($"[AdService] Rewarded ad not ready for placement '{placement}'.");
                LoadRewarded();
                onComplete?.Invoke(false);
                return;
            }

            if (LevelPlayRewardedAd.IsPlacementCapped(placement))
            {
                Debug.LogWarning($"[AdService] Rewarded placement '{placement}' is capped.");
                onComplete?.Invoke(false);
                return;
            }

            _pendingRewardCallback = onComplete;
            _activeRewardPlacement = placement;
            _rewardEarnedInCurrentShow = false;
            _rewardedAd.ShowAd(placementName: placement);
        }

        public void ShowInterstitialIfReady(string placement)
        {
            if (SaveService.Instance != null && SaveService.Instance.IsVipActiveNow())
                return;

            if (Time.realtimeSinceStartup - _lastInterstitialTime < minSecondsBetweenInterstitials)
                return;

            if (_interstitialAd == null || !_interstitialAd.IsAdReady())
            {
                LoadInterstitial();
                return;
            }

            if (LevelPlayInterstitialAd.IsPlacementCapped(placement))
                return;

            _interstitialAd.ShowAd(placementName: placement);
        }

        public void SetBannerVisible(bool visible)
        {
            _bannerVisibleWanted = visible;
            bool vip = SaveService.Instance != null && SaveService.Instance.IsVipActiveNow();
            if (!visible || vip)
            {
                _bannerAd?.HideAd();
                return;
            }

            if (_bannerAd != null)
            {
                _bannerAd.LoadAd();
                _bannerAd.ShowAd();
            }
        }

        private void OnInitSuccess(LevelPlayConfiguration config)
        {
            Debug.Log("[AdService] LevelPlay SDK initialized successfully.");
            CreateAndLoadAdUnits();
        }

        private void OnInitFailed(LevelPlayInitError error)
        {
            Debug.LogWarning($"[AdService] LevelPlay initialization failed: {error.ErrorCode} - {error.ErrorMessage}");
        }

        private void CreateAndLoadAdUnits()
        {
            if (_adUnitsCreated) return;
            _adUnitsCreated = true;

            _rewardedAd = new LevelPlayRewardedAd(rewardedAdUnitId);
            _rewardedAd.OnAdLoaded += OnRewardedLoaded;
            _rewardedAd.OnAdLoadFailed += OnRewardedLoadFailed;
            _rewardedAd.OnAdDisplayed += OnRewardedDisplayed;
            _rewardedAd.OnAdDisplayFailed += OnRewardedDisplayFailed;
            _rewardedAd.OnAdRewarded += OnRewardedEarned;
            _rewardedAd.OnAdClosed += OnRewardedClosed;
            _rewardedAd.OnAdClicked += OnRewardedClicked;
            _rewardedAd.OnAdInfoChanged += OnRewardedInfoChanged;
            _rewardedAd.OnAdImpressionDataReady += OnImpressionDataReady;
            LoadRewarded();

            _interstitialAd = new LevelPlayInterstitialAd(interstitialAdUnitId);
            _interstitialAd.OnAdLoaded += OnInterstitialLoaded;
            _interstitialAd.OnAdLoadFailed += OnInterstitialLoadFailed;
            _interstitialAd.OnAdDisplayed += OnInterstitialDisplayed;
            _interstitialAd.OnAdDisplayFailed += OnInterstitialDisplayFailed;
            _interstitialAd.OnAdClicked += OnInterstitialClicked;
            _interstitialAd.OnAdClosed += OnInterstitialClosed;
            _interstitialAd.OnAdInfoChanged += OnInterstitialInfoChanged;
            _interstitialAd.OnAdImpressionDataReady += OnImpressionDataReady;
            LoadInterstitial();

            var bannerCfg = new LevelPlayBannerAd.Config.Builder()
                .SetSize(LevelPlayAdSize.CreateAdaptiveAdSize())
                .SetPosition(LevelPlayBannerPosition.TopCenter)
                .SetRespectSafeArea(true)
                .SetDisplayOnLoad(true)
                .SetPlacementName("top_banner")
                .Build();
            _bannerAd = new LevelPlayBannerAd(bannerAdUnitId, bannerCfg);
            _bannerAd.OnAdLoaded += OnBannerLoaded;
            _bannerAd.OnAdLoadFailed += OnBannerLoadFailed;
            _bannerAd.OnAdImpressionDataReady += OnImpressionDataReady;
            if (_bannerVisibleWanted && (SaveService.Instance == null || !SaveService.Instance.IsVipActiveNow()))
            {
                _bannerAd.LoadAd();
                _bannerAd.ShowAd();
            }
        }

        private void OnBannerLoaded(LevelPlayAdInfo adInfo)
        {
            bool vip = SaveService.Instance != null && SaveService.Instance.IsVipActiveNow();
            if (_bannerVisibleWanted && !vip) _bannerAd?.ShowAd();
            else _bannerAd?.HideAd();
        }

        private void OnBannerLoadFailed(LevelPlayAdError error)
        {
            Debug.LogWarning($"[AdService] Top banner load failed: {error.ErrorMessage}");
        }

        private void LoadRewarded()
        {
            _rewardedAd?.LoadAd();
        }

        private void LoadInterstitial()
        {
            _interstitialAd?.LoadAd();
        }

        private void OnRewardedLoaded(LevelPlayAdInfo adInfo) => Debug.Log("[AdService] Rewarded ad loaded.");

        private void OnRewardedLoadFailed(LevelPlayAdError error)
        {
            Debug.LogWarning($"[AdService] Rewarded load failed: {error.ErrorMessage}");
            Invoke(nameof(LoadRewarded), 30f);
        }

        private void OnRewardedDisplayed(LevelPlayAdInfo adInfo)
        {
            Debug.Log("[AdService] Rewarded displayed.");
            EnqueueMainThread(() => GameManager.Instance?.SetAdPresenting(true));
        }

        private void OnRewardedDisplayFailed(LevelPlayAdInfo adInfo, LevelPlayAdError error)
        {
            Debug.LogWarning($"[AdService] Rewarded display failed: {error.ErrorMessage}");
            EnqueueMainThread(() =>
            {
                GameManager.Instance?.SetAdPresenting(false);
                var cb = _pendingRewardCallback;
                _pendingRewardCallback = null;
                cb?.Invoke(false);
                LoadRewarded();
            });
        }

        private void OnRewardedEarned(LevelPlayAdInfo adInfo, LevelPlayReward reward)
        {
            Debug.Log($"[AdService] Reward earned ({_activeRewardPlacement}): {reward.Amount} {reward.Name}");
            EnqueueMainThread(() =>
            {
                _rewardEarnedInCurrentShow = true;
                var cb = _pendingRewardCallback;
                _pendingRewardCallback = null;
                cb?.Invoke(true);
            });
        }

        private void OnRewardedClosed(LevelPlayAdInfo adInfo)
        {
            EnqueueMainThread(() =>
            {
                GameManager.Instance?.SetAdPresenting(false);
                if (!_rewardEarnedInCurrentShow && _pendingRewardCallback != null)
                {
                    var cb = _pendingRewardCallback;
                    _pendingRewardCallback = null;
                    cb.Invoke(false);
                }
                LoadRewarded();
            });
        }

        private void OnRewardedClicked(LevelPlayAdInfo adInfo) { }
        private void OnRewardedInfoChanged(LevelPlayAdInfo adInfo) { }

        private void OnInterstitialLoaded(LevelPlayAdInfo adInfo) => Debug.Log("[AdService] Interstitial ad loaded.");

        private void OnInterstitialLoadFailed(LevelPlayAdError error)
        {
            Debug.LogWarning($"[AdService] Interstitial load failed: {error.ErrorMessage}");
            Invoke(nameof(LoadInterstitial), 30f);
        }

        private void OnInterstitialDisplayed(LevelPlayAdInfo adInfo)
        {
            _lastInterstitialTime = Time.realtimeSinceStartup;
            EnqueueMainThread(() => GameManager.Instance?.SetAdPresenting(true));
        }

        private void OnInterstitialDisplayFailed(LevelPlayAdInfo adInfo, LevelPlayAdError error)
        {
            Debug.LogWarning($"[AdService] Interstitial display failed: {error.ErrorMessage}");
            EnqueueMainThread(() =>
            {
                GameManager.Instance?.SetAdPresenting(false);
                LoadInterstitial();
            });
        }

        private void OnInterstitialClicked(LevelPlayAdInfo adInfo) { }

        private void OnInterstitialClosed(LevelPlayAdInfo adInfo)
        {
            EnqueueMainThread(() =>
            {
                GameManager.Instance?.SetAdPresenting(false);
                LoadInterstitial();
            });
        }

        private void OnInterstitialInfoChanged(LevelPlayAdInfo adInfo) { }

        private void OnImpressionDataReady(LevelPlayImpressionData impressionData)
        {
            if (impressionData != null)
            {
                Debug.Log($"[AdService] ILRD: {impressionData.AdNetwork} / {impressionData.AdFormat} / {impressionData.Revenue}");
            }
        }
    }
}
