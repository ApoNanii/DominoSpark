using UnityEngine;

namespace DominoSpark
{
    /// <summary>
    /// Studio AudioManager supporting CC0 / generated WAV clips in Assets/Resources/Audio/
    /// with zero-silence harmonic C-major pentatonic procedural fallback clips,
    /// persisted volume/haptics/shake settings, and smooth -6dB pause audio ducking.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private const string PrefMuted = "DominoSpark_Muted";
        private const string PrefSfxVol = "DominoSpark_SfxVol";
        private const string PrefMusicVol = "DominoSpark_MusicVol";
        private const string PrefHaptics = "DominoSpark_Haptics";
        private const string PrefShake = "DominoSpark_Shake";

        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.85f;
        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.28f;
        [SerializeField] private bool isMuted = false;
        [SerializeField] private bool hapticsEnabled = true;
        [SerializeField] private bool screenShakeEnabled = true;

        private AudioSource sfxSource;
        private AudioSource ambientSource;

        private AudioClip clipRotate;
        private AudioClip clipLocked;
        private AudioClip clipConnect;
        private AudioClip clipBridge;
        private AudioClip clipPortal;
        private AudioClip clipOverdrive;
        private AudioClip clipUndo;
        private AudioClip clipSparkLaunch;
        private AudioClip clipFizzle;
        private AudioClip clipWinChord;
        private AudioClip clipOutOfMoves;
        private AudioClip clipUiTap;
        private AudioClip clipAmbient;
        private readonly AudioClip[] crystalNotes = new AudioClip[6];
        private readonly AudioClip[] starChimes = new AudioClip[3];

        private float pauseDuckMultiplier = 1f;
        private float targetDuckMultiplier = 1f;

        // C5, D5, E5, G5, A5, C6 (C-Major Pentatonic)
        private static readonly float[] PentatonicHz = { 523.25f, 587.33f, 659.25f, 783.99f, 880.00f, 1046.50f };
        private static readonly float[] StarHz = { 659.25f, 783.99f, 1046.50f };

        public float SfxVolume
        {
            get => sfxVolume;
            set
            {
                sfxVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(PrefSfxVol, sfxVolume);
                RefreshVolumes();
            }
        }

        public float MusicVolume
        {
            get => musicVolume;
            set
            {
                musicVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(PrefMusicVol, musicVolume);
                RefreshVolumes();
            }
        }

        public bool IsMuted
        {
            get => isMuted;
            set
            {
                isMuted = value;
                PlayerPrefs.SetInt(PrefMuted, isMuted ? 1 : 0);
                RefreshVolumes();
            }
        }

        public bool HapticsEnabled
        {
            get => hapticsEnabled;
            set
            {
                hapticsEnabled = value;
                PlayerPrefs.SetInt(PrefHaptics, hapticsEnabled ? 1 : 0);
            }
        }

        public bool ScreenShakeEnabled
        {
            get => screenShakeEnabled;
            set
            {
                screenShakeEnabled = value;
                PlayerPrefs.SetInt(PrefShake, screenShakeEnabled ? 1 : 0);
            }
        }

        public bool IsSfxReady => clipRotate != null && crystalNotes[0] != null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            isMuted = PlayerPrefs.GetInt(PrefMuted, 0) == 1;
            sfxVolume = PlayerPrefs.GetFloat(PrefSfxVol, sfxVolume);
            musicVolume = PlayerPrefs.GetFloat(PrefMusicVol, musicVolume);
            hapticsEnabled = PlayerPrefs.GetInt(PrefHaptics, 1) == 1;
            screenShakeEnabled = PlayerPrefs.GetInt(PrefShake, 1) == 1;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;

            ambientSource = gameObject.AddComponent<AudioSource>();
            ambientSource.playOnAwake = false;
            ambientSource.loop = true;
            ambientSource.spatialBlend = 0f;

            LoadOrSynthesizeClips();
            RefreshVolumes();
        }

        private void Start()
        {
            if (clipAmbient != null && !ambientSource.isPlaying)
            {
                ambientSource.clip = clipAmbient;
                ambientSource.Play();
            }
        }

        private void Update()
        {
            if (!Mathf.Approximately(pauseDuckMultiplier, targetDuckMultiplier))
            {
                pauseDuckMultiplier = Mathf.MoveTowards(pauseDuckMultiplier, targetDuckMultiplier, Time.unscaledDeltaTime * 3.5f);
                RefreshVolumes();
            }
        }

        public void SetPausedDuck(bool paused)
        {
            // -6 dB ducking (~0.5 linear gain) when paused per game-shell floor
            targetDuckMultiplier = paused ? 0.48f : 1.0f;
        }

        private void RefreshVolumes()
        {
            if (sfxSource != null) sfxSource.volume = isMuted ? 0f : sfxVolume;
            if (ambientSource != null) ambientSource.volume = isMuted ? 0f : (musicVolume * pauseDuckMultiplier);
        }

        private void LoadOrSynthesizeClips()
        {
            clipRotate      = LoadOrBuild("Audio/sfx_rotate",      () => SynthClick(520f, 920f, 0.055f));
            clipLocked      = LoadOrBuild("Audio/sfx_locked",      () => SynthClick(190f, 130f, 0.075f));
            clipConnect     = LoadOrBuild("Audio/sfx_connect",     () => SynthBell(783.99f, 0.20f));
            clipBridge      = LoadOrBuild("Audio/sfx_bridge",      () => SynthSweep(660f, 1280f, 0.14f));
            clipPortal      = LoadOrBuild("Audio/sfx_portal",      () => SynthSweep(420f, 1260f, 0.28f));
            clipOverdrive   = LoadOrBuild("Audio/sfx_overdrive",   () => SynthArpeggio(new[] { 392f, 523.25f, 659.25f }, 0.28f));
            clipUndo        = LoadOrBuild("Audio/sfx_undo",        () => SynthClick(620f, 340f, 0.075f));
            clipSparkLaunch = LoadOrBuild("Audio/sfx_spark_launch",() => SynthSweep(320f, 960f, 0.16f));
            clipFizzle      = LoadOrBuild("Audio/sfx_fizzle",      () => SynthFizzle(0.14f));
            clipWinChord    = LoadOrBuild("Audio/sfx_win_chord",   () => SynthArpeggio(new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.48f));
            clipOutOfMoves  = LoadOrBuild("Audio/sfx_out_of_moves",() => SynthArpeggio(new[] { 392.00f, 311.13f }, 0.34f));
            clipUiTap       = LoadOrBuild("Audio/sfx_ui_tap",      () => SynthClick(640f, 920f, 0.038f));
            clipAmbient     = LoadOrBuild("Audio/amb_pad",         () => SynthWarmPad(6.0f));

            for (int i = 0; i < 6; i++)
            {
                int noteIdx = i;
                crystalNotes[i] = LoadOrBuild($"Audio/sfx_crystal_{i + 1}", () => SynthBell(PentatonicHz[noteIdx], 0.28f));
            }
            for (int i = 0; i < 3; i++)
            {
                int sIdx = i;
                starChimes[i] = LoadOrBuild($"Audio/sfx_star_{i + 1}", () => SynthBell(StarHz[sIdx], 0.30f));
            }
        }

        private static AudioClip LoadOrBuild(string resourcePath, System.Func<AudioClip> fallback)
        {
            AudioClip loaded = Resources.Load<AudioClip>(resourcePath);
            return loaded != null ? loaded : fallback();
        }

        public void PlayRotate()
        {
            PlayOneShot(clipRotate, 0.85f, Random.Range(0.95f, 1.06f));
        }

        public void PlayConnect(int liveCount)
        {
            float pitch = Mathf.Clamp(0.92f + liveCount * 0.035f, 0.92f, 1.38f);
            PlayOneShot(clipConnect, 0.48f, pitch);
        }

        public void PlayBridge()
        {
            PlayOneShot(clipBridge, 0.65f, Random.Range(0.97f, 1.05f));
        }

        public void PlayPortalWarp()
        {
            PlayOneShot(clipPortal, 0.82f, Random.Range(0.96f, 1.05f));
        }

        public void PlayOverdriveSurge()
        {
            PlayOneShot(clipOverdrive, 0.85f, 1.0f);
        }

        public void PlayUndo()
        {
            PlayOneShot(clipUndo, 0.72f, 1.0f);
        }

        public void PlayLocked()
        {
            PlayOneShot(clipLocked, 0.75f, Random.Range(0.96f, 1.03f));
        }

        public void PlaySparkLaunch()
        {
            PlayOneShot(clipSparkLaunch, 0.9f, 1.0f);
        }

        public void PlayCrystalNote(int comboIndex, bool overdrive)
        {
            int idx = Mathf.Clamp(comboIndex, 0, crystalNotes.Length - 1);
            float pitch = overdrive ? 1.05946f : 1.0f;
            PlayOneShot(crystalNotes[idx], overdrive ? 1.0f : 0.9f, pitch);
        }

        public void PlayStarChime(int starIndex)
        {
            int idx = Mathf.Clamp(starIndex, 0, starChimes.Length - 1);
            PlayOneShot(starChimes[idx], 0.85f, 1.0f);
        }

        public void PlayFizzle()
        {
            PlayOneShot(clipFizzle, 0.55f, Random.Range(0.95f, 1.05f));
        }

        public void PlayWin()
        {
            PlayOneShot(clipWinChord, 0.95f, 1.0f);
            TriggerHapticHeavy();
        }

        public void PlayOutOfMoves()
        {
            PlayOneShot(clipOutOfMoves, 0.8f, 1.0f);
        }

        public void PlayUiTap()
        {
            PlayOneShot(clipUiTap, 0.7f, 1.0f);
        }

        public void TriggerHapticHeavy()
        {
            if (!hapticsEnabled) return;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

        private void PlayOneShot(AudioClip clip, float scale, float pitch)
        {
            if (isMuted || clip == null || sfxSource == null) return;
            sfxSource.pitch = pitch;
            sfxSource.PlayOneShot(clip, scale * sfxVolume);
        }

        private static AudioClip SynthClick(float f0, float f1, float duration)
        {
            const int sr = 44100;
            int n = Mathf.Max(256, Mathf.RoundToInt(sr * duration));
            var data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float freq = Mathf.Lerp(f0, f1, t);
                phase += (2f * Mathf.PI * freq) / sr;
                float env = Mathf.Exp(-t * 8f) * Envelope5ms(i, n, sr);
                data[i] = Mathf.Sin(phase) * env * 0.55f;
            }
            return BuildClip("synth_click", data, sr);
        }

        private static AudioClip SynthSweep(float f0, float f1, float duration)
        {
            const int sr = 44100;
            int n = Mathf.RoundToInt(sr * duration);
            var data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float freq = Mathf.Lerp(f0, f1, Ease.OutCubic(t));
                phase += (2f * Mathf.PI * freq) / sr;
                float env = (1f - t * 0.65f) * Envelope5ms(i, n, sr);
                data[i] = (Mathf.Sin(phase) * 0.7f + Mathf.Sin(phase * 2f) * 0.3f) * env * 0.45f;
            }
            return BuildClip("synth_sweep", data, sr);
        }

        private static AudioClip SynthBell(float hz, float duration)
        {
            const int sr = 44100;
            int n = Mathf.RoundToInt(sr * duration);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float sec = i / (float)sr;
                float t = i / (float)n;
                float env = Mathf.Exp(-t * 5.2f) * Envelope5ms(i, n, sr);
                float sample =
                    Mathf.Sin(2f * Mathf.PI * hz * sec) * 0.68f +
                    Mathf.Sin(2f * Mathf.PI * hz * 2f * sec) * 0.22f +
                    Mathf.Sin(2f * Mathf.PI * hz * 3f * sec) * 0.10f;
                data[i] = sample * env * 0.55f;
            }
            return BuildClip($"synth_bell_{Mathf.RoundToInt(hz)}", data, sr);
        }

        private static AudioClip SynthArpeggio(float[] notes, float duration)
        {
            const int sr = 44100;
            int n = Mathf.RoundToInt(sr * duration);
            var data = new float[n];
            float step = duration / notes.Length;
            for (int i = 0; i < n; i++)
            {
                float sec = i / (float)sr;
                float sum = 0f;
                for (int k = 0; k < notes.Length; k++)
                {
                    float start = k * step * 0.65f;
                    if (sec < start) continue;
                    float local = sec - start;
                    float env = Mathf.Exp(-local * 4.5f) * Mathf.Clamp01(local / 0.005f);
                    sum += (Mathf.Sin(2f * Mathf.PI * notes[k] * local) * 0.75f +
                            Mathf.Sin(2f * Mathf.PI * notes[k] * 2f * local) * 0.25f) * env;
                }
                data[i] = Mathf.Clamp(sum * 0.28f * Envelope5ms(i, n, sr), -0.95f, 0.95f);
            }
            return BuildClip("synth_arp", data, sr);
        }

        private static AudioClip SynthFizzle(float duration)
        {
            const int sr = 44100;
            int n = Mathf.RoundToInt(sr * duration);
            var data = new float[n];
            uint seed = 1234567u;
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                seed = seed * 1664525u + 1013904223u;
                float white = ((seed & 0xFFFF) / 32768f) - 1f;
                lp = Mathf.Lerp(lp, white, 0.22f);
                float t = i / (float)n;
                data[i] = lp * Mathf.Exp(-t * 7f) * Envelope5ms(i, n, sr) * 0.45f;
            }
            return BuildClip("synth_fizzle", data, sr);
        }

        private static AudioClip SynthWarmPad(float duration)
        {
            const int sr = 44100;
            int n = Mathf.RoundToInt(sr * duration);
            var data = new float[n];
            float f1 = Mathf.Round(130.81f * duration) / duration;
            float f2 = Mathf.Round(196.00f * duration) / duration;
            float f3 = Mathf.Round(261.63f * duration) / duration;
            for (int i = 0; i < n; i++)
            {
                float sec = i / (float)sr;
                float swell = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * sec / duration);
                float s =
                    Mathf.Sin(2f * Mathf.PI * f1 * sec) * 0.5f +
                    Mathf.Sin(2f * Mathf.PI * f2 * sec) * 0.3f +
                    Mathf.Sin(2f * Mathf.PI * f3 * sec) * 0.2f;
                data[i] = s * swell * 0.14f;
            }
            return BuildClip("synth_pad", data, sr);
        }

        private static float Envelope5ms(int sample, int total, int sr)
        {
            int ramp = Mathf.Max(1, sr / 200);
            float fadeIn = Mathf.Clamp01(sample / (float)ramp);
            float fadeOut = Mathf.Clamp01((total - 1 - sample) / (float)ramp);
            return fadeIn * fadeOut;
        }

        private static AudioClip BuildClip(string clipName, float[] samples, int sr)
        {
            AudioClip c = AudioClip.Create(clipName, samples.Length, 1, sr, false);
            c.SetData(samples, 0);
            return c;
        }
    }
}
