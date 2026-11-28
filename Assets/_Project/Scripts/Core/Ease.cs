using System;
using System.Collections;
using UnityEngine;

namespace CosmosMerge.Core
{
    /// <summary>
    /// Standard easing curves and unscaled-safe coroutine tween helper.
    /// </summary>
    public static class Ease
    {
        public static float OutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        public static float OutBack(float t)
        {
            t = Mathf.Clamp01(t);
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float x = t - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }

        public static float OutElastic(float t)
        {
            t = Mathf.Clamp01(t);
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            const float c4 = (2f * Mathf.PI) / 3f;
            return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
        }

        public static IEnumerator Tween(
            float duration,
            Action<float> apply,
            Func<float, float> ease,
            bool unscaled = true)
        {
            if (duration <= 0f)
            {
                apply?.Invoke(1f);
                yield break;
            }

            float t = 0f;
            while (t < 1f)
            {
                float dt = unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
                t += dt / duration;
                apply?.Invoke(ease(Mathf.Clamp01(t)));
                yield return null;
            }

            apply?.Invoke(1f);
        }
    }
}
