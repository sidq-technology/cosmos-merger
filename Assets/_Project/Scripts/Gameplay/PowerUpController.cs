using System.Collections.Generic;
using CosmosMerge.Audio;
using CosmosMerge.Core;
using UnityEngine;

namespace CosmosMerge.Gameplay
{
    /// <summary>
    /// Executes Shake Jar and Pop Smallest power-ups using free charges, VIP pass,
    /// or Rewarded Ad completion callbacks.
    /// </summary>
    public class PowerUpController : MonoBehaviour
    {
        [SerializeField] private VfxController vfxController;

        public void SetVfx(VfxController vfx) => vfxController = vfx;

        public bool TryShakeJar()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Playing) return false;

            var save = SaveService.Instance;
            bool isVip = save != null && save.Data.isVipActive;
            if (!isVip)
            {
                if (save == null || save.Data.shakeCharges <= 0) return false;
                save.Data.shakeCharges--;
                save.SaveLocal(false);
            }

            ExecuteShakeJar();
            return true;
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
                    Vector2 impulse = new Vector2(Random.Range(-1.6f, 1.6f), Random.Range(2.4f, 4.2f)) * rb.mass;
                    rb.AddForce(impulse, ForceMode2D.Impulse);
                }
            }

            vfxController?.ShakeCamera(0.12f, 0.25f);
            AudioManager.Instance?.PlayShake();
        }

        public bool TryPopSmallest()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Playing) return false;

            bool hasAnyDropped = false;
            for (int i = 0; i < gm.ActiveItems.Count; i++)
            {
                if (gm.ActiveItems[i] != null && gm.ActiveItems[i].HasBeenDropped)
                {
                    hasAnyDropped = true;
                    break;
                }
            }
            if (!hasAnyDropped) return false;

            var save = SaveService.Instance;
            bool isVip = save != null && save.Data.isVipActive;
            if (!isVip)
            {
                if (save == null || save.Data.popCharges <= 0) return false;
                save.Data.popCharges--;
                save.SaveLocal(false);
            }

            ExecutePopSmallest();
            return true;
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
                if (item == null || !item.HasBeenDropped) continue;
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
                vfxController?.PlayBurst(target.transform.position, target.TierData.primaryColor, 10);
                gm.RemoveItem(target);
                Destroy(target.gameObject);
            }

            if (popCount > 0)
                AudioManager.Instance?.PlayMergePop(minTier + 2);
        }
    }
}
