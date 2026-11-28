using System.Collections;
using CosmosMerge.Core;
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
        private Vector3 _camBasePos;
        private bool _hasCamBasePos;
        private Coroutine _shakeRoutine;

        private void Awake()
        {
            EnsureBurstSystem();
            EnsureAmbientMotes();
        }

        public void PlayBurst(Vector3 worldPos, Color color, int count = 12)
        {
            EnsureBurstSystem();
            if (_burstSystem == null) return;

            _burstSystem.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
            var main = _burstSystem.main;
            main.startColor = new ParticleSystem.MinMaxGradient(
                color,
                Color.Lerp(color, Palette.AccentGold, 0.45f));
            _burstSystem.Emit(Mathf.Clamp(count, 6, 40));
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

        private void EnsureAmbientMotes()
        {
            if (_ambientMotes != null) return;

            var go = new GameObject("VFX_CosmicMotes");
            go.transform.SetParent(transform);
            go.transform.position = new Vector3(0f, 0.5f, 0f);
            _ambientMotes = go.AddComponent<ParticleSystem>();
            var main = _ambientMotes.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
            main.startColor = new Color(Palette.UiTextPrimary.r, Palette.UiTextPrimary.g, Palette.UiTextPrimary.b, 0.22f);
            main.maxParticles = 28;

            var emission = _ambientMotes.emission;
            emission.rateOverTime = 4f;

            var shape = _ambientMotes.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(5.6f, 9.5f, 0.1f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder = 1;
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.mainTexture = SpriteFactory.GetSoftGlowSprite().texture;
            renderer.material = mat;
        }
    }
}
