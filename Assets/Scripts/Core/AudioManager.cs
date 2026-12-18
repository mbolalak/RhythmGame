using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace OsuLowBudget.Gameplay
{
    /// <summary>
    /// Mengelola pemutaran BGM dengan jam DSP presisi (AudioSettings.dspTime) dan efek suara hit sound.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Audio Sources")]
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Default Clips")]
        [SerializeField] private AudioClip defaultBgmClip;
        [SerializeField] private AudioClip defaultHitSound;
        [SerializeField] private AudioClip whistleHitSound;
        [SerializeField] private AudioClip finishHitSound;
        [SerializeField] private AudioClip clapHitSound;
        [SerializeField] private AudioClip sliderTickSound;
        [SerializeField] private AudioClip comboBreakSound;
        [SerializeField] private AudioClip uiHoverSound;
        [SerializeField] private AudioClip uiClickSound;
        [SerializeField] private AudioClip welcomeSound;
        [SerializeField] private AudioClip failSound;
        [SerializeField] private AudioClip selectDifficultySound;
        [SerializeField] private AudioClip menuBackSound;
        [SerializeField] private AudioClip seeyaSound;

        [Header("Timing Sync")]
        [SerializeField] private float leadInMs = 1000f;
        [SerializeField] private float audioOffsetMs;

        private double dspStartTime;
        private bool isSongSessionActive;
        private bool isPaused;
        private float pausedTimeMs;

        private Coroutine loadBgmCoroutine;
        private string loadedBgmRelativePath;
        private AudioClip loadedBgmClip;
        private string loadingBgmRelativePath;
        private bool pendingPlayOnLoaded;
        private bool pendingLoop;
        private float? pendingLeadInOverrideMs;
        private bool pendingPreviewOnLoaded;
        private float pendingPreviewTimeMs;
        private bool isPreviewPlaying;
        private float previewTargetVolume = 0.45f;
        private float gameplayBgmVolume = 1f;

        public AudioSource BgmSource => bgmSource;
        public bool IsBgmPlaying => bgmSource != null && bgmSource.isPlaying;
        public bool IsSongRunning => isSongSessionActive && !isPaused;
        public bool IsPaused => isPaused;
        public bool HasSongStartedPlayback => isSongSessionActive && AudioSettings.dspTime >= dspStartTime;
        public float BgmVolume => gameplayBgmVolume;
        public float SfxVolume => sfxSource != null ? sfxSource.volume : 1f;
        public float AudioOffsetMs => audioOffsetMs;
        public float SongLengthSec => bgmSource != null && bgmSource.clip != null ? bgmSource.clip.length : 0f;
        public float SongElapsedSec => isSongSessionActive ? Mathf.Clamp(BgmTimeMs / 1000f, 0f, SongLengthSec) : 0f;
        public float SongProgressNormalized => (isSongSessionActive && SongLengthSec > 0.01f)
            ? Mathf.Clamp01((BgmTimeMs / 1000f) / SongLengthSec)
            : 0f;
        public AudioClip SelectDifficultyClip => selectDifficultySound;
        public AudioClip MenuBackClip => menuBackSound;
        public AudioClip SeeyaClip => seeyaSound;
        public float WelcomeSoundDuration => welcomeSound != null ? welcomeSound.length : 0f;

        /// <summary>
        /// Mengembalikan true hanya ketika BGM benar-benar selesai diputar (bukan saat sedang pause).
        /// </summary>
        public bool HasSongFinished
        {
            get
            {
                if (!isSongSessionActive || isPaused || bgmSource == null || bgmSource.clip == null || bgmSource.loop || !HasSongStartedPlayback)
                {
                    return false;
                }

                return !bgmSource.isPlaying && GetRawDspTimeMs() >= (bgmSource.clip.length * 1000.0) - 250.0;
            }
        }

        public float BgmTimeMs => GetCurrentSongTimeMs();

        /// <summary>
        /// Menyiapkan AudioSource BGM, SFX, serta hit sound prosedural jika belum di-assign.
        /// </summary>
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }

            if (bgmSource == null)
            {
                bgmSource = gameObject.AddComponent<AudioSource>();
                bgmSource.playOnAwake = false;
            }
            else if (bgmSource.volume > 0.01f)
            {
                gameplayBgmVolume = bgmSource.volume;
            }

            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
            }

#if UNITY_EDITOR
            ResolveEditorMenuAndFailClips();
#endif
            EnsureProceduralClips();
        }

        private void Update()
        {
            if (isPreviewPlaying && bgmSource != null && bgmSource.isPlaying)
            {
                float targetVol = gameplayBgmVolume * previewTargetVolume;
                bgmSource.volume = Mathf.MoveTowards(bgmSource.volume, targetVol, Time.unscaledDeltaTime * 0.6f);
            }
        }

        /// <summary>
        /// Membersihkan AudioClip hasil unduhan StreamingAssets saat objek dihancurkan.
        /// </summary>
        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            if (loadedBgmClip != null && loadedBgmClip != defaultBgmClip)
            {
                Destroy(loadedBgmClip);
                loadedBgmClip = null;
            }
        }

        /// <summary>
        /// Memuat data audio default lebih awal agar tidak terjadi lag saat BGM mulai diputar.
        /// </summary>
        private void Start()
        {
            AudioClip clipToPreload = bgmSource != null && bgmSource.clip != null ? bgmSource.clip : defaultBgmClip;
            if (clipToPreload != null && clipToPreload.loadState != AudioDataLoadState.Loaded)
            {
                clipToPreload.LoadAudioData();
            }
        }

        /// <summary>
        /// Menyiapkan seluruh SFX prosedural jika belum di-assign di Inspector.
        /// </summary>
        private void EnsureProceduralClips()
        {
            if (defaultHitSound == null) defaultHitSound = CreateProceduralHitSound();
            if (whistleHitSound == null) whistleHitSound = CreateProceduralWhistleSound();
            if (finishHitSound == null) finishHitSound = CreateProceduralFinishSound();
            if (clapHitSound == null) clapHitSound = CreateProceduralClapSound();
            if (sliderTickSound == null) sliderTickSound = CreateProceduralSliderTickSound();
            if (comboBreakSound == null) comboBreakSound = CreateProceduralComboBreakSound();
            if (uiHoverSound == null) uiHoverSound = CreateProceduralUiHoverSound();
            if (uiClickSound == null) uiClickSound = CreateProceduralUiClickSound();
        }

        private static AudioClip CreateProceduralHitSound()
        {
            const int sampleRate = 44100;
            const float durationSec = 0.065f;
            int sampleCount = Mathf.RoundToInt(sampleRate * durationSec);
            float[] samples = new float[sampleCount];

            float phase = 0f;
            int fadeOutSamples = Mathf.RoundToInt(sampleRate * 0.006f);

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float freq = Mathf.Lerp(1150f, 360f, Mathf.Clamp01(t / 0.03f));
                phase += 2f * Mathf.PI * freq / sampleRate;

                float fadeIn = Mathf.Clamp01(t / 0.0015f);
                float env = Mathf.Exp(-t * 68f);
                float snap = Mathf.Sin(phase * 2.2f) * 0.25f * Mathf.Exp(-t * 160f);
                float fadeOut = GetFadeOutMultiplier(i, sampleCount, fadeOutSamples);

                samples[i] = (Mathf.Sin(phase) * 0.75f + snap) * env * fadeIn * fadeOut * 0.7f;
            }

            return BuildClip("ProceduralHitSound", samples, sampleRate);
        }

        private static AudioClip CreateProceduralWhistleSound()
        {
            const int sampleRate = 44100;
            const float durationSec = 0.095f;
            int sampleCount = Mathf.RoundToInt(sampleRate * durationSec);
            float[] samples = new float[sampleCount];

            float phase = 0f;
            int fadeOutSamples = Mathf.RoundToInt(sampleRate * 0.01f);

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float freq = Mathf.Lerp(2100f, 2650f, Mathf.Clamp01(t / 0.04f));
                phase += 2f * Mathf.PI * freq / sampleRate;

                float fadeIn = Mathf.Clamp01(t / 0.003f);
                float env = Mathf.Exp(-t * 34f);
                float tone = Mathf.Sin(phase) * 0.75f + Mathf.Sin(phase * 2f) * 0.2f;
                float fadeOut = GetFadeOutMultiplier(i, sampleCount, fadeOutSamples);

                samples[i] = tone * env * fadeIn * fadeOut * 0.45f;
            }

            return BuildClip("ProceduralWhistleSound", samples, sampleRate);
        }

        private static AudioClip CreateProceduralFinishSound()
        {
            const int sampleRate = 44100;
            const float durationSec = 0.22f;
            int sampleCount = Mathf.RoundToInt(sampleRate * durationSec);
            float[] samples = new float[sampleCount];

            System.Random rng = new System.Random(104729);
            float phase = 0f;
            float lpNoise = 0f;
            int fadeOutSamples = Mathf.RoundToInt(sampleRate * 0.025f);

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float freq = Mathf.Lerp(145f, 52f, Mathf.Clamp01(t / 0.09f));
                phase += 2f * Mathf.PI * freq / sampleRate;

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpNoise = Mathf.Lerp(lpNoise, white, 0.28f);

                float punch = Mathf.Sin(phase) * Mathf.Exp(-t * 24f) * 0.85f;
                float tail = lpNoise * Mathf.Exp(-t * 15f) * 0.45f;
                float fadeIn = Mathf.Clamp01(t / 0.002f);
                float fadeOut = GetFadeOutMultiplier(i, sampleCount, fadeOutSamples);

                samples[i] = Mathf.Clamp((punch + tail) * fadeIn * fadeOut * 0.7f, -1f, 1f);
            }

            return BuildClip("ProceduralFinishSound", samples, sampleRate);
        }

        private static AudioClip CreateProceduralClapSound()
        {
            const int sampleRate = 44100;
            const float durationSec = 0.11f;
            int sampleCount = Mathf.RoundToInt(sampleRate * durationSec);
            float[] samples = new float[sampleCount];

            System.Random rng = new System.Random(20431);
            float prevSample = 0f;
            int fadeOutSamples = Mathf.RoundToInt(sampleRate * 0.012f);

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float highPass = white - prevSample * 0.65f;
                prevSample = white;

                float burst1 = Mathf.Exp(-Mathf.Abs(t - 0.001f) * 260f);
                float burst2 = t >= 0.011f ? Mathf.Exp(-(t - 0.011f) * 180f) * 0.85f : 0f;
                float burst3 = t >= 0.022f ? Mathf.Exp(-(t - 0.022f) * 42f) * 0.9f : 0f;
                float env = Mathf.Max(burst1, Mathf.Max(burst2, burst3));
                float fadeOut = GetFadeOutMultiplier(i, sampleCount, fadeOutSamples);

                samples[i] = Mathf.Clamp(highPass * env * fadeOut * 0.55f, -1f, 1f);
            }

            return BuildClip("ProceduralClapSound", samples, sampleRate);
        }

        private static AudioClip CreateProceduralSliderTickSound()
        {
            const int sampleRate = 44100;
            const float durationSec = 0.03f;
            int sampleCount = Mathf.RoundToInt(sampleRate * durationSec);
            float[] samples = new float[sampleCount];

            float phase = 0f;
            int fadeOutSamples = Mathf.RoundToInt(sampleRate * 0.004f);

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float freq = Mathf.Lerp(1550f, 920f, Mathf.Clamp01(t / 0.015f));
                phase += 2f * Mathf.PI * freq / sampleRate;

                float fadeIn = Mathf.Clamp01(t / 0.001f);
                float env = Mathf.Exp(-t * 140f);
                float fadeOut = GetFadeOutMultiplier(i, sampleCount, fadeOutSamples);

                samples[i] = Mathf.Sin(phase) * env * fadeIn * fadeOut * 0.45f;
            }

            return BuildClip("ProceduralSliderTickSound", samples, sampleRate);
        }

        private static AudioClip CreateProceduralComboBreakSound()
        {
            const int sampleRate = 44100;
            const float durationSec = 0.34f;
            int sampleCount = Mathf.RoundToInt(sampleRate * durationSec);
            float[] samples = new float[sampleCount];

            float phaseA = 0f;
            float phaseB = 0f;
            int fadeOutSamples = Mathf.RoundToInt(sampleRate * 0.035f);

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float progress = Mathf.Clamp01(t / durationSec);
                float freqA = Mathf.Lerp(380f, 135f, progress);
                float freqB = Mathf.Lerp(530f, 182f, progress);
                phaseA += 2f * Mathf.PI * freqA / sampleRate;
                phaseB += 2f * Mathf.PI * freqB / sampleRate;

                float fadeIn = Mathf.Clamp01(t / 0.004f);
                float env = Mathf.Exp(-t * 7.5f);
                float wave = Mathf.Sin(phaseA) * 0.55f + Mathf.Sin(phaseB) * 0.35f;
                float fadeOut = GetFadeOutMultiplier(i, sampleCount, fadeOutSamples);

                samples[i] = Mathf.Clamp(wave * env * fadeIn * fadeOut * 0.7f, -1f, 1f);
            }

            return BuildClip("ProceduralComboBreakSound", samples, sampleRate);
        }

        private static AudioClip CreateProceduralUiHoverSound()
        {
            const int sampleRate = 44100;
            const float durationSec = 0.035f;
            int sampleCount = Mathf.RoundToInt(sampleRate * durationSec);
            float[] samples = new float[sampleCount];

            float phase = 0f;
            int fadeOutSamples = Mathf.RoundToInt(sampleRate * 0.005f);

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float freq = Mathf.Lerp(1700f, 1150f, Mathf.Clamp01(t / durationSec));
                phase += 2f * Mathf.PI * freq / sampleRate;

                float fadeIn = Mathf.Clamp01(t / 0.001f);
                float env = Mathf.Exp(-t * 110f);
                float fadeOut = GetFadeOutMultiplier(i, sampleCount, fadeOutSamples);

                samples[i] = Mathf.Sin(phase) * env * fadeIn * fadeOut * 0.4f;
            }

            return BuildClip("ProceduralUiHoverSound", samples, sampleRate);
        }

        private static AudioClip CreateProceduralUiClickSound()
        {
            const int sampleRate = 44100;
            const float durationSec = 0.06f;
            int sampleCount = Mathf.RoundToInt(sampleRate * durationSec);
            float[] samples = new float[sampleCount];

            float phase = 0f;
            int fadeOutSamples = Mathf.RoundToInt(sampleRate * 0.006f);

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float freq = Mathf.Lerp(820f, 1420f, Mathf.Clamp01(t / 0.025f));
                phase += 2f * Mathf.PI * freq / sampleRate;

                float fadeIn = Mathf.Clamp01(t / 0.0015f);
                float env = Mathf.Exp(-t * 62f);
                float fadeOut = GetFadeOutMultiplier(i, sampleCount, fadeOutSamples);

                samples[i] = (Mathf.Sin(phase) * 0.75f + Mathf.Sin(phase * 2f) * 0.2f) * env * fadeIn * fadeOut * 0.55f;
            }

            return BuildClip("ProceduralUiClickSound", samples, sampleRate);
        }

        private static float GetFadeOutMultiplier(int index, int totalSamples, int fadeOutSamples)
        {
            int remaining = totalSamples - 1 - index;
            if (remaining < fadeOutSamples && fadeOutSamples > 0)
            {
                return (float)remaining / fadeOutSamples;
            }

            return 1f;
        }

        private static AudioClip BuildClip(string clipName, float[] samples, int sampleRate)
        {
            AudioClip clip = AudioClip.Create(clipName, samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>
        /// Memuat lebih awal file audio dari StreamingAssets tanpa langsung memutarnya.
        /// </summary>
        public void PreloadBgmFromStreamingAssets(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return;
            }

            string normalizedPath = NormalizeRelativePath(relativePath);
            if (string.Equals(loadedBgmRelativePath, normalizedPath, StringComparison.OrdinalIgnoreCase) && loadedBgmClip != null)
            {
                return;
            }

            if (loadBgmCoroutine != null && string.Equals(loadingBgmRelativePath, normalizedPath, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            string fullPath = Path.Combine(Application.streamingAssetsPath, normalizedPath);
            if (!File.Exists(fullPath))
            {
                Debug.LogWarning($"[AudioManager] File audio tidak ditemukan di StreamingAssets: {fullPath}");
                return;
            }

            if (loadBgmCoroutine != null)
            {
                StopCoroutine(loadBgmCoroutine);
                loadBgmCoroutine = null;
            }

            loadingBgmRelativePath = normalizedPath;
            pendingPlayOnLoaded = false;
            pendingPreviewOnLoaded = false;
            pendingLoop = false;
            pendingLeadInOverrideMs = null;
            loadBgmCoroutine = StartCoroutine(LoadBgmClipCoroutine(normalizedPath, fullPath));
        }

        /// <summary>
        /// Memutar preview BGM (bagian PreviewTime) secara loop dan fade-in halus untuk Main Menu atau Song Select.
        /// </summary>
        public void PlayPreviewFromStreamingAssets(string relativePath, float previewTimeMs, float volumeFactor = 0.45f)
        {
            previewTargetVolume = Mathf.Clamp01(volumeFactor);

            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return;
            }

            string normalizedPath = NormalizeRelativePath(relativePath);
            if (string.Equals(loadedBgmRelativePath, normalizedPath, StringComparison.OrdinalIgnoreCase) && loadedBgmClip != null)
            {
                StartPreviewPlayback(loadedBgmClip, previewTimeMs);
                return;
            }

            string fullPath = Path.Combine(Application.streamingAssetsPath, normalizedPath);
            if (!File.Exists(fullPath))
            {
                return;
            }

            StopBgmPlaybackOnly();

            if (loadBgmCoroutine != null && string.Equals(loadingBgmRelativePath, normalizedPath, StringComparison.OrdinalIgnoreCase))
            {
                pendingPlayOnLoaded = false;
                pendingPreviewOnLoaded = true;
                pendingPreviewTimeMs = previewTimeMs;
                return;
            }

            if (loadBgmCoroutine != null)
            {
                StopCoroutine(loadBgmCoroutine);
                loadBgmCoroutine = null;
            }

            loadingBgmRelativePath = normalizedPath;
            pendingPlayOnLoaded = false;
            pendingPreviewOnLoaded = true;
            pendingPreviewTimeMs = previewTimeMs;
            loadBgmCoroutine = StartCoroutine(LoadBgmClipCoroutine(normalizedPath, fullPath));
        }

        private void StartPreviewPlayback(AudioClip clip, float previewTimeMs)
        {
            if (bgmSource == null || clip == null)
            {
                return;
            }

            if (clip.loadState != AudioDataLoadState.Loaded)
            {
                clip.LoadAudioData();
            }

            StopBgmPlaybackOnly();
            isPreviewPlaying = true;
            bgmSource.clip = clip;
            bgmSource.loop = true;

            float previewSec = previewTimeMs > 0f ? previewTimeMs / 1000f : 0f;
            float maxStartSec = Mathf.Max(0f, clip.length - 1f);
            bgmSource.time = Mathf.Clamp(previewSec, 0f, maxStartSec);
            bgmSource.volume = 0f;
            bgmSource.Play();
        }

        /// <summary>
        /// Memuat file audio dari StreamingAssets (jika belum di-cache) lalu memutarnya dengan sinkronisasi DSP.
        /// </summary>
        public void PlayBgmFromStreamingAssets(string relativePath, bool loop = false, float? leadInOverrideMs = null)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                PlayBgm(loop);
                return;
            }

            string normalizedPath = NormalizeRelativePath(relativePath);

            if (string.Equals(loadedBgmRelativePath, normalizedPath, StringComparison.OrdinalIgnoreCase) && loadedBgmClip != null)
            {
                PlayBgm(loadedBgmClip, loop, leadInOverrideMs);
                return;
            }

            string fullPath = Path.Combine(Application.streamingAssetsPath, normalizedPath);
            if (!File.Exists(fullPath))
            {
                Debug.LogWarning($"[AudioManager] File audio tidak ditemukan di StreamingAssets: {fullPath}. Fallback ke default clip.");
                PlayBgm(loop);
                return;
            }

            StopBgmPlaybackOnly();

            if (loadBgmCoroutine != null && string.Equals(loadingBgmRelativePath, normalizedPath, StringComparison.OrdinalIgnoreCase))
            {
                pendingPlayOnLoaded = true;
                pendingLoop = loop;
                pendingLeadInOverrideMs = leadInOverrideMs;
                return;
            }

            if (loadBgmCoroutine != null)
            {
                StopCoroutine(loadBgmCoroutine);
                loadBgmCoroutine = null;
            }

            loadingBgmRelativePath = normalizedPath;
            pendingPlayOnLoaded = true;
            pendingPreviewOnLoaded = false;
            pendingLoop = loop;
            pendingLeadInOverrideMs = leadInOverrideMs;
            loadBgmCoroutine = StartCoroutine(LoadBgmClipCoroutine(normalizedPath, fullPath));
        }

        /// <summary>
        /// Memutar BGM menggunakan clip bawaan pada AudioSource atau defaultBgmClip.
        /// </summary>
        public void PlayBgm(bool loop = false)
        {
            AudioClip clipToPlay = bgmSource.clip != null ? bgmSource.clip : defaultBgmClip;
            PlayBgm(clipToPlay, loop, null);
        }

        /// <summary>
        /// Memutar clip BGM terjadwal dengan lead-in presisi memakai AudioSettings.dspTime.
        /// </summary>
        public void PlayBgm(AudioClip clip, bool loop = false, float? leadInOverrideMs = null)
        {
            if (bgmSource == null || clip == null)
            {
                Debug.LogWarning("[AudioManager] BGM AudioSource atau AudioClip belum tersedia.");
                return;
            }

            if (clip.loadState != AudioDataLoadState.Loaded)
            {
                clip.LoadAudioData();
            }

            bgmSource.Stop();
            bgmSource.clip = clip;
            bgmSource.loop = loop;
            bgmSource.time = 0f;
            bgmSource.volume = gameplayBgmVolume;
            isPreviewPlaying = false;
            pendingPreviewOnLoaded = false;

            float effectiveLeadInMs = leadInOverrideMs ?? leadInMs;
            double leadInSec = Math.Max(0.0, effectiveLeadInMs / 1000.0);
            dspStartTime = AudioSettings.dspTime + leadInSec;
            isSongSessionActive = true;
            isPaused = false;
            pausedTimeMs = 0f;

            bgmSource.PlayScheduled(dspStartTime);
        }

        /// <summary>
        /// Menjeda pemutaran BGM dan membekukan jam lagu pada posisi saat ini.
        /// </summary>
        public void PauseBgm()
        {
            if (!isSongSessionActive || isPaused)
            {
                return;
            }

            pausedTimeMs = (float)GetRawDspTimeMs();
            isPaused = true;

            if (bgmSource != null)
            {
                bgmSource.Pause();
            }
        }

        /// <summary>
        /// Melanjutkan pemutaran BGM yang dijeda tanpa merusak sinkronisasi DSP.
        /// </summary>
        public void ResumeBgm()
        {
            if (!isSongSessionActive || !isPaused || bgmSource == null || bgmSource.clip == null)
            {
                return;
            }

            isPaused = false;
            if (pausedTimeMs < 0f)
            {
                dspStartTime = AudioSettings.dspTime + (-pausedTimeMs / 1000.0);
                bgmSource.Stop();
                bgmSource.time = 0f;
                bgmSource.PlayScheduled(dspStartTime);
            }
            else
            {
                dspStartTime = AudioSettings.dspTime - (pausedTimeMs / 1000.0);
                bgmSource.UnPause();
            }
        }

        /// <summary>
        /// Menghentikan pemutaran BGM, membatalkan pemuatan lagu yang sedang berjalan, dan menonaktifkan sesi jam lagu.
        /// </summary>
        public void StopBgm()
        {
            if (loadBgmCoroutine != null)
            {
                StopCoroutine(loadBgmCoroutine);
                loadBgmCoroutine = null;
            }

            loadingBgmRelativePath = null;
            pendingPlayOnLoaded = false;
            pendingPreviewOnLoaded = false;
            StopBgmPlaybackOnly();
        }

        private void StopBgmPlaybackOnly()
        {
            isSongSessionActive = false;
            isPaused = false;
            isPreviewPlaying = false;
            pausedTimeMs = 0f;

            if (bgmSource != null)
            {
                bgmSource.Stop();
                bgmSource.volume = gameplayBgmVolume;
            }
        }

        private IEnumerator LoadBgmClipCoroutine(string normalizedPath, string fullPath)
        {
            string uri = new Uri(fullPath).AbsoluteUri;
            AudioType audioType = GetAudioTypeFromExtension(fullPath);

            using (UnityWebRequest request = UnityWebRequestMultimedia.GetAudioClip(uri, audioType))
            {
                yield return request.SendWebRequest();

                loadBgmCoroutine = null;
                loadingBgmRelativePath = null;

                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError($"[AudioManager] Gagal memuat audio '{fullPath}': {request.error}");
                    if (pendingPlayOnLoaded && defaultBgmClip != null)
                    {
                        PlayBgm(defaultBgmClip, pendingLoop, pendingLeadInOverrideMs);
                    }

                    pendingPlayOnLoaded = false;
                    yield break;
                }

                AudioClip downloadedClip = DownloadHandlerAudioClip.GetContent(request);
                if (downloadedClip == null)
                {
                    Debug.LogError($"[AudioManager] AudioClip hasil load bernilai null untuk: {fullPath}");
                    if (pendingPlayOnLoaded && defaultBgmClip != null)
                    {
                        PlayBgm(defaultBgmClip, pendingLoop, pendingLeadInOverrideMs);
                    }

                    pendingPlayOnLoaded = false;
                    yield break;
                }

                downloadedClip.name = Path.GetFileNameWithoutExtension(fullPath);

                if (loadedBgmClip != null && loadedBgmClip != defaultBgmClip && loadedBgmClip != downloadedClip)
                {
                    if (bgmSource != null && bgmSource.clip == loadedBgmClip)
                    {
                        bgmSource.clip = null;
                    }

                    Destroy(loadedBgmClip);
                }

                loadedBgmClip = downloadedClip;
                loadedBgmRelativePath = normalizedPath;

                if (pendingPlayOnLoaded)
                {
                    bool loop = pendingLoop;
                    float? leadInOverride = pendingLeadInOverrideMs;
                    pendingPlayOnLoaded = false;
                    pendingPreviewOnLoaded = false;
                    PlayBgm(loadedBgmClip, loop, leadInOverride);
                }
                else if (pendingPreviewOnLoaded)
                {
                    float previewMs = pendingPreviewTimeMs;
                    pendingPreviewOnLoaded = false;
                    StartPreviewPlayback(loadedBgmClip, previewMs);
                }
            }
        }

        private static string NormalizeRelativePath(string relativePath)
        {
            return relativePath.TrimStart('/', '\\').Replace('\\', '/');
        }

        private static AudioType GetAudioTypeFromExtension(string filePath)
        {
            string ext = Path.GetExtension(filePath);
            if (string.Equals(ext, ".mp3", StringComparison.OrdinalIgnoreCase))
            {
                return AudioType.MPEG;
            }

            if (string.Equals(ext, ".ogg", StringComparison.OrdinalIgnoreCase))
            {
                return AudioType.OGGVORBIS;
            }

            if (string.Equals(ext, ".wav", StringComparison.OrdinalIgnoreCase))
            {
                return AudioType.WAV;
            }

            if (string.Equals(ext, ".aiff", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(ext, ".aif", StringComparison.OrdinalIgnoreCase))
            {
                return AudioType.AIFF;
            }

            return AudioType.UNKNOWN;
        }

        /// <summary>
        /// Memutar SFX hit sound default dengan volume opsional.
        /// </summary>
        public void PlayHitSound(float volumeScale = 1f)
        {
            PlayHitSound(defaultHitSound, volumeScale);
        }

        /// <summary>
        /// Memutar variasi hitsound berlapis (Normal + Whistle/Finish/Clap) sesuai bitmask HitSoundType dari file .osu.
        /// </summary>
        public void PlayHitSound(HitSoundType hitSound, float volumeScale = 1f)
        {
            if (sfxSource == null)
            {
                return;
            }

            bool hasWhistle = (hitSound & HitSoundType.Whistle) != 0;
            bool hasFinish = (hitSound & HitSoundType.Finish) != 0;
            bool hasClap = (hitSound & HitSoundType.Clap) != 0;
            bool hasAdditions = hasWhistle || hasFinish || hasClap;

            PlayHitSound(defaultHitSound, hasAdditions ? volumeScale * 0.85f : volumeScale);

            if (hasWhistle)
            {
                PlayHitSound(whistleHitSound, volumeScale * 0.8f);
            }

            if (hasFinish)
            {
                PlayHitSound(finishHitSound, volumeScale * 0.9f);
            }

            if (hasClap)
            {
                PlayHitSound(clapHitSound, volumeScale * 0.85f);
            }
        }

        /// <summary>
        /// Memutar SFX khusus untuk SliderTick.
        /// </summary>
        public void PlaySliderTickSound(float volumeScale = 0.6f)
        {
            PlayHitSound(sliderTickSound, volumeScale);
        }

        /// <summary>
        /// Memutar SFX combo break ketika combo tinggi terputus.
        /// </summary>
        public void PlayComboBreakSound(float volumeScale = 0.9f)
        {
            PlayHitSound(comboBreakSound, volumeScale);
        }

        /// <summary>
        /// Memutar SFX hover tombol UI.
        /// </summary>
        public void PlayUiHoverSound(float volumeScale = 0.45f)
        {
            PlayHitSound(uiHoverSound, volumeScale);
        }

        /// <summary>
        /// Memutar SFX klik tombol UI.
        /// </summary>
        public void PlayUiClickSound(float volumeScale = 0.7f)
        {
            PlayHitSound(uiClickSound, volumeScale);
        }

        /// <summary>
        /// Memutar SFX welcome saat masuk ke Main Menu.
        /// </summary>
        public void PlayWelcomeSound(float volumeScale = 0.75f)
        {
            PlayHitSound(welcomeSound, volumeScale);
        }

        /// <summary>
        /// Memutar SFX fail saat HP pemain habis di tengah lagu.
        /// </summary>
        public void PlayFailSound(float volumeScale = 0.85f)
        {
            PlayHitSound(failSound, volumeScale);
        }

        /// <summary>
        /// Memutar SFX saat memilih lagu di panel Song Select.
        /// </summary>
        public void PlaySelectDifficultySound(float volumeScale = 0.75f)
        {
            PlayHitSound(selectDifficultySound, volumeScale);
        }

        /// <summary>
        /// Memutar SFX kembali/tutup panel menu.
        /// </summary>
        public void PlayMenuBackSound(float volumeScale = 0.75f)
        {
            PlayHitSound(menuBackSound, volumeScale);
        }

        /// <summary>
        /// Memutar SFX perpisahan saat menekan tombol Exit.
        /// </summary>
        public void PlaySeeyaSound(float volumeScale = 0.85f)
        {
            PlayHitSound(seeyaSound, volumeScale);
        }

#if UNITY_EDITOR
        private void ResolveEditorMenuAndFailClips()
        {
            if (welcomeSound == null)
            {
                welcomeSound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Skin/welcome.wav");
            }

            if (failSound == null)
            {
                failSound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Skin/failsound.wav");
            }

            if (selectDifficultySound == null)
            {
                selectDifficultySound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Skin/select-difficulty.wav");
            }

            if (menuBackSound == null)
            {
                menuBackSound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Skin/menuback.wav");
            }

            if (seeyaSound == null)
            {
                seeyaSound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Skin/seeya.wav");
            }
        }
#endif

        /// <summary>
        /// Memutar SFX hit sound menggunakan clip tertentu tanpa memotong suara lain.
        /// </summary>
        public void PlayHitSound(AudioClip clip, float volumeScale = 1f)
        {
            if (sfxSource == null || clip == null)
            {
                return;
            }

            sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
        }

        /// <summary>
        /// Mengatur volume AudioSource BGM (0 sampai 1).
        /// </summary>
        public void SetBgmVolume(float volume)
        {
            gameplayBgmVolume = Mathf.Clamp01(volume);
            if (bgmSource != null)
            {
                bgmSource.volume = isPreviewPlaying ? gameplayBgmVolume * previewTargetVolume : gameplayBgmVolume;
            }
        }

        /// <summary>
        /// Mengatur volume AudioSource SFX (0 sampai 1).
        /// </summary>
        public void SetSfxVolume(float volume)
        {
            if (sfxSource != null)
            {
                sfxSource.volume = Mathf.Clamp01(volume);
            }
        }

        /// <summary>
        /// Mengatur offset sinkronisasi audio dalam milidetik (-150 ms sampai +150 ms).
        /// </summary>
        public void SetAudioOffsetMs(float offsetMs)
        {
            audioOffsetMs = Mathf.Clamp(offsetMs, -150f, 150f);
        }

        /// <summary>
        /// Mengembalikan waktu lagu dalam milidetik termasuk audioOffsetMs.
        /// </summary>
        private float GetCurrentSongTimeMs()
        {
            if (!isSongSessionActive)
            {
                return bgmSource != null ? (bgmSource.time * 1000f) + audioOffsetMs : 0f;
            }

            if (isPaused)
            {
                return pausedTimeMs + audioOffsetMs;
            }

            double rawMs = GetRawDspTimeMs();

            // Resync jika posisi sampel audio bergeser > 25 ms akibat hitch/Alt-Tab.
            if (bgmSource != null && bgmSource.isPlaying && bgmSource.clip != null && rawMs >= 0.0)
            {
                double sampleMs = (bgmSource.timeSamples / (double)bgmSource.clip.frequency) * 1000.0;
                if (Math.Abs(rawMs - sampleMs) > 25.0)
                {
                    dspStartTime = AudioSettings.dspTime - (sampleMs / 1000.0);
                    rawMs = sampleMs;
                }
            }

            return (float)rawMs + audioOffsetMs;
        }

        /// <summary>
        /// Menghitung selisih waktu DSP mentah dari dspStartTime dalam milidetik.
        /// </summary>
        private double GetRawDspTimeMs()
        {
            return (AudioSettings.dspTime - dspStartTime) * 1000.0;
        }
    }
}
