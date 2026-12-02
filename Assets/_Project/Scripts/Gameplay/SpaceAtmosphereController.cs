using System.Collections;
using CosmosMerge.Core;
using UnityEngine;

namespace CosmosMerge.Gameplay
{
    /// <summary>
    /// Drives living multi-world atmosphere across Space, Orchard Fruits, and Deep Ocean:
    /// theme-reactive backdrops, parallax drifting, shooting stars/fireflies/bubbles,
    /// combo aurora surges, Cosmic Fever rainbow glow, Danger heartbeat tint, and jar shake.
    /// </summary>
    public class SpaceAtmosphereController : MonoBehaviour
    {
        public static SpaceAtmosphereController Instance { get; private set; }

        [SerializeField] private Transform primaryBackdrop;
        [SerializeField] private Transform secondaryStarLayer;
        [SerializeField] private SpriteRenderer primaryRenderer;
        [SerializeField] private SpriteRenderer secondaryRenderer;
        [SerializeField] private SpriteRenderer jarFrameRenderer;
        [SerializeField] private SpriteRenderer jarBackRenderer;

        private Vector3 _basePos1;
        private Vector3 _baseScale1;
        private Vector3 _basePos2;
        private Vector3 _baseJarPos;
        private bool _initialized;

        private string _activeThemeId = "planets";
        private Color _baseFrameColor = Color.white;
        private Color _baseBackColor = new Color(0.043f, 0.031f, 0.118f, 0.50f);

        private float _pulseAlpha;
        private Color _pulseColor = Palette.NeonCyan;
        private bool _feverActive;
        private float _dangerRatio;
        private float _jarShakeTime;
        private float _nextShootingStarAt = 2.5f;

        private ParticleSystem _themeParticles;
        private ParticleSystemRenderer _themeParticleRenderer;

        private Sprite _spaceBg;
        private Sprite _fruitsBg;
        private Sprite _oceanBg;

        private void Awake()
        {
            Instance = this;
        }

        public void Configure(
            Transform primary,
            Transform secondary,
            SpriteRenderer jarFrame = null,
            SpriteRenderer jarBack = null)
        {
            primaryBackdrop = primary;
            secondaryStarLayer = secondary;
            primaryRenderer = primary != null ? primary.GetComponent<SpriteRenderer>() : null;
            secondaryRenderer = secondary != null ? secondary.GetComponent<SpriteRenderer>() : null;
            jarFrameRenderer = jarFrame;
            jarBackRenderer = jarBack;
            CaptureBases();
        }

        private void Start()
        {
            if (!_initialized) CaptureBases();
            LoadThemeSprites();
            EnsureThemeParticles();
            ApplyThemeMood(_activeThemeId);
        }

        private void LoadThemeSprites()
        {
            if (_spaceBg == null) _spaceBg = Resources.Load<Sprite>("Cosmic/SpaceBackdrop");
            if (_fruitsBg == null) _fruitsBg = Resources.Load<Sprite>("Cosmic/FruitsBackdrop");
            if (_oceanBg == null) _oceanBg = Resources.Load<Sprite>("Cosmic/OceanBackdrop");
        }

        private void CaptureBases()
        {
            if (primaryBackdrop != null)
            {
                _basePos1 = primaryBackdrop.position;
                _baseScale1 = primaryBackdrop.localScale;
                if (primaryRenderer == null) primaryRenderer = primaryBackdrop.GetComponent<SpriteRenderer>();
            }
            if (secondaryStarLayer != null)
            {
                _basePos2 = secondaryStarLayer.position;
                if (secondaryRenderer == null) secondaryRenderer = secondaryStarLayer.GetComponent<SpriteRenderer>();
            }
            if (jarFrameRenderer != null)
                _baseJarPos = transform.position;
            _initialized = primaryBackdrop != null || secondaryStarLayer != null;
        }

        /// <summary>Updates backdrop, parallax tint, jar rim mood, and drifting particles per world.</summary>
        public void ApplyThemeMood(string themeId)
        {
            _activeThemeId = string.IsNullOrEmpty(themeId) ? "planets" : themeId;
            LoadThemeSprites();
            EnsureThemeParticles();

            Sprite chosenBg = _spaceBg;
            if (_activeThemeId == "fruits")
            {
                chosenBg = _fruitsBg != null ? _fruitsBg : _spaceBg;
                _baseFrameColor = Palette.JarFrameRest;
                _baseBackColor = new Color(0.09f, 0.04f, 0.16f, 0.42f);
                if (secondaryRenderer != null)
                {
                    secondaryRenderer.sprite = chosenBg;
                    secondaryRenderer.color = new Color(0.95f, 0.72f, 0.48f, 0.16f);
                }
            }
            else if (_activeThemeId == "ocean")
            {
                chosenBg = _oceanBg != null ? _oceanBg : _spaceBg;
                _baseFrameColor = Palette.JarFrameRest;
                _baseBackColor = new Color(0.02f, 0.08f, 0.18f, 0.40f);
                if (secondaryRenderer != null)
                {
                    secondaryRenderer.sprite = chosenBg;
                    secondaryRenderer.color = new Color(0.35f, 0.90f, 1.0f, 0.18f);
                }
            }
            else
            {
                _baseFrameColor = Palette.JarFrameRest;
                _baseBackColor = new Color(Palette.SpaceVioletDeep.r, Palette.SpaceVioletDeep.g, Palette.SpaceVioletDeep.b, 0.48f);
                if (secondaryRenderer != null)
                {
                    secondaryRenderer.sprite = _spaceBg;
                    secondaryRenderer.color = new Color(0.55f, 0.85f, 1f, 0.22f);
                }
            }

            if (primaryRenderer != null && chosenBg != null)
            {
                primaryRenderer.sprite = chosenBg;
                primaryRenderer.color = Color.white;
            }
            if (jarBackRenderer != null)
                jarBackRenderer.color = _baseBackColor;
            if (jarFrameRenderer != null)
                jarFrameRenderer.color = _baseFrameColor;

            ConfigureParticleProfile(_activeThemeId);
        }

        public void TriggerAuroraPulse(Color tint, float strength = 0.75f)
        {
            _pulseColor = tint;
            _pulseAlpha = Mathf.Clamp(Mathf.Max(_pulseAlpha, strength), 0f, 1f);
        }

        public void SetFeverMode(bool active) => _feverActive = active;
        public void SetDangerLevel(float ratio) => _dangerRatio = Mathf.Clamp01(ratio);

        /// <summary>Shakes the entire GameplayJar root smoothly for tactile GravityShake power-up.</summary>
        public void TriggerJarShake(float duration = 0.28f)
        {
            _jarShakeTime = Mathf.Max(_jarShakeTime, duration);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;
            bool reducedMotion = SaveService.Instance != null && SaveService.Instance.Data.reducedMotion;

            if (_initialized)
            {
                if (primaryBackdrop != null)
                {
                    if (reducedMotion)
                    {
                        primaryBackdrop.position = _basePos1;
                        primaryBackdrop.localScale = _baseScale1;
                    }
                    else
                    {
                        Vector3 drift = new Vector3(Mathf.Sin(t * 0.14f) * 0.34f, Mathf.Cos(t * 0.10f) * 0.28f, 0f);
                        float breath = 1f + Mathf.Sin(t * 0.18f) * 0.03f;
                        primaryBackdrop.position = _basePos1 + drift;
                        primaryBackdrop.localScale = _baseScale1 * breath;
                    }
                }

                if (secondaryStarLayer != null)
                {
                    if (reducedMotion)
                    {
                        secondaryStarLayer.position = _basePos2;
                    }
                    else
                    {
                        Vector3 drift2 = new Vector3(Mathf.Cos(t * 0.11f) * 0.45f, Mathf.Sin(t * 0.13f) * 0.36f, 0f);
                        secondaryStarLayer.position = _basePos2 + drift2;
                        secondaryStarLayer.Rotate(0f, 0f, (_activeThemeId == "ocean" ? 0.35f : 0.9f) * dt);
                    }
                }
            }

            // Decay combo aurora pulse
            if (_pulseAlpha > 0f)
                _pulseAlpha = Mathf.Max(0f, _pulseAlpha - dt * 1.45f);

            // Apply Jar Frame composite lighting: Theme Base + Combo Pulse + Cosmic Fever + Danger Heartbeat
            if (jarFrameRenderer != null)
            {
                Color targetCol = _baseFrameColor;
                if (_pulseAlpha > 0.01f)
                    targetCol = Color.Lerp(targetCol, Color.Lerp(_pulseColor, Color.white, 0.35f), _pulseAlpha * 0.55f);

                if (_feverActive)
                {
                    Color rainbow = Color.HSVToRGB(Mathf.Repeat(t * 0.55f, 1f), 0.72f, 1f);
                    float pulse = 0.72f + 0.28f * Mathf.Sin(t * 9f);
                    targetCol = Color.Lerp(targetCol, rainbow * (1.05f + pulse * 0.25f), 0.78f);
                }

                if (_dangerRatio > 0.05f)
                {
                    float beat = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 11f), 2f);
                    targetCol = Color.Lerp(targetCol, Palette.DangerRed, _dangerRatio * (0.45f + 0.45f * beat));
                }

                jarFrameRenderer.color = targetCol;
            }

            if (primaryRenderer != null && _pulseAlpha > 0.01f)
            {
                primaryRenderer.color = Color.Lerp(Color.white, Color.Lerp(Color.white, _pulseColor, 0.40f), _pulseAlpha * 0.65f);
            }
            else if (primaryRenderer != null)
            {
                primaryRenderer.color = Color.white;
            }

            // Physical jar frame shake during GravityShake
            if (_jarShakeTime > 0f)
            {
                if (reducedMotion)
                {
                    _jarShakeTime = 0f;
                    transform.position = _baseJarPos;
                }
                else
                {
                    _jarShakeTime = Mathf.Max(0f, _jarShakeTime - dt);
                    float strength = _jarShakeTime * 0.55f;
                    transform.position = _baseJarPos + new Vector3(
                        Mathf.Sin(t * 58f) * strength,
                        Mathf.Cos(t * 47f) * strength * 0.5f,
                        0f);
                    if (_jarShakeTime <= 0.001f)
                        transform.position = _baseJarPos;
                }
            }

            // Periodic Space shooting stars
            if (!reducedMotion && _activeThemeId == "planets" && t >= _nextShootingStarAt)
            {
                _nextShootingStarAt = t + Random.Range(4.5f, 8.5f);
                if (gameObject.activeInHierarchy)
                    StartCoroutine(ShootingStarRoutine());
            }
        }

        private void EnsureThemeParticles()
        {
            if (_themeParticles != null) return;

            var go = new GameObject("Atmosphere_ThemeParticles");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, -0.5f, 0f);
            _themeParticles = go.AddComponent<ParticleSystem>();
            var main = _themeParticles.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 45;

            var emission = _themeParticles.emission;
            emission.rateOverTime = 6.5f;

            var shape = _themeParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(6.6f, 11.5f, 0.1f);

            var vel = _themeParticles.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
            vel.y = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            _themeParticleRenderer = go.GetComponent<ParticleSystemRenderer>();
            _themeParticleRenderer.sortingOrder = -4;
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.mainTexture = SpriteFactory.GetSoftGlowSprite().texture;
            _themeParticleRenderer.material = mat;
        }

        private void ConfigureParticleProfile(string themeId)
        {
            if (_themeParticles == null || _themeParticleRenderer == null) return;
            var main = _themeParticles.main;
            var vel = _themeParticles.velocityOverLifetime;
            var emission = _themeParticles.emission;

            if (themeId == "ocean")
            {
                // Rising air bubbles & bioluminescent plankton
                main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.5f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.18f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.30f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(Palette.IceBlue.r, Palette.IceBlue.g, Palette.IceBlue.b, 0.55f),
                    new Color(Palette.NeonCyan.r, Palette.NeonCyan.g, Palette.NeonCyan.b, 0.72f));
                vel.y = new ParticleSystem.MinMaxCurve(0.32f, 0.65f);
                emission.rateOverTime = 7.5f;
                if (_themeParticleRenderer.material != null)
                    _themeParticleRenderer.material.mainTexture = SpriteFactory.GetGlowingRingSprite(Palette.IceBlue).texture;
            }
            else if (themeId == "fruits")
            {
                // Warm drifting golden orchard fireflies
                main.startLifetime = new ParticleSystem.MinMaxCurve(3.8f, 6.2f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.36f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(Palette.FeverGold.r, Palette.FeverGold.g, Palette.FeverGold.b, 0.68f),
                    new Color(Palette.SuccessMint.r, Palette.SuccessMint.g, Palette.SuccessMint.b, 0.62f));
                vel.y = new ParticleSystem.MinMaxCurve(0.14f, 0.34f);
                emission.rateOverTime = 6.5f;
                if (_themeParticleRenderer.material != null)
                    _themeParticleRenderer.material.mainTexture = SpriteFactory.GetSoftGlowSprite().texture;
            }
            else
            {
                // Twinkling larger nebula stars
                main.startLifetime = new ParticleSystem.MinMaxCurve(3.2f, 5.4f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.04f, 0.16f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.36f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(1f, 0.96f, 0.80f, 0.78f),
                    new Color(Palette.NeonCyan.r, Palette.NeonCyan.g, Palette.NeonCyan.b, 0.78f));
                vel.y = new ParticleSystem.MinMaxCurve(-0.08f, 0.10f);
                emission.rateOverTime = 5.5f;
                if (_themeParticleRenderer.material != null)
                    _themeParticleRenderer.material.mainTexture = SpriteFactory.GetTwinkleStarSprite().texture;
            }

            _themeParticles.Clear();
            _themeParticles.Play();
        }

        private IEnumerator ShootingStarRoutine()
        {
            var go = new GameObject("Atmosphere_ShootingStar");
            go.transform.SetParent(transform, false);
            float startX = Random.value > 0.5f ? -3.4f : 3.4f;
            float endX = -startX;
            float startY = Random.Range(2.2f, 5.2f);
            float endY = startY - Random.Range(1.8f, 3.2f);

            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.startWidth = 0.055f;
            lr.endWidth = 0.005f;
            lr.useWorldSpace = true;
            lr.sortingOrder = -3;
            var shader = Shader.Find("Sprites/Default");
            if (shader != null) lr.material = new Material(shader);
            lr.startColor = new Color(1f, 0.98f, 0.85f, 0.92f);
            lr.endColor = new Color(Palette.NeonCyan.r, Palette.NeonCyan.g, Palette.NeonCyan.b, 0f);

            Vector3 a = new Vector3(startX, startY, 0f);
            Vector3 b = new Vector3(endX, endY, 0f);
            Vector3 dir = (b - a).normalized;

            float duration = 0.58f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                Vector3 head = Vector3.Lerp(a, b, t);
                Vector3 tail = head - dir * Mathf.Lerp(0.4f, 1.35f, Mathf.Sin(t * Mathf.PI));
                lr.SetPosition(0, head);
                lr.SetPosition(1, tail);
                float alpha = Mathf.Sin(t * Mathf.PI);
                lr.startColor = new Color(1f, 0.98f, 0.85f, alpha * 0.95f);
                yield return null;
            }

            Destroy(go);
        }
    }
}
