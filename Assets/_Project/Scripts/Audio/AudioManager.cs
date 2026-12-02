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
        private AudioClip _timerTickClip;
        private AudioClip _gameOverClip;
        private readonly AudioClip[] _musicTracks = new AudioClip[3];
        private AudioClip _ambientClip => _musicTracks[SelectedMusicTrack];
        private AudioClip _pokeClip;
        private AudioClip _swapClip;
        private AudioClip _powerWhooshClip;
        private AudioClip _feverClip;
        private AudioClip _heartbeatClip;

        private float _lastTapTime = -10f;
        private bool _subscribedToGm;
        private bool _wasPausedInRun;
        private static readonly float[] PentatonicSemitones = { 0f, 2f, 4f, 7f, 9f, 12f, 14f, 16f };

        public static readonly string[] MusicTrackNames = { "COSMIC DRIFT", "NEBULA GROOVE", "STARLIGHT CHILL" };

        public float MusicVolume { get; private set; } = 0.78f;
        public float SfxVolume { get; private set; } = 0.88f;
        public bool IsMusicMuted { get; private set; }
        public int SelectedMusicTrack { get; private set; }
        public bool HapticsEnabled { get; private set; } = true;
        public bool IsMusicPlaying => _musicSource != null && _musicSource.isPlaying;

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
                IsMusicMuted = SaveService.Instance.Data.isMusicMuted;
                SelectedMusicTrack = Mathf.Clamp(SaveService.Instance.Data.selectedMusicTrack, 0, _musicTracks.Length - 1);
                HapticsEnabled = SaveService.Instance.Data.hapticsEnabled;
            }
            ApplyVolumes();

            if (_ambientClip != null)
                _musicSource.clip = _ambientClip;

            EnsureSubscribedAndSyncMusic();
        }

        private void OnDestroy()
        {
            if (_subscribedToGm && GameManager.Instance != null)
                GameManager.Instance.OnStateChanged -= HandleGameStateChanged;
        }

        private void EnsureSubscribedAndSyncMusic()
        {
            if (_subscribedToGm || GameManager.Instance == null) return;
            GameManager.Instance.OnStateChanged += HandleGameStateChanged;
            _subscribedToGm = true;
            HandleGameStateChanged(GameManager.Instance.State);
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (_musicSource == null) return;
            if (_musicSource.clip == null && _ambientClip != null)
                _musicSource.clip = _ambientClip;

            if (state == GameState.Playing)
            {
                if (_musicSource.clip != null && !_musicSource.isPlaying)
                {
                    if (_wasPausedInRun) _musicSource.UnPause();
                    if (!_musicSource.isPlaying) _musicSource.Play();
                }
                _wasPausedInRun = false;
            }
            else if (state == GameState.Paused)
            {
                if (_musicSource.isPlaying)
                {
                    _musicSource.Pause();
                    _wasPausedInRun = true;
                }
            }
            else
            {
                _wasPausedInRun = false;
                if (_musicSource.isPlaying)
                    _musicSource.Stop();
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

        public void ToggleMusicMuted()
        {
            IsMusicMuted = !IsMusicMuted;
            ApplyVolumes();
            if (SaveService.Instance != null)
            {
                SaveService.Instance.Data.isMusicMuted = IsMusicMuted;
                SaveService.Instance.SaveLocal(false);
            }
        }

        /// <summary>Switches between the 3 procedural BGM tracks and persists the selection.</summary>
        public void SelectMusicTrack(int index)
        {
            SelectedMusicTrack = Mathf.Clamp(index, 0, _musicTracks.Length - 1);
            if (SaveService.Instance != null)
            {
                SaveService.Instance.Data.selectedMusicTrack = SelectedMusicTrack;
                SaveService.Instance.SaveLocal(false);
            }

            if (_musicSource != null && _musicTracks[SelectedMusicTrack] != null)
            {
                bool shouldPlay = GameManager.Instance != null && GameManager.Instance.State == GameState.Playing;
                _musicSource.Stop();
                _musicSource.clip = _musicTracks[SelectedMusicTrack];
                if (shouldPlay)
                    _musicSource.Play();
            }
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

        public void PlayTimerTick(bool urgent = false)
        {
            if (_timerTickClip == null || SfxVolume <= 0.001f) return;
            _sfxSource.pitch = urgent ? 1.25f : 1.0f;
            _sfxSource.PlayOneShot(_timerTickClip, SfxVolume * 0.45f);
        }

        /// <summary>Musical pentatonic chime when poking planets, menu bubbles, or settled orbs.</summary>
        public void PlayPlanetPoke(int noteIndex = 0)
        {
            if (_pokeClip == null || SfxVolume <= 0.001f) return;
            int idx = Mathf.Abs(noteIndex) % PentatonicSemitones.Length;
            _sfxSource.pitch = Mathf.Pow(2f, PentatonicSemitones[idx] / 12f);
            _sfxSource.PlayOneShot(_pokeClip, SfxVolume * 0.62f);
            TriggerHaptic(8, 55);
        }

        /// <summary>Tactile swap sound when exchanging Held Orb and Next Orb.</summary>
        public void PlaySwap()
        {
            if (_swapClip == null || SfxVolume <= 0.001f) return;
            _sfxSource.pitch = Random.Range(0.97f, 1.05f);
            _sfxSource.PlayOneShot(_swapClip, SfxVolume * 0.72f);
            TriggerHaptic(10, 75);
        }

        /// <summary>Whoosh SFX for flying meteors, black hole vortexes, and cosmic upgrades.</summary>
        public void PlayPowerWhoosh(float pitch = 1f)
        {
            if (_powerWhooshClip == null || SfxVolume <= 0.001f) return;
            _sfxSource.pitch = pitch;
            _sfxSource.PlayOneShot(_powerWhooshClip, SfxVolume * 0.78f);
        }

        /// <summary>Sparkling arpeggio triggered upon entering 2x Cosmic Fever mode.</summary>
        public void PlayFeverActivate()
        {
            if (_feverClip == null || SfxVolume <= 0.001f) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_feverClip, SfxVolume * 0.90f);
            TriggerHaptic(24, 140);
        }

        /// <summary>Low warning pulse played while an orb threatens the danger line.</summary>
        public void PlayDangerHeartbeat()
        {
            if (_heartbeatClip == null || SfxVolume <= 0.001f) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_heartbeatClip, SfxVolume * 0.55f);
            TriggerHaptic(14, 100);
        }

        private void ApplyVolumes()
        {
            if (_musicSource != null)
                _musicSource.volume = IsMusicMuted ? 0f : MusicVolume * 0.68f;
            if (_sfxSource != null)
                _sfxSource.volume = 1f;
        }

        private void BuildAllClips()
        {
            _mergeClip = CreateCosmicMergeClip("SFX_Merge", 0.14f, 520f, 1040f, 0.45f);
            _dropClip = CreateSweepClip("SFX_Drop", 0.075f, 380f, 190f, 0.36f);
            _discoveryClip = CreateTriadClip("SFX_Discovery", new[] { 523.25f, 659.25f, 783.99f }, 0.10f, 0.40f);
            _winClip = CreateTriadClip("SFX_LevelWin", new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.11f, 0.45f);
            _iceBreakClip = CreateTriadClip("SFX_IceBreak", new[] { 1318.5f, 1760f, 2093f }, 0.055f, 0.40f);
            _timerTickClip = CreateWoodTapClip("SFX_TimerTick", 0.03f, 880f, 660f, 0.28f);
            _clickClip = CreateSweepClip("SFX_Click", 0.036f, 960f, 540f, 0.32f);
            _tapClip = CreateWoodTapClip("SFX_CollisionTap", 0.044f, 440f, 155f, 0.48f);
            _shakeClip = CreateNoiseBurstClip("SFX_Shake", 0.24f, 0.35f);
            _gameOverClip = CreateTriadClip("SFX_GameOver", new[] { 392f, 329.63f, 261.63f }, 0.16f, 0.36f);
            _musicTracks[0] = CreateMelodicLoopBed(
                "BGM_CosmicDrift", 16.0f,
                new[] { 440.00f, 523.25f, 659.25f, 523.25f, 349.23f, 440.00f, 523.25f, 659.25f, 523.25f, 659.25f, 783.99f, 659.25f, 392.00f, 493.88f, 587.33f, 493.88f },
                new[] { 110.00f, 87.31f, 130.81f, 98.00f },
                2.0f, 2.6f, 0.16f);
            _musicTracks[1] = CreateMelodicLoopBed(
                "BGM_NebulaGroove", 12.8f,
                new[] { 349.23f, 440.00f, 523.25f, 659.25f, 392.00f, 493.88f, 587.33f, 783.99f, 329.63f, 392.00f, 493.88f, 659.25f, 440.00f, 523.25f, 659.25f, 880.00f },
                new[] { 87.31f, 98.00f, 82.41f, 110.00f },
                1.5f, 3.4f, 0.22f);
            _musicTracks[2] = CreateMelodicLoopBed(
                "BGM_StarlightChill", 16.0f,
                new[] { 523.25f, 659.25f, 783.99f, 987.77f, 440.00f, 523.25f, 659.25f, 783.99f, 349.23f, 440.00f, 523.25f, 659.25f, 392.00f, 493.88f, 659.25f, 587.33f },
                new[] { 130.81f, 110.00f, 87.31f, 98.00f },
                3.0f, 1.8f, 0.05f);
            _pokeClip = CreateCosmicMergeClip("SFX_PokeChime", 0.11f, 659.25f, 783.99f, 0.40f);
            _swapClip = CreateSweepClip("SFX_Swap", 0.09f, 420f, 840f, 0.38f);
            _powerWhooshClip = CreateSweepClip("SFX_PowerWhoosh", 0.26f, 240f, 920f, 0.44f);
            _feverClip = CreateTriadClip("SFX_Fever", new[] { 587.33f, 739.99f, 880f, 1174.66f }, 0.075f, 0.44f);
            _heartbeatClip = CreateWoodTapClip("SFX_Heartbeat", 0.08f, 130f, 68f, 0.52f);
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

        private static AudioClip CreateMelodicLoopBed(
            string name, float duration, float[] melody, float[] bassRoots,
            float shimmerHarmonic, float pluckDecay, float kickGain)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float noteLen = duration / melody.Length;
            float beatLen = duration / 32f;
            int fade = (int)(SampleRate * 0.2f);

            for (int i = 0; i < count; i++)
            {
                float sec = (float)i / SampleRate;
                int noteIdx = Mathf.Clamp((int)(sec / noteLen), 0, melody.Length - 1);
                int barIdx = Mathf.Clamp(noteIdx / 4, 0, bassRoots.Length - 1);

                float noteT = (sec - noteIdx * noteLen) / noteLen;
                float pluck = Mathf.Exp(-noteT * pluckDecay) * Mathf.Sin(Mathf.Clamp01(noteT * 6f) * Mathf.PI * 0.5f);

                float beatT = (sec % beatLen) / beatLen;
                float kick = Mathf.Exp(-beatT * 9f) * Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(95f, 48f, beatT) * beatT) * kickGain;

                float lead = (Mathf.Sin(2f * Mathf.PI * melody[noteIdx] * sec) * 0.72f +
                              Mathf.Sin(2f * Mathf.PI * (melody[noteIdx] * shimmerHarmonic) * sec) * 0.22f) * pluck * 0.28f;
                float pad = Mathf.Sin(2f * Mathf.PI * bassRoots[barIdx] * sec) * 0.18f +
                            Mathf.Sin(2f * Mathf.PI * (bassRoots[barIdx] * 1.5f) * sec) * 0.10f;

                float loopEnv = 1f;
                if (i < fade) loopEnv = (float)i / fade;
                else if (i > count - fade) loopEnv = (float)(count - i) / fade;

                data[i] = Mathf.Clamp((lead + pad + kick) * loopEnv, -0.85f, 0.85f);
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
