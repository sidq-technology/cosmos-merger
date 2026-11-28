using CosmosMerge.Core;
using UnityEngine;

namespace CosmosMerge.Gameplay
{
    /// <summary>
    /// Tracks settled orbs resting above the danger line and triggers Game Over
    /// only after the grace period elapses continuously.
    /// </summary>
    public class DangerLineDetector : MonoBehaviour
    {
        [SerializeField] private float dangerGraceSeconds = 2.4f;
        [SerializeField] private SpriteRenderer lineRenderer;

        private float _elapsedDanger;

        public float NormalizedDanger => Mathf.Clamp01(_elapsedDanger / dangerGraceSeconds);

        public void SetLineRenderer(SpriteRenderer sr) => lineRenderer = sr;

        public void ResetTimer()
        {
            _elapsedDanger = 0f;
            UpdateVisual(0f);
        }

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

                float topEdge = item.transform.position.y + item.TierData.radius * 0.55f;
                if (topEdge >= gm.dangerLineY)
                {
                    anyOver = true;
                    break;
                }
            }

            if (anyOver)
            {
                _elapsedDanger += Time.deltaTime;
                UpdateVisual(NormalizedDanger);
                if (_elapsedDanger >= dangerGraceSeconds)
                {
                    _elapsedDanger = 0f;
                    gm.TriggerGameOver();
                }
            }
            else if (_elapsedDanger > 0f)
            {
                _elapsedDanger = Mathf.Max(0f, _elapsedDanger - Time.deltaTime * 2f);
                UpdateVisual(NormalizedDanger);
            }
        }

        private void UpdateVisual(float dangerRatio)
        {
            if (lineRenderer == null) return;
            float pulse = dangerRatio > 0.05f ? (0.5f + 0.5f * Mathf.Sin(Time.time * 12f)) : 0f;
            Color baseCol = new Color(Palette.DangerRed.r, Palette.DangerRed.g, Palette.DangerRed.b, 0.35f + 0.65f * Mathf.Max(dangerRatio, pulse * dangerRatio));
            lineRenderer.color = baseCol;
        }
    }
}
