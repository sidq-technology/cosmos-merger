using UnityEngine;

namespace CosmosMerge.Gameplay
{
    /// <summary>
    /// Slowly drifts and breathes the cosmic nebula sky layers so the background feels
    /// like a living universe without distracting from foreground merge physics.
    /// </summary>
    public class SpaceAtmosphereController : MonoBehaviour
    {
        [SerializeField] private Transform primaryBackdrop;
        [SerializeField] private Transform secondaryStarLayer;

        private Vector3 _basePos1;
        private Vector3 _baseScale1;
        private Vector3 _basePos2;
        private bool _initialized;

        public void Configure(Transform primary, Transform secondary)
        {
            primaryBackdrop = primary;
            secondaryStarLayer = secondary;
            CaptureBases();
        }

        private void Start()
        {
            if (!_initialized) CaptureBases();
        }

        private void CaptureBases()
        {
            if (primaryBackdrop != null)
            {
                _basePos1 = primaryBackdrop.position;
                _baseScale1 = primaryBackdrop.localScale;
            }
            if (secondaryStarLayer != null)
            {
                _basePos2 = secondaryStarLayer.position;
            }
            _initialized = primaryBackdrop != null || secondaryStarLayer != null;
        }

        private void Update()
        {
            if (!_initialized) return;

            float t = Time.unscaledTime;
            if (primaryBackdrop != null)
            {
                // Gentle figure-eight nebula drift + breathing cosmic depth
                Vector3 drift = new Vector3(Mathf.Sin(t * 0.14f) * 0.34f, Mathf.Cos(t * 0.10f) * 0.28f, 0f);
                float breath = 1f + Mathf.Sin(t * 0.18f) * 0.03f;
                primaryBackdrop.position = _basePos1 + drift;
                primaryBackdrop.localScale = _baseScale1 * breath;
            }

            if (secondaryStarLayer != null)
            {
                // Parallax counter-drift + ultra-slow celestial rotation
                Vector3 drift2 = new Vector3(Mathf.Cos(t * 0.11f) * 0.45f, Mathf.Sin(t * 0.13f) * 0.36f, 0f);
                secondaryStarLayer.position = _basePos2 + drift2;
                secondaryStarLayer.Rotate(0f, 0f, 0.9f * Time.unscaledDeltaTime);
            }
        }
    }
}
