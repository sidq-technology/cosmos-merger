using System.Collections;
using System.Collections.Generic;
using CosmosMerge.Core;
using TMPro;
using UnityEngine;

namespace CosmosMerge.Gameplay
{
    /// <summary>
    /// Pooled 2D ParticleSystem bursts and subtle camera shake for merge game feel.
    /// </summary>
    public class VfxController : MonoBehaviour
    {
        private ParticleSystem _burstSystem;
        private ParticleSystem _ambientMotes;
        private Sprite _starburstSprite;
        private Sprite _ringSprite;
        private Vector3 _camBasePos;
        private bool _hasCamBasePos;
        private Coroutine _shakeRoutine;
        private readonly Queue<SpriteRenderer> _spritePool = new Queue<SpriteRenderer>();
        private readonly Queue<TextMeshPro> _tmpPool = new Queue<TextMeshPro>();

        private SpriteRenderer RentSprite(string name, Sprite sprite, int sortingOrder)
        {
            SpriteRenderer sr = null;
            while (_spritePool.Count > 0 && sr == null)
                sr = _spritePool.Dequeue();

            if (sr == null)
            {
                var go = new GameObject(name);
                go.transform.SetParent(transform);
                sr = go.AddComponent<SpriteRenderer>();
            }
            sr.gameObject.name = name;
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            sr.transform.rotation = Quaternion.identity;
            sr.transform.localScale = Vector3.one;
            sr.gameObject.SetActive(true);
            return sr;
        }

        private void ReturnSprite(SpriteRenderer sr)
        {
            if (sr == null) return;
            sr.gameObject.SetActive(false);
            if (_spritePool.Count < 32)
                _spritePool.Enqueue(sr);
            else
                Destroy(sr.gameObject);
        }

        private TextMeshPro RentTmp(string name, int sortingOrder)
        {
            TextMeshPro tmp = null;
            while (_tmpPool.Count > 0 && tmp == null)
                tmp = _tmpPool.Dequeue();

            if (tmp == null)
            {
                var go = new GameObject(name);
                go.transform.SetParent(transform);
                tmp = go.AddComponent<TextMeshPro>();
            }
            tmp.gameObject.name = name;
            tmp.sortingOrder = sortingOrder;
            tmp.transform.localScale = Vector3.one;
            tmp.gameObject.SetActive(true);
            return tmp;
        }

        private void ReturnTmp(TextMeshPro tmp)
        {
            if (tmp == null) return;
            tmp.gameObject.SetActive(false);
            if (_tmpPool.Count < 24)
                _tmpPool.Enqueue(tmp);
            else
                Destroy(tmp.gameObject);
        }

        private void Awake()
        {
            EnsureBurstSystem();
            EnsureAmbientMotes();
            _starburstSprite = Resources.Load<Sprite>("Cosmic/StarburstVfx");
            _ringSprite = SpriteFactory.GetGlowingRingSprite(Palette.AccentGold);
        }

        public void PlayBurst(Vector3 worldPos, Color color, int count = 12, float impactScale = 1f)
        {
            EnsureBurstSystem();
            if (_burstSystem != null)
            {
                _burstSystem.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
                var main = _burstSystem.main;
                main.startColor = new ParticleSystem.MinMaxGradient(
                    color,
                    Color.Lerp(color, Palette.AccentGold, 0.55f));
                _burstSystem.Emit(Mathf.Clamp(count, 6, 42));
            }

            if (impactScale >= 0.9f)
                StartCoroutine(PlayStarburstFlashRoutine(worldPos, color, impactScale));
        }

        private IEnumerator PlayStarburstFlashRoutine(Vector3 worldPos, Color tint, float scale)
        {
            if (_starburstSprite == null) _starburstSprite = Resources.Load<Sprite>("Cosmic/StarburstVfx");
            if (_ringSprite == null) _ringSprite = SpriteFactory.GetGlowingRingSprite(Palette.AccentGold);

            var sr = RentSprite("VFX_StarburstFlash", _starburstSprite != null ? _starburstSprite : _ringSprite, 45);
            sr.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
            sr.color = Color.Lerp(Color.white, tint, 0.35f);

            var ringSr = RentSprite("VFX_ShockwaveRing", _ringSprite, 44);
            ringSr.transform.position = sr.transform.position;
            ringSr.color = Color.Lerp(Palette.NeonCyan, tint, 0.5f);

            float duration = 0.32f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - (1f - t) * (1f - t);

                float s = Mathf.Lerp(0.35f, 1.55f * scale, ease);
                sr.transform.localScale = new Vector3(s, s, 1f);
                sr.transform.Rotate(0f, 0f, 75f * Time.deltaTime);
                Color fc = sr.color;
                fc.a = Mathf.Clamp01(1f - t * 1.15f);
                sr.color = fc;

                float rs = Mathf.Lerp(0.25f, 2.0f * scale, ease);
                ringSr.transform.localScale = new Vector3(rs, rs, 1f);
                Color rc = ringSr.color;
                rc.a = Mathf.Clamp01((1f - t) * 0.85f);
                ringSr.color = rc;

                yield return null;
            }

            ReturnSprite(sr);
            ReturnSprite(ringSr);
        }

        public void ShakeCamera(float amplitude, float duration)
        {
            if (SaveService.Instance != null && SaveService.Instance.Data.reducedMotion) return;
            var cam = Camera.main;
            if (cam == null) return;
            if (!_hasCamBasePos)
            {
                _camBasePos = cam.transform.position;
                _hasCamBasePos = true;
            }

            if (_shakeRoutine != null)
            {
                StopCoroutine(_shakeRoutine);
                cam.transform.position = _camBasePos;
            }
            _shakeRoutine = StartCoroutine(ShakeRoutine(cam, amplitude, duration));
        }

        private IEnumerator ShakeRoutine(Camera cam, float amplitude, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float damper = 1f - Mathf.Clamp01(elapsed / duration);
                Vector2 offset = Random.insideUnitCircle * (amplitude * damper);
                cam.transform.position = new Vector3(_camBasePos.x + offset.x, _camBasePos.y + offset.y, _camBasePos.z);
                yield return null;
            }
            cam.transform.position = _camBasePos;
            _shakeRoutine = null;
        }

        private void EnsureBurstSystem()
        {
            if (_burstSystem != null) return;

            var go = new GameObject("VFX_MergeBurst");
            go.transform.SetParent(transform);
            _burstSystem = go.AddComponent<ParticleSystem>();
            var main = _burstSystem.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 4.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
            main.gravityModifier = 0.65f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 200;

            var emission = _burstSystem.emission;
            emission.enabled = false;

            var shape = _burstSystem.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.12f;

            var sizeOverLifetime = _burstSystem.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            var curve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder = 40;
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.mainTexture = SpriteFactory.GetSoftGlowSprite().texture;
            renderer.material = mat;
        }

        public void PlayFloatingScore(Vector3 worldPos, int points, int combo = 1, bool isFever = false)
        {
            if (points <= 0) return;
            StartCoroutine(FloatingScoreRoutine(worldPos, points, combo, isFever));
        }

        private IEnumerator FloatingScoreRoutine(Vector3 worldPos, int points, int combo, bool isFever)
        {
            var tmp = RentTmp("VFX_ScorePopup", 55);
            var go = tmp.gameObject;
            go.transform.position = new Vector3(worldPos.x, worldPos.y + 0.15f, 0f);
            tmp.text = isFever
                ? $"+{points}\n2x FEVER!"
                : (combo >= 2 ? $"+{points}\nx{combo}!" : $"+{points}");
            tmp.fontSize = (combo >= 2 || isFever) ? 4.4f : 3.6f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = isFever ? Palette.FeverPink : (combo >= 2 ? Palette.AccentGold : Color.white);

            Vector3 startPos = go.transform.position;
            Vector3 endPos = startPos + new Vector3(0f, 0.95f, 0f);
            float duration = 0.72f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - (1f - t) * (1f - t);
                go.transform.position = Vector3.Lerp(startPos, endPos, ease);
                float scale = t < 0.2f ? Mathf.Lerp(0.55f, 1.18f, t / 0.2f) : Mathf.Lerp(1.18f, 0.95f, (t - 0.2f) / 0.8f);
                go.transform.localScale = Vector3.one * scale;
                Color c = tmp.color;
                c.a = t < 0.65f ? 1f : Mathf.Clamp01(1f - (t - 0.65f) / 0.35f);
                tmp.color = c;
                yield return null;
            }
            ReturnTmp(tmp);
        }

        /// <summary>Glowing tap ripple + sparkle burst anywhere the player taps in world space.</summary>
        public void PlayTapRipple(Vector3 worldPos, Color tint, float maxScale = 0.78f)
        {
            if (!gameObject.activeInHierarchy) return;
            StartCoroutine(TapRippleRoutine(worldPos, tint, maxScale));
        }

        private IEnumerator TapRippleRoutine(Vector3 worldPos, Color tint, float maxScale)
        {
            if (_ringSprite == null) _ringSprite = SpriteFactory.GetGlowingRingSprite(Palette.NeonCyan);
            var sr = RentSprite("VFX_TapRipple", _ringSprite, 38);
            var go = sr.gameObject;
            go.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
            sr.color = Color.Lerp(tint, Color.white, 0.35f);

            if (_burstSystem != null)
            {
                _burstSystem.transform.position = go.transform.position;
                var m = _burstSystem.main;
                m.startColor = new ParticleSystem.MinMaxGradient(tint, Color.white);
                _burstSystem.Emit(4);
            }

            float duration = 0.30f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - (1f - t) * (1f - t);
                float s = Mathf.Lerp(0.14f, maxScale, ease);
                go.transform.localScale = new Vector3(s, s, 1f);
                var c = sr.color;
                c.a = Mathf.Clamp01((1f - t) * 0.82f);
                sr.color = c;
                yield return null;
            }
            ReturnSprite(sr);
        }

        /// <summary>Emits small crisp collision sparks at orb impact point.</summary>
        public void PlayImpactSparks(Vector3 worldPos, Color tint)
        {
            EnsureBurstSystem();
            if (_burstSystem == null) return;
            _burstSystem.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
            var main = _burstSystem.main;
            main.startColor = new ParticleSystem.MinMaxGradient(Color.white, tint);
            _burstSystem.Emit(5);
        }

        /// <summary>Cinematic flaming meteor streak diving onto target orb before impact explosion.</summary>
        public void PlayPowerMeteor(Vector3 targetPos, System.Action onImpact)
        {
            StartCoroutine(PowerMeteorRoutine(targetPos, onImpact));
        }

        private IEnumerator PowerMeteorRoutine(Vector3 targetPos, System.Action onImpact)
        {
            var meteor = new GameObject("VFX_FlyingMeteor");
            Vector3 startPos = targetPos + new Vector3(2.8f, 5.4f, 0f);
            meteor.transform.position = startPos;
            var sr = meteor.AddComponent<SpriteRenderer>();
            sr.sprite = Resources.Load<Sprite>("Cosmic/Power_Meteor") ?? SpriteFactory.GetSoftGlowSprite();
            sr.sortingOrder = 60;
            meteor.transform.localScale = Vector3.one * 0.95f;

            var trail = meteor.AddComponent<TrailRenderer>();
            trail.time = 0.18f;
            trail.startWidth = 0.42f;
            trail.endWidth = 0.02f;
            trail.sortingOrder = 59;
            var sh = Shader.Find("Sprites/Default");
            if (sh != null) trail.material = new Material(sh);
            trail.startColor = Palette.FeverGold;
            trail.endColor = new Color(Palette.WarnAmber.r, Palette.WarnAmber.g, Palette.WarnAmber.b, 0f);

            float dur = 0.24f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float accel = t * t;
                meteor.transform.position = Vector3.Lerp(startPos, targetPos, accel);
                meteor.transform.Rotate(0f, 0f, 360f * Time.unscaledDeltaTime);
                yield return null;
            }

            onImpact?.Invoke();
            PlayBurst(targetPos, Palette.WarnAmber, 22, 1.45f);
            Destroy(meteor);
        }

        /// <summary>Floating celebratory popup when 2x Cosmic Fever activates.</summary>
        public void PlayCosmicFeverBanner(Vector3 worldPos)
        {
            StartCoroutine(FeverBannerRoutine(worldPos));
        }

        private IEnumerator FeverBannerRoutine(Vector3 worldPos)
        {
            PlayBurst(worldPos, Palette.FeverGold, 28, 1.65f);
            var go = new GameObject("VFX_FeverBanner");
            go.transform.position = new Vector3(0f, 0.8f, 0f);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = "COSMIC FEVER!\n2X SCORE";
            tmp.fontSize = 6.2f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Palette.FeverGold;
            tmp.sortingOrder = 65;

            float dur = 1.05f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float pop = t < 0.25f ? Ease.OutBack(t / 0.25f) : 1f;
                go.transform.localScale = Vector3.one * Mathf.Lerp(0.55f, 1.12f, pop);
                go.transform.position = new Vector3(0f, Mathf.Lerp(0.5f, 1.35f, t), 0f);
                var c = Color.Lerp(Palette.FeverGold, Palette.FeverPink, Mathf.PingPong(t * 3f, 1f));
                c.a = t < 0.7f ? 1f : Mathf.Clamp01(1f - (t - 0.7f) / 0.3f);
                tmp.color = c;
                yield return null;
            }
            Destroy(go);
        }

        private void EnsureAmbientMotes()
        {
            if (_ambientMotes != null) return;

            var go = new GameObject("VFX_CosmicMotes");
            go.transform.SetParent(transform);
            go.transform.position = new Vector3(0f, 0.35f, 0f);
            _ambientMotes = go.AddComponent<ParticleSystem>();
            var main = _ambientMotes.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.2f, 5.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.12f, 0.34f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.34f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.95f, 0.75f, 0.92f),
                new Color(Palette.NeonCyan.r, Palette.NeonCyan.g, Palette.NeonCyan.b, 0.92f));
            main.maxParticles = 50;

            var emission = _ambientMotes.emission;
            emission.rateOverTime = 9.5f;

            var colOverLifetime = _ambientMotes.colorOverLifetime;
            colOverLifetime.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Palette.AccentGold, 0.5f), new GradientColorKey(Palette.NeonCyan, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.95f, 0.35f), new GradientAlphaKey(0.35f, 0.65f), new GradientAlphaKey(0.9f, 0.8f), new GradientAlphaKey(0f, 1f) });
            colOverLifetime.color = new ParticleSystem.MinMaxGradient(grad);

            var sizeOverLifetime = _ambientMotes.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f,
                new AnimationCurve(new Keyframe(0f, 0.3f), new Keyframe(0.45f, 1.15f), new Keyframe(0.7f, 0.6f), new Keyframe(0.85f, 1.05f), new Keyframe(1f, 0f)));

            var shape = _ambientMotes.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(6.4f, 11.2f, 0.1f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder = -5;
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.mainTexture = SpriteFactory.GetTwinkleStarSprite().texture;
            renderer.material = mat;
        }
    }
}
