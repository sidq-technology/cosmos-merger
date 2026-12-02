using System;
using System.Collections.Generic;
using CosmosMerge.Audio;
using CosmosMerge.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace CosmosMerge.Gameplay
{
    /// <summary>
    /// Handles touch/mouse drag positioning, glowing predictive landing reticle + same-tier
    /// merge lock-on highlight, drag sparkle trails, orb swapping, and smooth dropping.
    /// </summary>
    public class DropController : MonoBehaviour
    {
        [SerializeField] private float dropCooldown = 0.42f;
        [SerializeField] private float idleHintDelaySeconds = 15f;
        [SerializeField] private LineRenderer aimLine;

        private MergeItem _pendingItem;
        private float _nextAllowedDropTime;
        private float _lastActivityTime;
        private bool _isDragging;
        private float _currentAimX;
        private float _lastSparkleX;

        private SpriteRenderer _landingGhostSr;
        private SpriteRenderer _mergeHighlightSr;
        private readonly List<RaycastHit2D> _castHits = new List<RaycastHit2D>(12);
        private readonly List<RaycastResult> _uiHits = new List<RaycastResult>();

        public bool HasPendingItem => _pendingItem != null;
        public int PendingTierIndex => _pendingItem != null ? _pendingItem.TierIndex : -1;
        public bool IsPlayerIdleHintActive { get; private set; }
        public event Action<bool> OnIdleHintChanged;

        private void SetIdleHintActive(bool active)
        {
            if (IsPlayerIdleHintActive == active) return;
            IsPlayerIdleHintActive = active;
            OnIdleHintChanged?.Invoke(active);
        }

        public bool UpgradePendingOrb()
        {
            var gm = GameManager.Instance;
            if (gm == null || _pendingItem == null || gm.ActiveTheme == null) return false;
            int nextTier = _pendingItem.TierIndex + 1;
            if (nextTier > Mathf.Min(5, gm.ActiveTheme.MaxTierIndex)) return false;

            ReplacePendingTier(nextTier);
            return true;
        }

        public void ReplacePendingTier(int tierIndex)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.ActiveTheme == null) return;
            Vector3 pos = _pendingItem != null ? _pendingItem.transform.position : new Vector3(_currentAimX, gm.dropSpawnY, 0f);
            PrepareNextItem(tierIndex);
            if (_pendingItem != null)
            {
                _currentAimX = ClampAimX(pos.x, _pendingItem.TierData.radius, gm.jarHalfWidth);
                _pendingItem.transform.position = new Vector3(_currentAimX, gm.dropSpawnY, 0f);
                _pendingItem.PlayMergePop();
                UpdateAimVisuals(gm);
            }
        }

        /// <summary>Returns X coordinate of an active orb matching pending tier for first-drop tutorials.</summary>
        public float GetSuggestedTutorialX()
        {
            var gm = GameManager.Instance;
            if (gm == null || _pendingItem == null) return 0f;
            float limit = Mathf.Max(0.1f, gm.jarHalfWidth - _pendingItem.TierData.radius - 0.08f);
            for (int i = 0; i < gm.ActiveItems.Count; i++)
            {
                var item = gm.ActiveItems[i];
                if (item != null && item.HasBeenDropped && !item.IsFrozen && item.TierIndex == _pendingItem.TierIndex)
                    return Mathf.Clamp(item.transform.position.x, -limit, limit);
            }
            return 0f;
        }

        private void Awake()
        {
            if (aimLine == null)
            {
                aimLine = gameObject.AddComponent<LineRenderer>();
                aimLine.positionCount = 2;
                aimLine.startWidth = 0.036f;
                aimLine.endWidth = 0.036f;
                aimLine.textureMode = LineTextureMode.Tile;
                aimLine.useWorldSpace = true;
                aimLine.sortingOrder = 5;
                var shader = Shader.Find("Sprites/Default");
                if (shader != null)
                {
                    var mat = new Material(shader);
                    mat.mainTexture = SpriteFactory.GetDottedLineTexture();
                    aimLine.material = mat;
                }
            }
            aimLine.enabled = false;
            EnsureAimReticles();
        }

        private void EnsureAimReticles()
        {
            if (_landingGhostSr == null)
            {
                var ghostGo = new GameObject("Aim_LandingReticle");
                ghostGo.transform.SetParent(transform, false);
                _landingGhostSr = ghostGo.AddComponent<SpriteRenderer>();
                _landingGhostSr.sprite = SpriteFactory.GetGlowingRingSprite(Palette.NeonCyan);
                _landingGhostSr.sortingOrder = 6;
                ghostGo.SetActive(false);
            }

            if (_mergeHighlightSr == null)
            {
                var matchGo = new GameObject("Aim_MergeMatchHalo");
                matchGo.transform.SetParent(transform, false);
                _mergeHighlightSr = matchGo.AddComponent<SpriteRenderer>();
                _mergeMatchHaloConfig();
                matchGo.SetActive(false);
            }
        }

        private void _mergeMatchHaloConfig()
        {
            _mergeHighlightSr.sprite = SpriteFactory.GetGlowingRingSprite(Palette.FeverGold);
            _mergeHighlightSr.color = Palette.FeverGold;
            _mergeHighlightSr.sortingOrder = 9;
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Playing)
            {
                _isDragging = false;
                SetIdleHintActive(false);
                HideAimVisuals();
                return;
            }

            if (_pendingItem == null && Time.time >= _nextAllowedDropTime)
            {
                if (gm.CanSpawnAnotherDrop())
                    PrepareNextItem(gm.PopAndRollNextTier());
                else
                    HideAimVisuals();
            }

            if (_pendingItem == null)
            {
                SetIdleHintActive(false);
                HideAimVisuals();
                return;
            }

            bool idleNow = !_isDragging && (Time.unscaledTime - _lastActivityTime >= idleHintDelaySeconds);
            SetIdleHintActive(idleNow);

            // Gentle float & hover sway (stronger lively nudge after 15s idle)
            float amp = idleNow ? 0.068f : 0.032f;
            float freq = idleNow ? 6.2f : 3.4f;
            float hoverY = gm.dropSpawnY + Mathf.Sin(Time.unscaledTime * freq) * amp;
            _pendingItem.transform.position = new Vector3(_currentAimX, hoverY, 0f);

            var pointer = Pointer.current;
            if (pointer == null)
            {
                UpdateAimVisuals(gm);
                return;
            }

            Vector2 screenPos = pointer.position.ReadValue();

            if (pointer.press.wasPressedThisFrame)
            {
                _lastActivityTime = Time.unscaledTime;
                SetIdleHintActive(false);
                if (IsScreenPosOverUi(screenPos))
                {
                    _isDragging = false;
                    UpdateAimVisuals(gm);
                    return;
                }
                _isDragging = true;
                _lastSparkleX = _currentAimX;
                MoveAimToScreenX(screenPos);
            }
            else if (_isDragging && pointer.press.isPressed)
            {
                _lastActivityTime = Time.unscaledTime;
                MoveAimToScreenX(screenPos);
            }
            else if (_isDragging && pointer.press.wasReleasedThisFrame)
            {
                _lastActivityTime = Time.unscaledTime;
                _isDragging = false;
                ReleasePendingItem();
            }

            UpdateAimVisuals(gm);
        }

        public void PrepareNextItem(int tierIndex)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            ClearPending();
            _lastActivityTime = Time.unscaledTime;
            SetIdleHintActive(false);
            var tier = gm.ActiveTheme.GetTier(tierIndex);
            float clampedX = ClampAimX(_currentAimX, tier.radius, gm.jarHalfWidth);
            _currentAimX = clampedX;

            Vector3 spawnPos = new Vector3(clampedX, gm.dropSpawnY, 0f);
            _pendingItem = gm.SpawnItem(tierIndex, spawnPos, isDropped: false);
            UpdateAimVisuals(gm);
        }

        public void ClearPending()
        {
            if (_pendingItem != null)
            {
                GameManager.Instance?.RemoveItem(_pendingItem);
                _pendingItem.gameObject.SetActive(false);
                Destroy(_pendingItem.gameObject);
                _pendingItem = null;
            }
            HideAimVisuals();
        }

        /// <summary>
        /// Debug/test helper so automated PlayMode or CLI checks can drive drops cleanly.
        /// </summary>
        public void DropAtNormalizedX(float normalizedX)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Playing) return;
            if (_pendingItem == null) PrepareNextItem(gm.PopAndRollNextTier());
            float limit = Mathf.Max(0.1f, gm.jarHalfWidth - _pendingItem.TierData.radius - 0.06f);
            _currentAimX = Mathf.Clamp(normalizedX, -1f, 1f) * limit;
            _pendingItem.transform.position = new Vector3(_currentAimX, gm.dropSpawnY, 0f);
            ReleasePendingItem();
        }

        private void MoveAimToScreenX(Vector2 screenPos)
        {
            var cam = Camera.main;
            var gm = GameManager.Instance;
            if (cam == null || gm == null || _pendingItem == null) return;

            Vector3 world = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -cam.transform.position.z));
            _currentAimX = ClampAimX(world.x, _pendingItem.TierData.radius, gm.jarHalfWidth);
            _pendingItem.transform.position = new Vector3(_currentAimX, gm.dropSpawnY, 0f);

            if (Mathf.Abs(_currentAimX - _lastSparkleX) >= 0.42f)
            {
                _lastSparkleX = _currentAimX;
                gm.Vfx?.PlayImpactSparks(_pendingItem.transform.position, _pendingItem.TierData.accentColor);
            }
        }

        private void ReleasePendingItem()
        {
            if (_pendingItem == null) return;
            var dropPos = _pendingItem.transform.position;
            var accent = _pendingItem.TierData != null ? _pendingItem.TierData.accentColor : Palette.NeonCyan;
            _pendingItem.Drop();
            _pendingItem = null;
            _nextAllowedDropTime = Time.time + dropCooldown;
            HideAimVisuals();
            GameManager.Instance?.Vfx?.PlayTapRipple(dropPos, accent, 0.65f);
            AudioManager.Instance?.PlayDrop();
            GameManager.Instance?.NotifyItemDropped();
        }

        private void HideAimVisuals()
        {
            if (aimLine != null) aimLine.enabled = false;
            if (_landingGhostSr != null) _landingGhostSr.gameObject.SetActive(false);
            if (_mergeHighlightSr != null) _mergeHighlightSr.gameObject.SetActive(false);
        }

        private void UpdateAimVisuals(GameManager gm)
        {
            if (aimLine == null) return;
            if (_pendingItem == null || gm.State != GameState.Playing)
            {
                HideAimVisuals();
                return;
            }

            EnsureAimReticles();
            float r = _pendingItem.TierData.radius;
            float x = _pendingItem.transform.position.x;
            float topY = _pendingItem.transform.position.y - r * 1.15f;

            // Predict exact landing spot using CircleCast2D
            float bestLandY = gm.jarBottomY + r;
            MergeItem matchedMergeTarget = null;
            Vector2 origin = new Vector2(x, _pendingItem.transform.position.y);
            int hitCount = Physics2D.CircleCast(origin, r * 0.90f, Vector2.down, ContactFilter2D.noFilter, _castHits, 9.5f);
            float closestDist = float.MaxValue;
            MergeItem firstHitOrb = null;

            for (int i = 0; i < hitCount; i++)
            {
                var h = _castHits[i];
                if (h.collider == null || h.collider.isTrigger) continue;
                string colName = h.collider.gameObject.name;
                if (colName == "WallLeft" || colName == "WallRight") continue;

                if (h.collider.TryGetComponent<MergeItem>(out var other))
                {
                    if (!other.HasBeenDropped || other == _pendingItem) continue;
                    if (h.distance < closestDist)
                    {
                        closestDist = h.distance;
                        firstHitOrb = other;
                    }
                }
                else if (colName == "WallFloor" && h.distance < closestDist)
                {
                    closestDist = h.distance;
                    firstHitOrb = null;
                }
            }

            if (closestDist < float.MaxValue)
                bestLandY = Mathf.Max(gm.jarBottomY + r, origin.y - closestDist);

            if (firstHitOrb != null && !firstHitOrb.IsFrozen && !firstHitOrb.IsStoneBlocker && firstHitOrb.TierIndex == _pendingItem.TierIndex)
                matchedMergeTarget = firstHitOrb;

            bool hasMergeMatch = matchedMergeTarget != null;
            Color beamStartCol = hasMergeMatch
                ? new Color(Palette.AccentGold.r, Palette.AccentGold.g, Palette.AccentGold.b, 0.56f)
                : new Color(Palette.IceBlue.r, Palette.IceBlue.g, Palette.IceBlue.b, 0.24f);
            Color beamEndCol = hasMergeMatch
                ? new Color(Palette.AccentGold.r, Palette.AccentGold.g, Palette.AccentGold.b, 0.12f)
                : new Color(Palette.IceBlue.r, Palette.IceBlue.g, Palette.IceBlue.b, 0.04f);

            aimLine.enabled = true;
            aimLine.startColor = beamStartCol;
            aimLine.endColor = beamEndCol;
            aimLine.SetPosition(0, new Vector3(x, topY, 0f));
            aimLine.SetPosition(1, new Vector3(x, bestLandY, 0f));
            if (aimLine.material != null)
            {
                float span = Mathf.Max(0.25f, Mathf.Abs(topY - bestLandY));
                aimLine.material.mainTextureScale = new Vector2(span * 2.4f, 1f);
            }

            float pulse = 0.88f + 0.12f * Mathf.Sin(Time.unscaledTime * 6f);
            if (_landingGhostSr != null)
            {
                _landingGhostSr.gameObject.SetActive(true);
                _landingGhostSr.transform.position = new Vector3(x, bestLandY, 0f);
                float d = r * 2f * (hasMergeMatch ? pulse : 0.92f);
                _landingGhostSr.transform.localScale = new Vector3(d, d, 1f);
                Color gc = hasMergeMatch ? Palette.FeverGold : _pendingItem.TierData.accentColor;
                gc.a = hasMergeMatch ? 0.85f : 0.42f;
                _landingGhostSr.color = gc;
            }

            if (_mergeHighlightSr != null)
            {
                if (hasMergeMatch)
                {
                    _mergeHighlightSr.gameObject.SetActive(true);
                    _mergeHighlightSr.transform.position = matchedMergeTarget.transform.position;
                    float md = matchedMergeTarget.TierData.radius * 2.26f * pulse;
                    _mergeHighlightSr.transform.localScale = new Vector3(md, md, 1f);
                    Color hc = Palette.FeverGold;
                    hc.a = 0.65f + 0.30f * Mathf.Sin(Time.unscaledTime * 8f);
                    _mergeHighlightSr.color = hc;
                }
                else
                {
                    _mergeHighlightSr.gameObject.SetActive(false);
                }
            }
        }

        private static float ClampAimX(float desiredX, float itemRadius, float jarHalfWidth)
        {
            float limit = Mathf.Max(0.1f, jarHalfWidth - itemRadius - 0.06f);
            return Mathf.Clamp(desiredX, -limit, limit);
        }

        private bool IsScreenPosOverUi(Vector2 screenPos)
        {
            if (EventSystem.current == null) return false;
            _uiHits.Clear();
            var data = new PointerEventData(EventSystem.current) { position = screenPos };
            EventSystem.current.RaycastAll(data, _uiHits);
            return _uiHits.Count > 0;
        }
    }
}
