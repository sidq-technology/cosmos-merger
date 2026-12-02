using System;
using System.Collections.Generic;
using CosmosMerge.Core;
using UnityEngine;
using UnityEngine.Purchasing;

namespace CosmosMerge.Monetization
{
    /// <summary>
    /// Unity IAP v5 StoreController integration for the Google Play Monthly VIP Pass.
    /// Follows v5 async Connect, FetchProducts, FetchPurchases, CheckEntitlement,
    /// and save-before-ConfirmPurchase rules.
    /// </summary>
    public class SubscriptionService : MonoBehaviour, ISubscriptionProvider
    {
        public const string VipMonthlyProductId = "vip_monthly_pass";

        private StoreController _store;
        private Product _vipProduct;
        private readonly HashSet<string> _processedOrderIds = new HashSet<string>();

        private Action<bool, string> _pendingPurchaseCallback;
        private bool _isConnectingOrConnected;

        public bool IsReady => _vipProduct != null && _vipProduct.availableToPurchase;
        public string FormattedMonthlyPrice => _vipProduct != null && _vipProduct.metadata != null
            ? _vipProduct.metadata.localizedPriceString
            : "$2.99 / mo";

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            InitializeStore();
        }

        private void Start()
        {
            MonetizationCoordinator.Instance?.RegisterSubscriptionProvider(this);
        }

        private void OnDestroy()
        {
            if (_store == null) return;
            _store.OnStoreConnected -= OnStoreConnected;
            _store.OnStoreDisconnected -= OnStoreDisconnected;
            _store.OnProductsFetched -= OnProductsFetched;
            _store.OnProductsFetchFailed -= OnProductsFetchFailed;
            _store.OnPurchasesFetched -= OnPurchasesFetched;
            _store.OnPurchasesFetchFailed -= OnPurchasesFetchFailed;
            _store.OnPurchasePending -= OnPurchasePending;
            _store.OnPurchaseConfirmed -= OnPurchaseConfirmed;
            _store.OnPurchaseFailed -= OnPurchaseFailed;
            _store.OnPurchaseDeferred -= OnPurchaseDeferred;
            _store.OnCheckEntitlement -= OnCheckEntitlement;
        }

        private async void InitializeStore()
        {
            if (_isConnectingOrConnected) return;
            _isConnectingOrConnected = true;

            _store = UnityIAPServices.StoreController();

            // Subscribe to all v5 events BEFORE calling Connect()
            _store.OnStoreConnected += OnStoreConnected;
            _store.OnStoreDisconnected += OnStoreDisconnected;
            _store.OnProductsFetched += OnProductsFetched;
            _store.OnProductsFetchFailed += OnProductsFetchFailed;
            _store.OnPurchasesFetched += OnPurchasesFetched;
            _store.OnPurchasesFetchFailed += OnPurchasesFetchFailed;
            _store.OnPurchasePending += OnPurchasePending;
            _store.OnPurchaseConfirmed += OnPurchaseConfirmed;
            _store.OnPurchaseFailed += OnPurchaseFailed;
            _store.OnPurchaseDeferred += OnPurchaseDeferred;
            _store.OnCheckEntitlement += OnCheckEntitlement;

            try
            {
                await _store.Connect();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SubscriptionService] Store Connect failed: {e.Message}");
            }
        }

        public void PurchaseMonthlyVip(Action<bool, string> onResult)
        {
            if (_store == null || _vipProduct == null || !_vipProduct.availableToPurchase)
            {
                onResult?.Invoke(false, "VIP Pass is unavailable right now. Please try again.");
                return;
            }

            _pendingPurchaseCallback = onResult;
            _store.PurchaseProduct(_vipProduct);
        }

        public void RestorePurchases(Action<bool, string> onResult)
        {
            if (_store == null)
            {
                onResult?.Invoke(false, "Store is not connected yet.");
                return;
            }

            _store.RestoreTransactions((success, error) =>
            {
                if (success)
                {
                    _store.FetchPurchases();
                    onResult?.Invoke(true, "Purchases checked! Active VIP access restored.");
                }
                else
                {
                    onResult?.Invoke(false, string.IsNullOrEmpty(error) ? "Could not restore purchases." : error);
                }
            });
        }

        private void OnStoreConnected()
        {
            Debug.Log("[SubscriptionService] Store connected. Fetching catalog...");
            var definitions = new List<ProductDefinition>
            {
                new ProductDefinition(VipMonthlyProductId, ProductType.Subscription)
            };
            _store.FetchProducts(definitions);
        }

        private void OnStoreDisconnected(StoreConnectionFailureDescription desc)
        {
            Debug.LogWarning($"[SubscriptionService] Store disconnected: {desc.Message}");
        }

        private void OnProductsFetched(List<Product> products)
        {
            _vipProduct = products.Find(p => p.definition.id == VipMonthlyProductId);
            _store.FetchPurchases();
            if (_vipProduct != null)
                _store.CheckEntitlement(_vipProduct);
        }

        private void OnProductsFetchFailed(ProductFetchFailed failed)
        {
            Debug.LogWarning($"[SubscriptionService] Product fetch failed: {failed.FailureReason}");
        }

        private void OnPurchasesFetched(Orders orders)
        {
            if (orders == null) return;

            bool hasActiveSub = false;
            if (orders.ConfirmedOrders != null)
            {
                foreach (var order in orders.ConfirmedOrders)
                {
                    if (OrderContainsVip(order))
                    {
                        hasActiveSub = true;
                        break;
                    }
                }
            }

            if (SaveService.Instance != null && hasActiveSub)
                SaveService.Instance.SetVipActive(true, DateTime.UtcNow.AddDays(32).Ticks);
            else if (_vipProduct != null)
                _store.CheckEntitlement(_vipProduct);
        }

        private void OnPurchasesFetchFailed(PurchasesFetchFailureDescription desc)
        {
            Debug.LogWarning($"[SubscriptionService] FetchPurchases failed: {desc.FailureReason} - {desc.Message}");
        }

        private void OnPurchasePending(PendingOrder pendingOrder)
        {
            if (pendingOrder == null) return;

            string orderId = pendingOrder.Info?.TransactionID ?? string.Empty;
            bool grantsVip = OrderContainsVip(pendingOrder);

            if (grantsVip && (string.IsNullOrEmpty(orderId) || !_processedOrderIds.Contains(orderId)))
            {
                if (!string.IsNullOrEmpty(orderId))
                    _processedOrderIds.Add(orderId);

                if (SaveService.Instance != null)
                {
                    // Persist entitlement BEFORE ConfirmPurchase with local renewal window + grace period
                    SaveService.Instance.SetVipActive(true, DateTime.UtcNow.AddDays(32).Ticks);
                }
            }

            _store.ConfirmPurchase(pendingOrder);
        }

        private void OnPurchaseConfirmed(Order order)
        {
            if (order is ConfirmedOrder)
            {
                var cb = _pendingPurchaseCallback;
                _pendingPurchaseCallback = null;
                cb?.Invoke(true, "VIP Pass Activated! Enjoy Ad-Free Cosmic Merging.");
            }
            else if (order is FailedOrder failed)
            {
                var cb = _pendingPurchaseCallback;
                _pendingPurchaseCallback = null;
                cb?.Invoke(false, $"Confirmation failed: {failed.FailureReason}");
            }
        }

        private void OnPurchaseFailed(FailedOrder failedOrder)
        {
            string reason = failedOrder != null ? $"{failedOrder.FailureReason}" : "Unknown error";
            Debug.LogWarning($"[SubscriptionService] Purchase failed: {reason} ({failedOrder?.Details})");
            var cb = _pendingPurchaseCallback;
            _pendingPurchaseCallback = null;
            cb?.Invoke(false, $"Purchase cancelled or failed ({reason}).");
        }

        private void OnPurchaseDeferred(DeferredOrder deferredOrder)
        {
            var cb = _pendingPurchaseCallback;
            _pendingPurchaseCallback = null;
            cb?.Invoke(false, "Purchase is pending approval. VIP will activate once approved.");
        }

        private void OnCheckEntitlement(Entitlement entitlement)
        {
            if (entitlement == null || entitlement.Product == null) return;
            if (entitlement.Product.definition.id != VipMonthlyProductId) return;

            if (SaveService.Instance == null) return;
            if (entitlement.Status == EntitlementStatus.Unknown)
            {
                // Expire automatically once local billing window + grace elapses
                SaveService.Instance.RefreshVipValidity();
                return;
            }

            bool active = entitlement.Status == EntitlementStatus.FullyEntitled ||
                          entitlement.Status == EntitlementStatus.EntitledButNotFinished;
            long expiryTicks = active ? DateTime.UtcNow.AddDays(32).Ticks : 0;
            SaveService.Instance.SetVipActive(active, expiryTicks);
        }

        private static bool OrderContainsVip(Order order)
        {
            if (order == null || order.CartOrdered == null) return false;
            var items = order.CartOrdered.Items();
            if (items == null) return false;

            foreach (var item in items)
            {
                if (item.Product != null && item.Product.definition.id == VipMonthlyProductId)
                    return true;
            }
            return false;
        }
    }
}
