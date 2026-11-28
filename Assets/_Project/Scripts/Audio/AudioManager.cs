using CosmosMerge.Core;
using UnityEngine;

namespace CosmosMerge.Audio
{
    /// <summary>
    /// Synthesizes clean procedural PCM audio clips (drop, ascending merge pops,
    /// discovery sting, UI click, game over, ambient cosmic bed) with 5ms envelopes
    /// and a persistent volume layer so audio works out-of-the-box without external files.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private const int SampleRate = 44100;

        private AudioSource _sfxSource;
        private AudioSource _musicSource;

        private AudioClip _mergeClip;
        private AudioClip _dropClip;
        private AudioClip _discoveryClip;
        private AudioClip _clickClip;
        private AudioClip _shakeClip;
        private AudioClip _gameOverClip;
        private AudioClip _ambientClip;

        public float MusicVolume { get; private set; } = 0.65f;
        public float SfxVolume { get; private set; } = 0.85f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;
            _musicSource.loop = true;
            _musicSource.spatialBlend = 0f;

            BuildAllClips();
        }

        private void Start()
        {
            if (SaveService.Instance != null)
            {
                MusicVolume = SaveService.Instance.Data.musicVolume;
                SfxVolume = SaveService.Instance.Data.sfxVolume;
            }
            ApplyVolumes();

            if (_ambientClip != null && !_musicSource.isPlaying)
            {
                _musicSource.clip = _ambientClip;
                _musicSource.Play();
            }
        }

        public void SetMusicVolume(float v)
        {
            MusicVolume = Mathf.Clamp01(v);
            ApplyVolumes();
            if (SaveService.Instance != null)
            {
                SaveService.Instance.Data.musicVolume = MusicVolume;
                SaveService.Instance.SaveLocal(false);
            }
        }

        public void SetSfxVolume(float v)
        {
            SfxVolume = Mathf.Clamp01(v);
            ApplyVolumes();
            if (SaveService.Instance != null)
            {
                SaveService.Instance.Data.sfxVolume = SfxVolume;
                SaveService.Instance.SaveLocal(false);
            }
        }

        public void PlayMergePop(int tierIndex)
        {
            if (_mergeClip == null || SfxVolume <= 0.001f) return;
            _sfxSource.pitch = Mathf.Clamp(0.95f + tierIndex * 0.06f + Random.Range(-0.03f, 0.03f), 0.8f, 1.85f);
            _sfxSource.PlayOneShot(_mergeClip, SfxVolume * 0.9f);
        }

        public void PlayDrop()
        {
            if (_dropClip == null || SfxVolume <= 0.001f) return;
            _sfxSource.pitch = Random.Range(0.94f, 1.06f);
            _sfxSource.PlayOneShot(_dropClip, SfxVolume * 0.55f);
        }

        public void PlayDiscoverySting()
        {
            if (_discoveryClip == null || SfxVolume <= 0.001f) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_discoveryClip, SfxVolume * 0.85f);
        }

        public void PlayUiClick()
        {
            if (_clickClip == null || SfxVolume <= 0.001f) return;
            _sfxSource.pitch = Random.Range(0.96f, 1.04f);
            _sfxSource.PlayOneShot(_clickClip, SfxVolume * 0.5f);
        }

        public void PlayShake()
        {
            if (_shakeClip == null || SfxVolume <= 0.001f) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_shakeClip, SfxVolume * 0.7f);
        }

        public void PlayGameOver()
        {
            if (_gameOverClip == null || SfxVolume <= 0.001f) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_gameOverClip, SfxVolume * 0.75f);
        }

        private void ApplyVolumes()
        {
            if (_musicSource != null) _musicSource.volume = MusicVolume * 0.25f;
            if (_sfxSource != null) _sfxSource.volume = 1f;
        }

        private void BuildAllClips()
        {
            _mergeClip = CreateSweepClip("SFX_Merge", 0.11f, 660f, 1180f, 0.45f);
            _dropClip = CreateSweepClip("SFX_Drop", 0.08f, 340f, 180f, 0.35f);
            _discoveryClip = CreateTriadClip("SFX_Discovery", new[] { 523.25f, 659.25f, 783.99f }, 0.11f, 0.38f);
            _clickClip = CreateNoiseBurstClip("SFX_Click", 0.025f, 0.25f);
            _shakeClip = CreateNoiseBurstClip("SFX_Shake", 0.22f, 0.32f);
            _gameOverClip = CreateTriadClip("SFX_GameOver", new[] { 392f, 329.63f, 261.63f }, 0.16f, 0.36f);
            _ambientClip = CreateAmbientBed("BGM_CosmicBed", 6.0f);
        }

        private static AudioClip CreateSweepClip(string name, float duration, float fStart, float fEnd, float gain)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float phase = 0f;
            int fadeSamples = Mathf.Min(count / 4, (int)(SampleRate * 0.005f));

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(fStart, fEnd, t);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = 1f - t;
                if (i < fadeSamples) env *= (float)i / fadeSamples;
                if (i > count - fadeSamples) env *= (float)(count - i) / fadeSamples;
                data[i] = Mathf.Sin(phase) * env * gain;
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateTriadClip(string name, float[] notes, float noteDuration, float gain)
        {
            int noteSamples = Mathf.CeilToInt(SampleRate * noteDuration);
            int total = noteSamples * notes.Length;
            float[] data = new float[total];
            int fade = Mathf.Min(noteSamples / 4, (int)(SampleRate * 0.005f));

            for (int n = 0; n < notes.Length; n++)
            {
                float freq = notes[n];
                for (int i = 0; i < noteSamples; i++)
                {
                    float t = (float)i / noteSamples;
                    float env = 1f - t * 0.65f;
                    if (i < fade) env *= (float)i / fade;
                    if (i > noteSamples - fade) env *= (float)(noteSamples - i) / fade;

                    float sample = Mathf.Sin(2f * Mathf.PI * freq * i / SampleRate) * env * gain;
                    data[n * noteSamples + i] = sample;
                }
            }

            var clip = AudioClip.Create(name, total, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateNoiseBurstClip(string name, float duration, float gain)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            int fade = Mathf.Min(count / 4, (int)(SampleRate * 0.004f));
            var rng = new System.Random(42);
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.72f + white * 0.28f;
                float env = 1f - (float)i / count;
                if (i < fade) env *= (float)i / fade;
                data[i] = lp * env * gain;
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateAmbientBed(string name, float duration)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            var rng = new System.Random(101);
            float brown = 0f;
            int fade = (int)(SampleRate * 0.25f);

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                brown = Mathf.Clamp(brown * 0.985f + white * 0.025f, -0.4f, 0.4f);
                float pad = Mathf.Sin(2f * Mathf.PI * 110f * i / SampleRate) * 0.04f * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * t));
                float loopEnv = 1f;
                if (i < fade) loopEnv = (float)i / fade;
                else if (i > count - fade) loopEnv = (float)(count - i) / fade;
                data[i] = (brown * 0.25f + pad) * loopEnv;
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
