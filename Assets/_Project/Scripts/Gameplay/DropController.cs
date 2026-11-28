using System.Collections.Generic;
using CosmosMerge.Audio;
using CosmosMerge.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace CosmosMerge.Gameplay
{
    /// <summary>
    /// Handles touch/mouse drag positioning and item dropping using Unity's New Input System.
    /// </summary>
    public class DropController : MonoBehaviour
    {
        [SerializeField] private float dropCooldown = 0.42f;
        [SerializeField] private LineRenderer aimLine;

        private MergeItem _pendingItem;
        private float _nextAllowedDropTime;
        private bool _isDragging;
        private float _currentAimX;

        private readonly List<RaycastResult> _uiHits = new List<RaycastResult>();

        public bool HasPendingItem => _pendingItem != null;
        public int PendingTierIndex => _pendingItem != null ? _pendingItem.TierIndex : -1;

        public bool UpgradePendingOrb()
        {
            var gm = GameManager.Instance;
            if (gm == null || _pendingItem == null || gm.ActiveTheme == null) return false;
            int nextTier = _pendingItem.TierIndex + 1;
            if (nextTier > Mathf.Min(5, gm.ActiveTheme.MaxTierIndex)) return false;

            Vector3 pos = _pendingItem.transform.position;
            PrepareNextItem(nextTier);
            if (_pendingItem != null)
            {
                _pendingItem.transform.position = new Vector3(
                    ClampAimX(pos.x, _pendingItem.TierData.radius, gm.jarHalfWidth),
                    gm.dropSpawnY,
                    0f);
                _pendingItem.PlayMergePop();
            }
            return true;
        }

        private void Awake()
        {
            if (aimLine == null)
            {
                aimLine = gameObject.AddComponent<LineRenderer>();
                aimLine.positionCount = 2;
                aimLine.startWidth = 0.035f;
                aimLine.endWidth = 0.035f;
                aimLine.useWorldSpace = true;
                aimLine.sortingOrder = 5;
                var shader = Shader.Find("Sprites/Default");
                if (shader != null)
                    aimLine.material = new Material(shader);
                aimLine.startColor = Palette.AimLine;
                aimLine.endColor = new Color(Palette.AimLine.r, Palette.AimLine.g, Palette.AimLine.b, 0.05f);
            }
            aimLine.enabled = false;
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Playing)
            {
                _isDragging = false;
                if (aimLine != null) aimLine.enabled = false;
                return;
            }

            if (_pendingItem == null && Time.time >= _nextAllowedDropTime)
            {
                if (gm.CanSpawnAnotherDrop())
                    PrepareNextItem(gm.PopAndRollNextTier());
                else if (aimLine != null)
                    aimLine.enabled = false;
            }

            if (_pendingItem == null)
            {
                if (aimLine != null) aimLine.enabled = false;
                return;
            }

            var pointer = Pointer.current;
            if (pointer == null) return;

            Vector2 screenPos = pointer.position.ReadValue();

            if (pointer.press.wasPressedThisFrame)
            {
                if (IsScreenPosOverUi(screenPos))
                {
                    _isDragging = false;
                    return;
                }
                _isDragging = true;
                MoveAimToScreenX(screenPos);
            }
            else if (_isDragging && pointer.press.isPressed)
            {
                MoveAimToScreenX(screenPos);
            }
            else if (_isDragging && pointer.press.wasReleasedThisFrame)
            {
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
                Destroy(_pendingItem.gameObject);
                _pendingItem = null;
            }
            if (aimLine != null) aimLine.enabled = false;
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
        }

        private void ReleasePendingItem()
        {
            if (_pendingItem == null) return;
            _pendingItem.Drop();
            _pendingItem = null;
            _nextAllowedDropTime = Time.time + dropCooldown;
            if (aimLine != null) aimLine.enabled = false;
            AudioManager.Instance?.PlayDrop();
            GameManager.Instance?.NotifyItemDropped();
        }

        private void UpdateAimVisuals(GameManager gm)
        {
            if (aimLine == null) return;
            if (_pendingItem == null || gm.State != GameState.Playing)
            {
                aimLine.enabled = false;
                return;
            }

            aimLine.enabled = true;
            float x = _pendingItem.transform.position.x;
            aimLine.SetPosition(0, new Vector3(x, gm.dropSpawnY - _pendingItem.TierData.radius, 0f));
            aimLine.SetPosition(1, new Vector3(x, gm.jarBottomY + 0.1f, 0f));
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
