using System;
using System.Collections.Generic;
using CosmosMerge.Audio;
using CosmosMerge.Core;
using CosmosMerge.Monetization;
using UnityEngine;

namespace CosmosMerge.Gameplay
{
    public enum PowerUpKind
    {
        BlackHoleClear, // Pops smallest orbs
        MeteorStrike,   // Destroys highest threatening orb
        GravityShake,   // Shakes jar
        CosmicUpgrade   // Upgrades current orb in hand
    }

    /// <summary>
    /// Executes the 4 cosmic power-ups (100 Coins, VIP Free, or Rewarded Ad fallback).
    /// </summary>
    public class PowerUpController : MonoBehaviour
    {
        public const int CoinCostPerUse = 100;

        [SerializeField] private VfxController vfxController;
        [SerializeField] private DropController dropController;

        public void SetVfx(VfxController vfx) => vfxController = vfx;
        public void SetDropController(DropController dropper) => dropController = dropper;

        public void RequestPowerUp(PowerUpKind kind, Action<bool> onExecuted = null)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Playing)
            {
                onExecuted?.Invoke(false);
                return;
            }

            if (!CanExecuteNow(kind))
            {
                onExecuted?.Invoke(false);
                return;
            }

            var save = SaveService.Instance;
            bool isVip = save != null && save.Data.isVipActive;
            if (isVip)
            {
                ExecutePowerUp(kind);
                onExecuted?.Invoke(true);
                return;
            }

            // Use coin cost first if affordable, otherwise offer Rewarded Ad
            if (save != null && save.SpendCoins(CoinCostPerUse))
            {
                ExecutePowerUp(kind);
                onExecuted?.Invoke(true);
                return;
            }

            if (MonetizationCoordinator.Instance != null)
            {
                MonetizationCoordinator.Instance.RequestRewarded(kind.ToString(), granted =>
                {
                    if (granted)
                        ExecutePowerUp(kind);
                    onExecuted?.Invoke(granted);
                });
                return;
            }

            onExecuted?.Invoke(false);
        }

        public bool CanExecuteNow(PowerUpKind kind)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Playing) return false;

            if (kind == PowerUpKind.CosmicUpgrade)
            {
                if (dropController == null) dropController = FindAnyObjectByType<DropController>();
                return dropController != null && dropController.HasPendingItem &&
                       dropController.PendingTierIndex < Mathf.Min(5, gm.ActiveTheme.MaxTierIndex);
            }

            for (int i = 0; i < gm.ActiveItems.Count; i++)
            {
                if (gm.ActiveItems[i] != null && gm.ActiveItems[i].HasBeenDropped)
                    return true;
            }
            return false;
        }

        public bool TryShakeJar()
        {
            if (!CanExecuteNow(PowerUpKind.GravityShake)) return false;
            var save = SaveService.Instance;
            bool isVip = save != null && save.Data.isVipActive;
            if (!isVip && (save == null || !save.SpendCoins(CoinCostPerUse)))
            {
                if (save != null && save.Data.shakeCharges > 0)
                {
                    save.Data.shakeCharges--;
                    save.SaveLocal(false);
                }
                else return false;
            }
            ExecuteShakeJar();
            return true;
        }

        public bool TryPopSmallest()
        {
            if (!CanExecuteNow(PowerUpKind.BlackHoleClear)) return false;
            var save = SaveService.Instance;
            bool isVip = save != null && save.Data.isVipActive;
            if (!isVip && (save == null || !save.SpendCoins(CoinCostPerUse)))
            {
                if (save != null && save.Data.popCharges > 0)
                {
                    save.Data.popCharges--;
                    save.SaveLocal(false);
                }
                else return false;
            }
            ExecutePopSmallest();
            return true;
        }

        public void ExecutePowerUp(PowerUpKind kind)
        {
            switch (kind)
            {
                case PowerUpKind.BlackHoleClear:
                    ExecutePopSmallest();
                    break;
                case PowerUpKind.MeteorStrike:
                    ExecuteMeteorStrike();
                    break;
                case PowerUpKind.GravityShake:
                    ExecuteShakeJar();
                    break;
                case PowerUpKind.CosmicUpgrade:
                    ExecuteCosmicUpgrade();
                    break;
            }
        }

        public void ExecuteShakeJar()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            var items = gm.ActiveItems;
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item == null || !item.HasBeenDropped) continue;
                if (item.TryGetComponent<Rigidbody2D>(out var rb))
                {
                    Vector2 impulse = new Vector2(UnityEngine.Random.Range(-1.75f, 1.75f), UnityEngine.Random.Range(2.5f, 4.4f)) * rb.mass;
                    rb.AddForce(impulse, ForceMode2D.Impulse);
                }
            }

            vfxController?.ShakeCamera(0.13f, 0.26f);
            AudioManager.Instance?.PlayShake();
            AudioManager.Instance?.TriggerHaptic(20, 130);
        }

        public void ExecutePopSmallest()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            int minTier = int.MaxValue;
            var candidates = new List<MergeItem>();
            for (int i = 0; i < gm.ActiveItems.Count; i++)
            {
                var item = gm.ActiveItems[i];
                if (item == null || !item.HasBeenDropped || item.IsFrozen) continue;
                if (item.TierIndex < minTier)
                {
                    minTier = item.TierIndex;
                    candidates.Clear();
                    candidates.Add(item);
                }
                else if (item.TierIndex == minTier)
                {
                    candidates.Add(item);
                }
            }

            int popCount = Mathf.Min(4, candidates.Count);
            for (int i = 0; i < popCount; i++)
            {
                var target = candidates[i];
                if (target == null) continue;
                vfxController?.PlayBurst(target.transform.position, target.TierData.primaryColor, 12, 1.0f);
                gm.RemoveItem(target);
                Destroy(target.gameObject);
            }

            if (popCount > 0)
                AudioManager.Instance?.PlayMergePop(minTier + 2, 2);
        }

        public void ExecuteMeteorStrike()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            // Strike up to 2 highest-placed orbs near danger line to clear room
            var candidates = new List<MergeItem>();
            for (int i = 0; i < gm.ActiveItems.Count; i++)
            {
                var item = gm.ActiveItems[i];
                if (item == null || !item.HasBeenDropped) continue;
                candidates.Add(item);
            }

            candidates.Sort((a, b) => b.transform.position.y.CompareTo(a.transform.position.y));
            int strikeCount = Mathf.Min(2, candidates.Count);
            for (int i = 0; i < strikeCount; i++)
            {
                var target = candidates[i];
                if (target == null) continue;
                target.SetFrozen(false);
                vfxController?.PlayBurst(target.transform.position, Palette.WarnAmber, 22, 1.35f);
                gm.RemoveItem(target);
                Destroy(target.gameObject);
            }

            if (strikeCount > 0)
            {
                vfxController?.ShakeCamera(0.11f, 0.20f);
                AudioManager.Instance?.PlayDiscoverySting();
            }
        }

        public void ExecuteCosmicUpgrade()
        {
            if (dropController == null) dropController = FindAnyObjectByType<DropController>();
            if (dropController != null && dropController.UpgradePendingOrb())
            {
                vfxController?.PlayBurst(dropController.transform.position, Palette.NeonMagenta, 10, 0.7f);
                AudioManager.Instance?.PlayDiscoverySting();
            }
        }
    }
}
