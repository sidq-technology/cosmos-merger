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
        private AudioClip _tapClip;
        private AudioClip _shakeClip;
        private AudioClip _winClip;
        private AudioClip _iceBreakClip;
        private AudioClip _gameOverClip;
        private AudioClip _ambientClip;

        private float _lastTapTime = -10f;

        public float MusicVolume { get; private set; } = 0.65f;
        public float SfxVolume { get; private set; } = 0.85f;
        public bool HapticsEnabled { get; private set; } = true;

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
                HapticsEnabled = SaveService.Instance.Data.hapticsEnabled;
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

        public void SetHapticsEnabled(bool enabled)
        {
            HapticsEnabled = enabled;
            SaveService.Instance?.SetHapticsEnabled(enabled);
        }

        public void TriggerHaptic(int milliseconds = 12, int amplitude = 90)
        {
            if (!HapticsEnabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vibrator == null) return;
                    using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    {
                        if (version.GetStatic<int>("SDK_INT") >= 26)
                        {
                            using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                            using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", (long)milliseconds, amplitude))
                            {
                                vibrator.Call("vibrate", effect);
                            }
                        }
                        else
                        {
                            vibrator.Call("vibrate", (long)milliseconds);
                        }
                    }
                }
            }
            catch
            {
                // Ignore if device lacks vibrator permission
            }
#endif
        }

        public void PlayMergePop(int tierIndex, int combo = 1)
        {
            if (_mergeClip == null || SfxVolume <= 0.001f) return;
            float comboBoost = Mathf.Min(combo - 1, 5) * 0.07f;
            _sfxSource.pitch = Mathf.Clamp(0.90f + tierIndex * 0.045f + comboBoost + Random.Range(-0.02f, 0.02f), 0.85f, 1.9f);
            _sfxSource.PlayOneShot(_mergeClip, SfxVolume * 0.95f);
            TriggerHaptic(16, 115);
        }

        public void PlayCollisionTap(float impactSpeed, int tierIndex)
        {
            if (_tapClip == null || SfxVolume <= 0.001f) return;
            if (impactSpeed < 1.15f) return;
            if (Time.unscaledTime - _lastTapTime < 0.055f) return;

            _lastTapTime = Time.unscaledTime;
            float velFactor = Mathf.Clamp01((impactSpeed - 1.1f) / 7.5f);
            float vol = Mathf.Lerp(0.14f, 0.52f, velFactor) * SfxVolume;
            float sizePitch = Mathf.Clamp(1.32f - tierIndex * 0.055f, 0.72f, 1.45f);
            _sfxSource.pitch = sizePitch + Random.Range(-0.04f, 0.04f);
            _sfxSource.PlayOneShot(_tapClip, vol);
        }

        public void PlayDrop()
        {
            if (_dropClip == null || SfxVolume <= 0.001f) return;
            _sfxSource.pitch = Random.Range(0.95f, 1.07f);
            _sfxSource.PlayOneShot(_dropClip, SfxVolume * 0.62f);
            TriggerHaptic(8, 60);
        }

        public void PlayDiscoverySting()
        {
            if (_discoveryClip == null || SfxVolume <= 0.001f) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_discoveryClip, SfxVolume * 0.9f);
            TriggerHaptic(22, 130);
        }

        public void PlayLevelWin()
        {
            if (_winClip == null || SfxVolume <= 0.001f) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_winClip, SfxVolume * 0.95f);
            TriggerHaptic(32, 150);
        }

        public void PlayIceBreak()
        {
            if (_iceBreakClip == null || SfxVolume <= 0.001f) return;
            _sfxSource.pitch = Random.Range(0.95f, 1.1f);
            _sfxSource.PlayOneShot(_iceBreakClip, SfxVolume * 0.85f);
            TriggerHaptic(18, 120);
        }

        public void PlayUiClick()
        {
            if (_clickClip == null || SfxVolume <= 0.001f) return;
            _sfxSource.pitch = Random.Range(0.96f, 1.06f);
            _sfxSource.PlayOneShot(_clickClip, SfxVolume * 0.65f);
            TriggerHaptic(8, 55);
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
            _mergeClip = CreateCosmicMergeClip("SFX_Merge", 0.14f, 520f, 1040f, 0.45f);
            _dropClip = CreateSweepClip("SFX_Drop", 0.075f, 380f, 190f, 0.36f);
            _discoveryClip = CreateTriadClip("SFX_Discovery", new[] { 523.25f, 659.25f, 783.99f }, 0.10f, 0.40f);
            _winClip = CreateTriadClip("SFX_LevelWin", new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.11f, 0.45f);
            _iceBreakClip = CreateTriadClip("SFX_IceBreak", new[] { 1318.5f, 1760f, 2093f }, 0.055f, 0.40f);
            _clickClip = CreateSweepClip("SFX_Click", 0.036f, 960f, 540f, 0.32f);
            _tapClip = CreateWoodTapClip("SFX_CollisionTap", 0.044f, 440f, 155f, 0.48f);
            _shakeClip = CreateNoiseBurstClip("SFX_Shake", 0.24f, 0.35f);
            _gameOverClip = CreateTriadClip("SFX_GameOver", new[] { 392f, 329.63f, 261.63f }, 0.16f, 0.36f);
            _ambientClip = CreateAmbientBed("BGM_CosmicBed", 8.0f);
        }

        private static AudioClip CreateWoodTapClip(string name, float duration, float fStart, float fEnd, float gain)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float phase = 0f;
            float phase2 = 0f;
            int attack = Mathf.Max(16, (int)(SampleRate * 0.0018f));

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(fStart, fEnd, Mathf.Sqrt(t));
                phase += 2f * Mathf.PI * freq / SampleRate;
                phase2 += 2f * Mathf.PI * (freq * 2.4f) / SampleRate;
                float env = Mathf.Exp(-t * 7.5f);
                if (i < attack) env *= (float)i / attack;
                float sample = (Mathf.Sin(phase) * 0.78f + Mathf.Sin(phase2) * 0.22f * Mathf.Exp(-t * 14f)) * env * gain;
                data[i] = sample;
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateCosmicMergeClip(string name, float duration, float fStart, float fEnd, float gain)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float p1 = 0f, p2 = 0f;
            int attack = (int)(SampleRate * 0.004f);

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(fStart, fEnd, 1f - (1f - t) * (1f - t));
                p1 += 2f * Mathf.PI * freq / SampleRate;
                p2 += 2f * Mathf.PI * (freq * 1.498f) / SampleRate;
                float env = (1f - t) * (1f - t * 0.4f);
                if (i < attack) env *= (float)i / attack;
                data[i] = (Mathf.Sin(p1) * 0.65f + Mathf.Sin(p2) * 0.35f) * env * gain;
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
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
            float[] arpNotes = { 220f, 261.63f, 329.63f, 392f, 440f, 392f, 329.63f, 293.66f };
            float noteLen = duration / arpNotes.Length;
            int fade = (int)(SampleRate * 0.2f);

            for (int i = 0; i < count; i++)
            {
                float sec = (float)i / SampleRate;
                int noteIdx = Mathf.Clamp((int)(sec / noteLen), 0, arpNotes.Length - 1);
                float noteT = (sec - noteIdx * noteLen) / noteLen;
                float noteEnv = Mathf.Sin(Mathf.Clamp01(noteT) * Mathf.PI);

                float arp = Mathf.Sin(2f * Mathf.PI * arpNotes[noteIdx] * sec) * noteEnv * 0.11f;
                float bass = Mathf.Sin(2f * Mathf.PI * 110f * sec) * 0.08f;
                float sub = Mathf.Sin(2f * Mathf.PI * 164.81f * sec) * 0.04f;

                float loopEnv = 1f;
                if (i < fade) loopEnv = (float)i / fade;
                else if (i > count - fade) loopEnv = (float)(count - i) / fade;

                data[i] = (arp + bass + sub) * loopEnv;
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
