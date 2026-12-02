using UnityEngine;

namespace CosmosMerge.UI
{
    /// <summary>
    /// Fits this RectTransform cleanly inside Screen.safeArea (notches, display cutouts,
    /// gesture navigation bars) while allowing background canvases to remain edge-to-edge.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rt;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreen;

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            Apply();
        }

        private void OnEnable() => Apply();

        private void Update()
        {
            if (Screen.safeArea != _lastSafeArea ||
                Screen.width != _lastScreen.x ||
                Screen.height != _lastScreen.y)
            {
                Apply();
            }
        }

        public static (Vector2 min, Vector2 max) ComputeSafeAnchors(Rect safeArea, int screenW, int screenH)
        {
            if (screenW <= 0 || screenH <= 0) return (Vector2.zero, Vector2.one);
            Vector2 min = new Vector2(Mathf.Clamp01(safeArea.x / screenW), Mathf.Clamp01(safeArea.y / screenH));
            Vector2 max = new Vector2(Mathf.Clamp01(safeArea.xMax / screenW), Mathf.Clamp01(safeArea.yMax / screenH));
            return (min, max);
        }

        public void Apply()
        {
            if (_rt == null) _rt = GetComponent<RectTransform>();
            if (_rt == null || Screen.width <= 0 || Screen.height <= 0) return;

            Rect sa = Screen.safeArea;
            _lastSafeArea = sa;
            _lastScreen = new Vector2Int(Screen.width, Screen.height);

            var (min, max) = ComputeSafeAnchors(sa, Screen.width, Screen.height);
            _rt.anchorMin = min;
            _rt.anchorMax = max;
            _rt.offsetMin = Vector2.zero;
            _rt.offsetMax = Vector2.zero;
        }
    }
}
