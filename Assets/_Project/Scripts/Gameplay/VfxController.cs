using System.Collections;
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

            var flashGo = new GameObject("VFX_StarburstFlash");
            flashGo.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
            var sr = flashGo.AddComponent<SpriteRenderer>();
            sr.sprite = _starburstSprite != null ? _starburstSprite : _ringSprite;
            sr.color = Color.Lerp(Color.white, tint, 0.35f);
            sr.sortingOrder = 45;

            var ringGo = new GameObject("VFX_ShockwaveRing");
            ringGo.transform.position = flashGo.transform.position;
            var ringSr = ringGo.AddComponent<SpriteRenderer>();
            ringSr.sprite = _ringSprite;
            ringSr.color = Color.Lerp(Palette.NeonCyan, tint, 0.5f);
            ringSr.sortingOrder = 44;

            float duration = 0.32f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - (1f - t) * (1f - t);

                float s = Mathf.Lerp(0.35f, 1.55f * scale, ease);
                flashGo.transform.localScale = new Vector3(s, s, 1f);
                flashGo.transform.Rotate(0f, 0f, 75f * Time.deltaTime);
                Color fc = sr.color;
                fc.a = Mathf.Clamp01(1f - t * 1.15f);
                sr.color = fc;

                float rs = Mathf.Lerp(0.25f, 2.0f * scale, ease);
                ringGo.transform.localScale = new Vector3(rs, rs, 1f);
                Color rc = ringSr.color;
                rc.a = Mathf.Clamp01((1f - t) * 0.85f);
                ringSr.color = rc;

                yield return null;
            }

            Destroy(flashGo);
            Destroy(ringGo);
        }

        public void ShakeCamera(float amplitude, float duration)
        {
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

        public void PlayFloatingScore(Vector3 worldPos, int points, int combo = 1)
        {
            if (points <= 0) return;
            StartCoroutine(FloatingScoreRoutine(worldPos, points, combo));
        }

        private IEnumerator FloatingScoreRoutine(Vector3 worldPos, int points, int combo)
        {
            var go = new GameObject("VFX_ScorePopup");
            go.transform.position = new Vector3(worldPos.x, worldPos.y + 0.15f, 0f);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = combo >= 2 ? $"+{points}\nx{combo}!" : $"+{points}";
            tmp.fontSize = combo >= 2 ? 4.4f : 3.6f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = combo >= 2 ? Palette.AccentGold : Color.white;
            tmp.sortingOrder = 55;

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
