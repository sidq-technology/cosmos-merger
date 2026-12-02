using CosmosMerge.Audio;
using CosmosMerge.Core;
using UnityEngine;

namespace CosmosMerge.Gameplay
{
    /// <summary>
    /// Tracks settled orbs resting above the danger line, triggers pulsing Danger Heartbeat
    /// visuals & audio warnings, and ends the run only after the continuous grace period elapses.
    /// </summary>
    public class DangerLineDetector : MonoBehaviour
    {
        [SerializeField] private float dangerGraceSeconds = 2.4f;
        [SerializeField] private SpriteRenderer lineRenderer;

        private float _elapsedDanger;
        private float _nextHeartbeatAt;
        private float _baseScaleY = 0.06f;

        public float NormalizedDanger => Mathf.Clamp01(_elapsedDanger / dangerGraceSeconds);

        public void SetLineRenderer(SpriteRenderer sr)
        {
            lineRenderer = sr;
            if (sr != null)
                _baseScaleY = Mathf.Max(0.04f, sr.transform.localScale.y);
        }

        public void ResetTimer()
        {
            _elapsedDanger = 0f;
            _nextHeartbeatAt = 0f;
            UpdateVisual(0f);
            SpaceAtmosphereController.Instance?.SetDangerLevel(0f);
        }

        public static bool IsItemOverDangerLine(float centerY, float radius, float dangerLineY)
            => (centerY + radius) >= dangerLineY;

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Playing) return;

            bool anyOver = false;
            var items = gm.ActiveItems;
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item == null || !item.HasSettled) continue;

                if (IsItemOverDangerLine(item.transform.position.y, item.TierData.radius, gm.dangerLineY))
                {
                    anyOver = true;
                    break;
                }
            }

            if (anyOver)
            {
                _elapsedDanger += Time.deltaTime;
                float ratio = NormalizedDanger;
                UpdateVisual(ratio);
                SpaceAtmosphereController.Instance?.SetDangerLevel(ratio);

                if (ratio >= 0.40f && Time.unscaledTime >= _nextHeartbeatAt)
                {
                    _nextHeartbeatAt = Time.unscaledTime + (ratio > 0.75f ? 0.45f : 0.68f);
                    AudioManager.Instance?.PlayDangerHeartbeat();
                }

                if (_elapsedDanger >= dangerGraceSeconds)
                {
                    _elapsedDanger = 0f;
                    SpaceAtmosphereController.Instance?.SetDangerLevel(0f);
                    gm.TriggerGameOver();
                }
            }
            else if (_elapsedDanger > 0f)
            {
                _elapsedDanger = Mathf.Max(0f, _elapsedDanger - Time.deltaTime * 2f);
                float ratio = NormalizedDanger;
                UpdateVisual(ratio);
                SpaceAtmosphereController.Instance?.SetDangerLevel(ratio);
            }
        }

        private void UpdateVisual(float dangerRatio)
        {
            if (lineRenderer == null) return;
            float pulse = dangerRatio > 0.05f ? (0.5f + 0.5f * Mathf.Sin(Time.time * 12f)) : 0f;
            Color restCol = Color.Lerp(Palette.RestDangerLine, Palette.DangerRed, Mathf.Clamp01(dangerRatio * 1.4f));
            restCol.a = dangerRatio > 0.05f
                ? 0.45f + 0.55f * Mathf.Max(dangerRatio, pulse * dangerRatio)
                : Palette.RestDangerLine.a;
            lineRenderer.color = restCol;

            var s = lineRenderer.transform.localScale;
            s.y = dangerRatio > 0.05f
                ? _baseScaleY * (0.7f + dangerRatio * (0.5f + 0.7f * pulse))
                : _baseScaleY * 0.42f;
            lineRenderer.transform.localScale = s;
        }
    }
}
