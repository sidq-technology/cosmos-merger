using System;
using System.Collections;
using System.Collections.Generic;
using CosmosMerge.Audio;
using CosmosMerge.Core;
using CosmosMerge.Monetization;
using UnityEngine;

namespace CosmosMerge.Gameplay
{
    public enum PowerUpKind
    {
        BlackHoleClear, // Pops smallest orbs via swirling black-hole vortex
        MeteorStrike,   // Launches flaming meteor at highest threatening orbs
        GravityShake,   // Physically shakes jar & boosts orbs
        CosmicUpgrade   // Upgrades current orb in hand
    }

    /// <summary>
    /// Executes the 4 cosmic power-ups with rich visual animations (Black Hole vortex pull,
    /// diving Meteor strike, Jar Shake, and Cosmic Upgrade).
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

            SpaceAtmosphereController.Instance?.TriggerJarShake(0.30f);
            SpaceAtmosphereController.Instance?.TriggerAuroraPulse(Palette.NeonCyan, 0.70f);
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
                if (item == null || !item.HasBeenDropped || item.IsFrozen || item.IsStoneBlocker) continue;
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
            if (popCount == 0) return;

            var targets = candidates.GetRange(0, popCount);
            AudioManager.Instance?.PlayPowerWhoosh(0.85f);
            StartCoroutine(BlackHolePullRoutine(gm, targets, minTier));
        }

        private IEnumerator BlackHolePullRoutine(GameManager gm, List<MergeItem> targets, int minTier)
        {
            Vector3 vortexPos = Vector3.zero;
            int valid = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i] != null)
                {
                    vortexPos += targets[i].transform.position;
                    targets[i].SetPhysicsActive(false);
                    gm.RemoveItem(targets[i]);
                    valid++;
                }
            }
            if (valid == 0) yield break;
            vortexPos /= valid;

            var holeGo = new GameObject("VFX_BlackHoleVortex");
            holeGo.transform.position = vortexPos;
            var holeSr = holeGo.AddComponent<SpriteRenderer>();
            holeSr.sprite = Resources.Load<Sprite>("Cosmic/Power_BlackHole") ?? SpriteFactory.GetGlowingRingSprite(Palette.VipPurple);
            holeSr.sortingOrder = 58;

            var startPositions = new Vector3[targets.Count];
            var startScales = new Vector3[targets.Count];
            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i] != null)
                {
                    startPositions[i] = targets[i].transform.position;
                    startScales[i] = targets[i].transform.localScale;
                }
            }

            float dur = 0.28f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float ease = t * t;
                holeGo.transform.Rotate(0f, 0f, -540f * Time.unscaledDeltaTime);
                float holeScale = Mathf.Sin(t * Mathf.PI) * 1.35f + 0.35f;
                holeGo.transform.localScale = Vector3.one * holeScale;

                for (int i = 0; i < targets.Count; i++)
                {
                    if (targets[i] == null) continue;
                    targets[i].transform.position = Vector3.Lerp(startPositions[i], vortexPos, ease);
                    targets[i].transform.localScale = Vector3.Lerp(startScales[i], Vector3.zero, ease);
                }
                yield return null;
            }

            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i] != null) Destroy(targets[i].gameObject);
            }
            Destroy(holeGo);

            vfxController?.PlayBurst(vortexPos, Palette.VipPurple, 20, 1.30f);
            SpaceAtmosphereController.Instance?.TriggerAuroraPulse(Palette.VipPurple, 0.78f);
            AudioManager.Instance?.PlayMergePop(minTier + 2, 2);
        }

        public void ExecuteMeteorStrike()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            var candidates = new List<MergeItem>();
            for (int i = 0; i < gm.ActiveItems.Count; i++)
            {
                var item = gm.ActiveItems[i];
                if (item != null && item.HasBeenDropped)
                    candidates.Add(item);
            }

            candidates.Sort((a, b) => b.transform.position.y.CompareTo(a.transform.position.y));
            int strikeCount = Mathf.Min(2, candidates.Count);
            if (strikeCount == 0) return;

            AudioManager.Instance?.PlayPowerWhoosh(1.1f);
            for (int i = 0; i < strikeCount; i++)
            {
                var target = candidates[i];
                if (target == null) continue;
                Vector3 hitPos = target.transform.position;
                if (vfxController != null)
                {
                    vfxController.PlayPowerMeteor(hitPos, () =>
                    {
                        if (target != null)
                        {
                            bool wasFrozen = target.IsFrozen;
                            bool wasStone = target.IsStoneBlocker;
                            target.SetFrozen(false);
                            if (wasFrozen) gm.NotifyFrozenOrbThawed();
                            if (wasStone) gm.AddScore(25);
                            gm.RemoveItem(target);
                            Destroy(target.gameObject);
                        }
                        vfxController.ShakeCamera(0.11f, 0.20f);
                        SpaceAtmosphereController.Instance?.TriggerAuroraPulse(Palette.WarnAmber, 0.85f);
                        AudioManager.Instance?.PlayDiscoverySting();
                    });
                }
                else
                {
                    bool wasFrozen = target.IsFrozen;
                    bool wasStone = target.IsStoneBlocker;
                    target.SetFrozen(false);
                    if (wasFrozen) gm.NotifyFrozenOrbThawed();
                    if (wasStone) gm.AddScore(25);
                    gm.RemoveItem(target);
                    Destroy(target.gameObject);
                }
            }
        }

        public void ExecuteCosmicUpgrade()
        {
            if (dropController == null) dropController = FindAnyObjectByType<DropController>();
            if (dropController != null && dropController.UpgradePendingOrb())
            {
                Vector3 pos = new Vector3(0f, GameManager.Instance != null ? GameManager.Instance.dropSpawnY : 3.05f, 0f);
                vfxController?.PlayBurst(pos, Palette.NeonMagenta, 14, 0.9f);
                vfxController?.PlayTapRipple(pos, Palette.FeverGold, 1.1f);
                AudioManager.Instance?.PlayPowerWhoosh(1.30f);
                AudioManager.Instance?.PlayDiscoverySting();
            }
        }
    }
}
