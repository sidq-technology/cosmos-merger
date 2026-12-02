using System.Collections;
using CosmosMerge.Audio;
using CosmosMerge.Core;
using UnityEngine;

namespace CosmosMerge.Gameplay
{
    /// <summary>
    /// Individual physics orb in the jar. Uses Legacy 2D Physics (Rigidbody2D + CircleCollider2D)
    /// and a separate visual child transform for physics-safe squash-and-stretch, glow halo,
    /// tactile collision tap audio, cryo-frozen challenge state, and tap-to-poke feedback.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class MergeItem : MonoBehaviour
    {
        private static int _nextUniqueId;

        private Rigidbody2D _rb;
        private CircleCollider2D _col;
        private Transform _visualRoot;
        private SpriteRenderer _sr;
        private SpriteRenderer _haloSr;
        private SpriteRenderer _iceOverlaySr;
        private TMPro.TextMeshPro _tierNumberBadge;
        private SpriteRenderer _tierBadgeBg;
        private Coroutine _visualAnimRoutine;
        private float _lastSquashTime = -10f;

        private string _themeId = "planets";
        private bool _isMerging;
        private float _droppedAtTime = -1f;

        public int UniqueId { get; private set; }
        public MergeTierData TierData { get; private set; }
        public int TierIndex => TierData != null ? TierData.tierIndex : 0;
        public bool HasBeenDropped { get; private set; }
        public bool IsFrozen { get; private set; }
        public bool IsStoneBlocker { get; private set; }
        public int StoneHp { get; private set; }
        public bool HasSettled => HasBeenDropped && !IsFrozen && !IsStoneBlocker && (_droppedAtTime >= 0f && Time.time - _droppedAtTime > 1.1f);

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _col = GetComponent<CircleCollider2D>();
            EnsureVisualHierarchy();
        }

        private void EnsureVisualHierarchy()
        {
            if (_rb == null) _rb = GetComponent<Rigidbody2D>();
            if (_col == null) _col = GetComponent<CircleCollider2D>();
            if (_visualRoot != null && _sr != null) return;

            var visGo = new GameObject("Visual");
            visGo.transform.SetParent(transform, false);
            _visualRoot = visGo.transform;
            _sr = visGo.AddComponent<SpriteRenderer>();

            var haloGo = new GameObject("TierHalo");
            haloGo.transform.SetParent(_visualRoot, false);
            haloGo.transform.localScale = Vector3.one * 1.48f;
            _haloSr = haloGo.AddComponent<SpriteRenderer>();
            _haloSr.sprite = SpriteFactory.GetSoftGlowSprite();
            _haloSr.gameObject.SetActive(false);

            // Disable any legacy SpriteRenderer directly on the root GO
            if (TryGetComponent<SpriteRenderer>(out var rootSr) && rootSr != _sr)
                rootSr.enabled = false;
        }

        public void Initialize(string themeId, MergeTierData tier, PhysicsMaterial2D physMat, bool isDropped, float gravityScale = 1.45f)
        {
            EnsureVisualHierarchy();

            _themeId = string.IsNullOrEmpty(themeId) ? "planets" : themeId;
            UniqueId = ++_nextUniqueId;
            TierData = tier;
            _isMerging = false;
            IsStoneBlocker = false;
            StoneHp = 0;
            HasBeenDropped = isDropped;
            _droppedAtTime = isDropped ? Time.time : -1f;

            _sr.sprite = SpriteFactory.GetTierSprite(themeId, tier);
            _sr.color = Palette.SpriteIdentity;
            _sr.sortingOrder = 10 + tier.tierIndex;
            RefreshAccessibilityBadge();

            if (_haloSr != null)
            {
                bool showHalo = tier.tierIndex >= 7;
                _haloSr.gameObject.SetActive(showHalo);
                if (showHalo)
                {
                    Color hc = tier.primaryColor;
                    hc.a = tier.tierIndex >= 9 ? 0.52f : 0.30f;
                    _haloSr.color = hc;
                    _haloSr.sortingOrder = _sr.sortingOrder - 1;
                }
            }

            float diameter = tier.radius * 2f;
            transform.localScale = new Vector3(diameter, diameter, 1f);
            _visualRoot.localScale = Vector3.one;

            // Collider radius is 0.5 in local sprite space (diameter = 1 unit at scale 1)
            _col.radius = 0.5f;
            _col.sharedMaterial = physMat;

            _rb.mass = 0.8f + tier.tierIndex * 0.45f;
            _rb.gravityScale = gravityScale;
            _rb.linearDamping = 0.25f;
            _rb.angularDamping = 0.6f;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            SetFrozen(false);
            SetPhysicsActive(isDropped);
        }

        public void SetStoneBlocker(int hp = 2)
        {
            EnsureVisualHierarchy();
            IsStoneBlocker = true;
            StoneHp = Mathf.Clamp(hp, 1, 2);
            SetFrozen(false);
            if (_haloSr != null) _haloSr.gameObject.SetActive(false);
            if (_sr != null)
            {
                _sr.sprite = SpriteFactory.GetStoneBlockerSprite(_themeId, StoneHp);
                _sr.color = Palette.SpriteIdentity;
            }
            RefreshAccessibilityBadge();
            if (_rb != null)
                _rb.mass = 2.4f;
        }

        /// <summary>Applies shockwave damage from a nearby merge; returns true when shattered.</summary>
        public bool DamageStoneBlocker(int amount = 1)
        {
            if (!IsStoneBlocker) return false;
            StoneHp = Mathf.Max(0, StoneHp - Mathf.Max(1, amount));
            if (StoneHp > 0)
            {
                if (_sr != null) _sr.sprite = SpriteFactory.GetStoneBlockerSprite(_themeId, StoneHp);
                PlaySquashStretch(1.18f, 0.84f, 0.20f);
                GameManager.Instance?.Vfx?.PlayImpactSparks(transform.position, Palette.WarnAmber);
                AudioManager.Instance?.PlayIceBreak();
                return false;
            }
            return true;
        }

        private void FixedUpdate()
        {
            if (!HasBeenDropped || _rb == null || !IsPhysicsRunning()) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Playing) return;
            float wave = gm.ActiveLateralWaveForce;
            if (Mathf.Abs(wave) > 0.001f)
            {
                float dir = Mathf.Sin(Time.time * 1.45f + UniqueId * 0.85f);
                _rb.AddForce(new Vector2(dir * wave * _rb.mass, 0f), ForceMode2D.Force);
            }
        }

        private bool IsPhysicsRunning() => _rb != null && _rb.bodyType == RigidbodyType2D.Dynamic;

        public void SetFrozen(bool frozen)
        {
            IsFrozen = frozen;
            EnsureVisualHierarchy();
            if (frozen)
            {
                if (_iceOverlaySr == null)
                {
                    var iceGo = new GameObject("IceOverlay");
                    iceGo.transform.SetParent(_visualRoot, false);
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
            PlaySquashStretch(0.90f, 1.12f, 0.16f);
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
            EnsureVisualHierarchy();
            StartVisualRoutine(PopScaleRoutine());
        }

        /// <summary>Cute jelly bounce when the player pokes a settled orb inside the jar.</summary>
        public void PlayPokeBounce()
        {
            if (_isMerging) return;
            PlaySquashStretch(1.20f, 0.82f, 0.24f);
            AudioManager.Instance?.PlayPlanetPoke(TierIndex);
        }

        public void PlaySquashStretch(float sx, float sy, float duration = 0.20f)
        {
            EnsureVisualHierarchy();
            if (!gameObject.activeInHierarchy) return;
            StartVisualRoutine(SquashRoutine(sx, sy, duration));
        }

        private void StartVisualRoutine(IEnumerator routine)
        {
            if (_visualAnimRoutine != null) StopCoroutine(_visualAnimRoutine);
            _visualAnimRoutine = StartCoroutine(routine);
        }

        private IEnumerator PopScaleRoutine()
        {
            Vector3 start = Vector3.one * 0.42f;
            yield return Ease.Tween(0.24f, t =>
            {
                _visualRoot.localScale = Vector3.LerpUnclamped(start, Vector3.one, t);
            }, Ease.OutBack, unscaled: false);
            _visualRoot.localScale = Vector3.one;
            _visualAnimRoutine = null;
        }

        private IEnumerator SquashRoutine(float sx, float sy, float duration)
        {
            Vector3 squashed = new Vector3(sx, sy, 1f);
            float half = duration * 0.35f;
            yield return Ease.Tween(half, t =>
            {
                _visualRoot.localScale = Vector3.Lerp(Vector3.one, squashed, t);
            }, Ease.OutCubic, unscaled: true);
            yield return Ease.Tween(duration - half, t =>
            {
                _visualRoot.localScale = Vector3.LerpUnclamped(squashed, Vector3.one, t);
            }, Ease.OutElastic, unscaled: true);
            _visualRoot.localScale = Vector3.one;
            _visualAnimRoutine = null;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (!HasBeenDropped || _isMerging) return;

            float impact = collision.relativeVelocity.magnitude;
            if (collision.collider.TryGetComponent<MergeItem>(out var other))
            {
                if (!other.HasBeenDropped || other._isMerging) return;

                if (!IsFrozen && !other.IsFrozen && !IsStoneBlocker && !other.IsStoneBlocker && other.TierIndex == TierIndex)
                {
                    // Deterministic tiebreaker prevents duplicate merges in the same physics step
                    if (UniqueId > other.UniqueId) return;
                    _isMerging = true;
                    other._isMerging = true;
                    GameManager.Instance?.HandleMerge(this, other);
                    return;
                }

                // Tactile "tuk-tuk" + visual squash & sparks on firm bump
                if (UniqueId < other.UniqueId)
                    AudioManager.Instance?.PlayCollisionTap(impact, TierIndex);

                if (impact > 2.6f && Time.time - _lastSquashTime > 0.25f)
                {
                    _lastSquashTime = Time.time;
                    PlaySquashStretch(1.12f, 0.89f, 0.18f);
                    if (UniqueId < other.UniqueId && collision.contactCount > 0)
                        GameManager.Instance?.Vfx?.PlayImpactSparks(collision.GetContact(0).point, TierData != null ? TierData.accentColor : Color.white);
                }
                return;
            }

            // Wall or floor bump
            AudioManager.Instance?.PlayCollisionTap(impact * 0.9f, TierIndex);
            if (impact > 2.8f && Time.time - _lastSquashTime > 0.25f)
            {
                _lastSquashTime = Time.time;
                PlaySquashStretch(1.13f, 0.88f, 0.18f);
                if (collision.contactCount > 0)
                    GameManager.Instance?.Vfx?.PlayImpactSparks(collision.GetContact(0).point, Palette.NeonCyan);
            }
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            // Fallback in case two items spawn already overlapping
            if (!HasBeenDropped || _isMerging || IsFrozen || IsStoneBlocker) return;
            if (!collision.collider.TryGetComponent<MergeItem>(out var other)) return;
            if (!other.HasBeenDropped || other._isMerging || other.IsFrozen || other.IsStoneBlocker) return;
            if (other.TierIndex != TierIndex) return;
            if (UniqueId > other.UniqueId) return;

            _isMerging = true;
            other._isMerging = true;
            GameManager.Instance?.HandleMerge(this, other);
        }

        /// <summary>Updates high-contrast numbered tier badge for colorblind accessibility.</summary>
        public void RefreshAccessibilityBadge()
        {
            EnsureVisualHierarchy();
            bool enabled = !IsStoneBlocker && SaveService.Instance != null && SaveService.Instance.Data.colorblindTierBadges;
            if (!enabled)
            {
                if (_tierNumberBadge != null) _tierNumberBadge.gameObject.SetActive(false);
                if (_tierBadgeBg != null) _tierBadgeBg.gameObject.SetActive(false);
                return;
            }

            if (_tierBadgeBg == null)
            {
                var bgGo = new GameObject("TierBadgeBg");
                bgGo.transform.SetParent(_visualRoot, false);
                bgGo.transform.localPosition = new Vector3(0f, -0.22f, -0.02f);
                bgGo.transform.localScale = new Vector3(0.38f, 0.38f, 1f);
                _tierBadgeBg = bgGo.AddComponent<SpriteRenderer>();
                _tierBadgeBg.sprite = SpriteFactory.GetCircleSprite("cb_tier_bg", new Color(0.03f, 0.05f, 0.14f, 0.90f), Palette.GlassStrokeFocus);
            }

            if (_tierNumberBadge == null)
            {
                var txtGo = new GameObject("TierNumberTxt");
                txtGo.transform.SetParent(_visualRoot, false);
                txtGo.transform.localPosition = new Vector3(0f, -0.22f, -0.04f);
                txtGo.transform.localScale = Vector3.one;
                _tierNumberBadge = txtGo.AddComponent<TMPro.TextMeshPro>();
                _tierNumberBadge.alignment = TMPro.TextAlignmentOptions.Center;
                _tierNumberBadge.fontSize = 2.4f;
                _tierNumberBadge.fontStyle = TMPro.FontStyles.Bold;
                _tierNumberBadge.color = Color.white;
                var rt = _tierNumberBadge.rectTransform;
                rt.sizeDelta = new Vector2(0.5f, 0.5f);
            }

            int baseSort = _sr != null ? _sr.sortingOrder : 12;
            _tierBadgeBg.sortingOrder = baseSort + 3;
            _tierBadgeBg.gameObject.SetActive(true);
            _tierNumberBadge.sortingOrder = baseSort + 4;
            _tierNumberBadge.text = (TierIndex + 1).ToString();
            _tierNumberBadge.gameObject.SetActive(true);
        }

        public static void RefreshAllAccessibilityBadges()
        {
            var all = FindObjectsByType<MergeItem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
                all[i].RefreshAccessibilityBadge();
        }
    }
}
