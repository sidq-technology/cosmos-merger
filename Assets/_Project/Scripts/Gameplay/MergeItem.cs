using System.Collections;
using CosmosMerge.Audio;
using CosmosMerge.Core;
using UnityEngine;

namespace CosmosMerge.Gameplay
{
    /// <summary>
    /// Individual physics orb in the jar. Uses Legacy 2D Physics (Rigidbody2D + CircleCollider2D)
    /// and a strict instance-ID tiebreaker so two colliding orbs never double-merge.
    /// Supports tactile collision tap audio and cryo-frozen challenge orbs.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(SpriteRenderer))]
    public class MergeItem : MonoBehaviour
    {
        private static int _nextUniqueId;

        private Rigidbody2D _rb;
        private CircleCollider2D _col;
        private SpriteRenderer _sr;
        private SpriteRenderer _iceOverlaySr;

        private bool _isMerging;
        private float _droppedAtTime = -1f;

        public int UniqueId { get; private set; }
        public MergeTierData TierData { get; private set; }
        public int TierIndex => TierData != null ? TierData.tierIndex : 0;
        public bool HasBeenDropped { get; private set; }
        public bool IsFrozen { get; private set; }
        public bool HasSettled => HasBeenDropped && !IsFrozen && (_droppedAtTime >= 0f && Time.time - _droppedAtTime > 1.1f);

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _col = GetComponent<CircleCollider2D>();
            _sr = GetComponent<SpriteRenderer>();
        }

        public void Initialize(string themeId, MergeTierData tier, PhysicsMaterial2D physMat, bool isDropped)
        {
            UniqueId = ++_nextUniqueId;
            TierData = tier;
            _isMerging = false;
            HasBeenDropped = isDropped;
            _droppedAtTime = isDropped ? Time.time : -1f;

            _sr.sprite = SpriteFactory.GetTierSprite(themeId, tier);
            _sr.color = Palette.SpriteIdentity;
            _sr.sortingOrder = 10 + tier.tierIndex;

            float diameter = tier.radius * 2f;
            transform.localScale = new Vector3(diameter, diameter, 1f);

            // Collider radius is 0.5 in local sprite space (diameter = 1 unit at scale 1)
            _col.radius = 0.5f;
            _col.sharedMaterial = physMat;

            _rb.mass = 0.8f + tier.tierIndex * 0.45f;
            _rb.gravityScale = 1.45f;
            _rb.linearDamping = 0.25f;
            _rb.angularDamping = 0.6f;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            SetFrozen(false);
            SetPhysicsActive(isDropped);
        }

        public void SetFrozen(bool frozen)
        {
            IsFrozen = frozen;
            if (frozen)
            {
                if (_iceOverlaySr == null)
                {
                    var iceGo = new GameObject("IceOverlay");
                    iceGo.transform.SetParent(transform, false);
                    iceGo.transform.localScale = Vector3.one * 1.08f;
                    _iceOverlaySr = iceGo.AddComponent<SpriteRenderer>();
                    _iceOverlaySr.sprite = SpriteFactory.GetIceOverlaySprite();
                    _iceOverlaySr.sortingOrder = _sr != null ? _sr.sortingOrder + 2 : 25;
                }
                _iceOverlaySr.gameObject.SetActive(true);
                if (_sr != null) _sr.color = Color.Lerp(Color.white, Palette.IceBlue, 0.35f);
            }
            else
            {
                if (_iceOverlaySr != null) _iceOverlaySr.gameObject.SetActive(false);
                if (_sr != null) _sr.color = Palette.SpriteIdentity;
            }
        }

        public void Drop()
        {
            HasBeenDropped = true;
            _droppedAtTime = Time.time;
            SetPhysicsActive(true);
        }

        public void SetPhysicsActive(bool active)
        {
            if (_rb == null) _rb = GetComponent<Rigidbody2D>();
            if (_col == null) _col = GetComponent<CircleCollider2D>();
            _rb.bodyType = active ? RigidbodyType2D.Dynamic : RigidbodyType2D.Kinematic;
            if (!active)
            {
                _rb.linearVelocity = Vector2.zero;
                _rb.angularVelocity = 0f;
            }
            _col.enabled = active;
        }

        public void PlayMergePop()
        {
            StopAllCoroutines();
            StartCoroutine(PopScaleRoutine());
        }

        private IEnumerator PopScaleRoutine()
        {
            float diameter = TierData != null ? TierData.radius * 2f : 1f;
            Vector3 target = new Vector3(diameter, diameter, 1f);
            Vector3 start = target * 0.45f;
            yield return Ease.Tween(0.24f, t =>
            {
                transform.localScale = Vector3.LerpUnclamped(start, target, t);
            }, Ease.OutBack, unscaled: false);
            transform.localScale = target;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (!HasBeenDropped || _isMerging) return;

            float impact = collision.relativeVelocity.magnitude;
            if (collision.collider.TryGetComponent<MergeItem>(out var other))
            {
                if (!other.HasBeenDropped || other._isMerging) return;

                if (!IsFrozen && !other.IsFrozen && other.TierIndex == TierIndex)
                {
                    // Deterministic tiebreaker prevents duplicate merges in the same physics step
                    if (UniqueId > other.UniqueId) return;
                    _isMerging = true;
                    other._isMerging = true;
                    GameManager.Instance?.HandleMerge(this, other);
                    return;
                }

                // Tactile "tuk-tuk" collision sound when different spheres bump
                if (UniqueId < other.UniqueId)
                    AudioManager.Instance?.PlayCollisionTap(impact, TierIndex);
                return;
            }

            // Soft "tuk" sound when hitting jar floor or neon walls
            AudioManager.Instance?.PlayCollisionTap(impact * 0.9f, TierIndex);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            // Fallback in case two items spawn already overlapping
            if (!HasBeenDropped || _isMerging || IsFrozen) return;
            if (!collision.collider.TryGetComponent<MergeItem>(out var other)) return;
            if (!other.HasBeenDropped || other._isMerging || other.IsFrozen) return;
            if (other.TierIndex != TierIndex) return;
            if (UniqueId > other.UniqueId) return;

            _isMerging = true;
            other._isMerging = true;
            GameManager.Instance?.HandleMerge(this, other);
        }
    }
}
