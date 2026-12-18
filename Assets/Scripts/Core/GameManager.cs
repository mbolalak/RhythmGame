using System.Collections;
using UnityEngine;

namespace OsuLowBudget.Gameplay
{
    public enum GameState
    {
        Menu = 0,
        Playing = 1,
        Result = 2,
        Paused = 3,
        Failed = 4
    }

    /// <summary>
    /// Mengelola state permainan, skor, combo, max combo, akurasi, dan jumlah setiap judgment.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public const string PrefBgmVolume = "Osu_BgmVol";
        public const string PrefSfxVolume = "Osu_SfxVol";
        public const string PrefBgDim = "Osu_BgDim";
        public const string PrefAudioOffsetMs = "Osu_AudioOffsetMs";
        public const string PrefCursorScale = "Osu_CursorScale";
        public const string PrefNoFail = "Osu_NoFail";

        public static GameManager Instance { get; private set; }

        [Header("Scene References")]
        [SerializeField] private UIManager uiManager;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private TargetSpawner targetSpawner;

        [Header("Gameplay Flow")]
        [SerializeField] private GameState initialState = GameState.Menu;
        [SerializeField] private bool autoShowResultOnBgmEnd = true;

        [Header("Scoring")]
        [SerializeField, Range(2, 6)] private int difficultyMultiplier = 3;
        [SerializeField] private int comboBreakSfxThreshold = 10;
        [SerializeField] private bool enableFail = true;

        [Header("Judgment Popup")]
        [SerializeField] private JudgmentPopup judgmentPopupPrefab;
        [SerializeField] private Sprite perfectPopupSprite;
        [SerializeField] private Sprite greatPopupSprite;
        [SerializeField] private Sprite goodPopupSprite;
        [SerializeField] private Sprite missPopupSprite;

        public GameState CurrentState { get; private set; }
        public int Score { get; private set; }
        public int Combo { get; private set; }
        public int MaxCombo { get; private set; }
        public float Accuracy { get; private set; } = 100f;
        public float Health { get; private set; } = 100f;
        public bool EnableFail => enableFail;

        public int PerfectCount { get; private set; }
        public int GreatCount { get; private set; }
        public int GoodCount { get; private set; }
        public int MissCount { get; private set; }

        private bool bgmStartedInSession;
        private float currentHpDrainRate = 5f;
        private Coroutine menuPreviewCoroutine;

        /// <summary>
        /// Menginisialisasi instance singleton GameManager.
        /// </summary>
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        /// <summary>
        /// Mengatur state awal permainan dan menyinkronkan tampilan UI.
        /// </summary>
        private void Start()
        {
            ApplySavedSettings();
            SetState(initialState);
            if (initialState == GameState.Playing)
            {
                StartGame();
            }
            else if (initialState == GameState.Menu)
            {
                float previewDelay = 0f;
                if (audioManager != null)
                {
                    audioManager.PlayWelcomeSound();
                    previewDelay = audioManager.WelcomeSoundDuration > 0f
                        ? audioManager.WelcomeSoundDuration + 0.15f
                        : 0f;
                }

                menuPreviewCoroutine = StartCoroutine(StartMenuPreviewAfterWelcomeCoroutine(previewDelay));
            }
        }

        private IEnumerator StartMenuPreviewAfterWelcomeCoroutine(float delaySeconds)
        {
            yield return null;
            if (delaySeconds > 0f)
            {
                yield return new WaitForSecondsRealtime(delaySeconds);
            }

            menuPreviewCoroutine = null;
            if (CurrentState == GameState.Menu)
            {
                StartMenuPreviewForActiveBeatmap();
            }
        }

        /// <summary>
        /// Memantau berakhirnya BGM saat bermain untuk otomatis masuk ke state Result.
        /// </summary>
        private void Update()
        {
            if (GameplayInput.IsPausePressedThisFrame())
            {
                if (CurrentState == GameState.Playing)
                {
                    PauseGame();
                    return;
                }

                if (CurrentState == GameState.Paused)
                {
                    ResumeGame();
                    return;
                }
            }

            if (!autoShowResultOnBgmEnd || CurrentState != GameState.Playing || audioManager == null)
            {
                return;
            }

            if (audioManager.IsPaused)
            {
                return;
            }

            if (audioManager.HasSongStartedPlayback && audioManager.IsBgmPlaying)
            {
                bgmStartedInSession = true;
            }

            if (audioManager.HasSongStartedPlayback &&
                (targetSpawner == null || !targetSpawner.HasNoActiveOrPendingNotes))
            {
                float drainPerSec = Mathf.Lerp(1.5f, 3.8f, Mathf.Clamp01(currentHpDrainRate / 10f));
                ApplyHealthDelta(-drainPerSec * Time.deltaTime);
                if (CurrentState != GameState.Playing)
                {
                    return;
                }
            }

            if (bgmStartedInSession && audioManager.HasSongFinished)
            {
                bool noRemainingNotes = targetSpawner == null || targetSpawner.HasNoActiveOrPendingNotes;
                if (noRemainingNotes)
                {
                    EndGame();
                }
            }
        }

        /// <summary>
        /// Memulai ulang atau memulai sesi permainan dengan beatmap default (kompatibel dengan Button OnClick).
        /// </summary>
        public void StartGame()
        {
            StartGame(null);
        }

        /// <summary>
        /// Memulai sesi permainan, mereset statistik, memuat beatmap, dan memutar BGM.
        /// </summary>
        public void StartGame(string beatmapPath)
        {
            Time.timeScale = 1f;
            ResetStats();
            bgmStartedInSession = false;
            SetState(GameState.Playing);

            if (targetSpawner != null)
            {
                if (!string.IsNullOrEmpty(beatmapPath))
                {
                    targetSpawner.LoadBeatmap(beatmapPath);
                }
                else if (targetSpawner.CurrentBeatmap == null)
                {
                    targetSpawner.LoadBeatmap(targetSpawner.BeatmapRelativePath);
                }
                else
                {
                    targetSpawner.ResetSpawnState();
                }
            }

            if (menuPreviewCoroutine != null)
            {
                StopCoroutine(menuPreviewCoroutine);
                menuPreviewCoroutine = null;
            }

            BeatmapData activeBeatmap = targetSpawner != null ? targetSpawner.CurrentBeatmap : null;
            currentHpDrainRate = activeBeatmap != null ? activeBeatmap.hpDrainRate : 5f;
            float approachMs = targetSpawner != null ? targetSpawner.ApproachTimeMs : 800f;
            float countdownGoTimeMs = 0f;

            if (activeBeatmap != null && activeBeatmap.notes != null && activeBeatmap.notes.Count > 0)
            {
                float firstNoteAppearMs = activeBeatmap.notes[0].timeMs - approachMs;
                // Pastikan GO! (durasi 450ms) selesai sebelum note pertama mulai muncul.
                countdownGoTimeMs = Mathf.Min(0f, firstNoteAppearMs - 480f);
            }

            float requiredLeadInMs = -countdownGoTimeMs + 2050f;
            float beatmapLeadInMs = activeBeatmap != null ? activeBeatmap.audioLeadInMs : 0f;
            float leadInMs = Mathf.Max(2100f, Mathf.Max(beatmapLeadInMs, requiredLeadInMs));

            if (uiManager != null)
            {
                uiManager.ResetCountdown(countdownGoTimeMs);
                uiManager.ResetHudSessionEffects();
            }

            if (audioManager != null)
            {
                if (activeBeatmap != null && !string.IsNullOrWhiteSpace(activeBeatmap.audioRelativePath))
                {
                    audioManager.PlayBgmFromStreamingAssets(
                        activeBeatmap.audioRelativePath,
                        loop: false,
                        leadInOverrideMs: leadInMs);
                }
                else
                {
                    audioManager.PlayBgm();
                }
            }

            RefreshHud();
        }

        /// <summary>
        /// Menjeda gameplay, membekukan Time.timeScale dan audio BGM, lalu menampilkan Pause Menu.
        /// </summary>
        public void PauseGame()
        {
            if (CurrentState != GameState.Playing)
            {
                return;
            }

            Time.timeScale = 0f;
            if (audioManager != null)
            {
                audioManager.PauseBgm();
            }

            SetState(GameState.Paused);
        }

        /// <summary>
        /// Melanjutkan gameplay dari kondisi Pause dan menyinkronkan ulang BGM.
        /// </summary>
        public void ResumeGame()
        {
            if (CurrentState != GameState.Paused)
            {
                return;
            }

            Time.timeScale = 1f;
            if (audioManager != null)
            {
                audioManager.ResumeBgm();
            }

            SetState(GameState.Playing);
        }

        /// <summary>
        /// Mengakhiri sesi permainan, menghentikan BGM, dan menampilkan panel Result.
        /// </summary>
        public void EndGame()
        {
            Time.timeScale = 1f;
            if (uiManager != null)
            {
                uiManager.ResetCountdown();
            }

            if (targetSpawner != null)
            {
                targetSpawner.ResetSpawnState();
            }

            if (audioManager != null)
            {
                audioManager.StopBgm();
            }

            SetState(GameState.Result);
        }

        /// <summary>
        /// Mengembalikan permainan ke state Main Menu dan menghentikan BGM.
        /// </summary>
        public void ReturnToMenu()
        {
            Time.timeScale = 1f;
            if (menuPreviewCoroutine != null)
            {
                StopCoroutine(menuPreviewCoroutine);
                menuPreviewCoroutine = null;
            }

            if (uiManager != null)
            {
                uiManager.ResetCountdown();
            }

            if (targetSpawner != null)
            {
                targetSpawner.ResetSpawnState();
            }

            if (audioManager != null)
            {
                audioManager.StopBgm();
            }

            SetState(GameState.Menu);
            StartMenuPreviewForActiveBeatmap();
        }

        /// <summary>
        /// Menggagal-kan sesi saat HP habis dan menampilkan Fail Screen.
        /// </summary>
        public void FailGame()
        {
            if (CurrentState != GameState.Playing)
            {
                return;
            }

            Time.timeScale = 1f;
            if (uiManager != null)
            {
                uiManager.ResetCountdown();
            }

            if (targetSpawner != null)
            {
                targetSpawner.ResetSpawnState();
            }

            if (audioManager != null)
            {
                audioManager.StopBgm();
                audioManager.PlayFailSound();
            }

            SetState(GameState.Failed);
        }

        /// <summary>
        /// Memilih beatmap dari Song Select, memperbarui background, dan memutar preview chorus-nya di Main Menu.
        /// </summary>
        public void SelectBeatmap(string beatmapRelativePath)
        {
            if (string.IsNullOrWhiteSpace(beatmapRelativePath) || targetSpawner == null)
            {
                return;
            }

            if (menuPreviewCoroutine != null)
            {
                StopCoroutine(menuPreviewCoroutine);
                menuPreviewCoroutine = null;
            }

            targetSpawner.LoadBeatmap(beatmapRelativePath);
            if (CurrentState == GameState.Menu)
            {
                StartMenuPreviewForActiveBeatmap();
            }
        }

        private void StartMenuPreviewForActiveBeatmap()
        {
            if (audioManager == null || targetSpawner == null)
            {
                return;
            }

            BeatmapData activeBeatmap = targetSpawner.CurrentBeatmap;
            if (activeBeatmap == null || string.IsNullOrWhiteSpace(activeBeatmap.audioRelativePath))
            {
                return;
            }

            audioManager.PlayPreviewFromStreamingAssets(
                activeBeatmap.audioRelativePath,
                activeBeatmap.previewTimeMs);
        }

        /// <summary>
        /// Mengubah GameState saat ini dan meminta UIManager menampilkan panel yang sesuai.
        /// </summary>
        public void SetState(GameState newState)
        {
            CurrentState = newState;

            if (uiManager == null)
            {
                return;
            }

            if (newState == GameState.Menu)
            {
                uiManager.ShowMainMenu();
            }
            else if (newState == GameState.Playing)
            {
                uiManager.ShowHUD();
                RefreshHud();
            }
            else if (newState == GameState.Paused)
            {
                uiManager.ShowPause();
            }
            else if (newState == GameState.Failed)
            {
                uiManager.ShowFail();
            }
            else if (newState == GameState.Result)
            {
                uiManager.ShowResult(
                    Score,
                    MaxCombo,
                    Accuracy,
                    CalculateGrade(),
                    PerfectCount,
                    GreatCount,
                    GoodCount,
                    MissCount);
            }
        }

        /// <summary>
        /// Mengatur aktif/tidaknya kondisi gagal (HP = 0) saat bermain.
        /// </summary>
        public void SetEnableFail(bool enabled)
        {
            enableFail = enabled;
        }

        /// <summary>
        /// Membaca preferensi pemain dari PlayerPrefs dan menerapkannya ke audio, background, kursor, dan No-Fail.
        /// </summary>
        public void ApplySavedSettings()
        {
            float bgmVol = PlayerPrefs.GetFloat(PrefBgmVolume, 1f);
            float sfxVol = PlayerPrefs.GetFloat(PrefSfxVolume, 1f);
            float bgDim = PlayerPrefs.GetFloat(PrefBgDim, 0.72f);
            float audioOffset = PlayerPrefs.GetFloat(PrefAudioOffsetMs, 0f);
            float cursorScale = PlayerPrefs.GetFloat(PrefCursorScale, 1f);
            bool noFail = PlayerPrefs.GetInt(PrefNoFail, 0) != 0;

            if (audioManager != null)
            {
                audioManager.SetBgmVolume(bgmVol);
                audioManager.SetSfxVolume(sfxVol);
                audioManager.SetAudioOffsetMs(audioOffset);
            }

            BackgroundController bgController = FindAnyObjectByType<BackgroundController>();
            if (bgController != null)
            {
                bgController.SetGameplayDim(bgDim);
            }

            CursorTrailController cursorController = FindAnyObjectByType<CursorTrailController>();
            if (cursorController != null)
            {
                cursorController.SetCursorScaleMultiplier(cursorScale);
            }

            SetEnableFail(!noFail);
        }

        /// <summary>
        /// Mengatur pengali skor kesulitan beatmap (rentang 2 sampai 6 sesuai rumus klasik osu!).
        /// </summary>
        public void SetDifficultyMultiplier(int multiplier)
        {
            difficultyMultiplier = Mathf.Clamp(multiplier, 2, 6);
        }

        /// <summary>
        /// Mencatat hasil judgment note sekaligus memunculkan pop-up sprite di posisi note.
        /// </summary>
        public void RegisterJudgment(JudgmentType judgment, Vector3 worldPosition)
        {
            RegisterJudgment(judgment, worldPosition, incrementComboOnHit: true);
        }

        /// <summary>
        /// Mencatat hasil judgment note beserta opsi kenaikan combo dan memunculkan pop-up sprite.
        /// </summary>
        public void RegisterJudgment(JudgmentType judgment, Vector3 worldPosition, bool incrementComboOnHit)
        {
            RegisterJudgment(judgment, incrementComboOnHit);

            if (CurrentState == GameState.Playing)
            {
                SpawnJudgmentPopup(judgment, worldPosition);
            }
        }

        /// <summary>
        /// Mencatat hasil judgment note, memperbarui skor, combo, max combo, akurasi, dan HUD.
        /// </summary>
        public void RegisterJudgment(JudgmentType judgment)
        {
            RegisterJudgment(judgment, incrementComboOnHit: true);
        }

        /// <summary>
        /// Mencatat hasil judgment note dengan kontrol apakah hit menambah combo (mis. akhir slider tidak double-count).
        /// </summary>
        public void RegisterJudgment(JudgmentType judgment, bool incrementComboOnHit)
        {
            if (CurrentState != GameState.Playing)
            {
                return;
            }

            int baseScore = GetBaseScoreForJudgment(judgment);

            if (judgment == JudgmentType.Miss)
            {
                if (Combo >= comboBreakSfxThreshold && audioManager != null)
                {
                    audioManager.PlayComboBreakSound();
                }

                MissCount++;
                Combo = 0;
                ApplyHealthDelta(-Mathf.Lerp(9f, 15f, Mathf.Clamp01(currentHpDrainRate / 10f)));
            }
            else
            {
                IncrementHitCount(judgment);
                ApplyHealthDelta(GetHealthGainForJudgment(judgment));
                if (incrementComboOnHit)
                {
                    Combo++;
                    if (Combo > MaxCombo)
                    {
                        MaxCombo = Combo;
                    }
                }

                int comboMultiplier = Mathf.Max(0, Combo - 1);
                Score += baseScore + Mathf.RoundToInt(baseScore * (comboMultiplier * difficultyMultiplier / 25f));
            }

            if (CurrentState != GameState.Playing)
            {
                return;
            }

            RecalculateAccuracy();
            RefreshHud();
        }

        /// <summary>
        /// Mencatat checkpoint slider (head, tick, repeat, tail) yang menambah skor dan combo.
        /// </summary>
        public void RegisterSliderCheckpoint(int points, bool incrementCombo = true)
        {
            if (CurrentState != GameState.Playing)
            {
                return;
            }

            if (incrementCombo)
            {
                Combo++;
                if (Combo > MaxCombo)
                {
                    MaxCombo = Combo;
                }
            }

            if (points > 0)
            {
                Score += points;
            }

            ApplyHealthDelta(1.8f);
            RefreshHud();
        }

        /// <summary>
        /// Memutus combo akibat slider break (head/tick/repeat terlewat) tanpa menambah MissCount.
        /// </summary>
        public void RegisterSliderBreak()
        {
            if (CurrentState != GameState.Playing)
            {
                return;
            }

            if (Combo >= comboBreakSfxThreshold && audioManager != null)
            {
                audioManager.PlayComboBreakSound();
            }

            Combo = 0;
            ApplyHealthDelta(-6.5f);
            RefreshHud();
        }

        /// <summary>
        /// Menambahkan skor tracking berkala tanpa menaikkan combo (kompatibilitas panggilan lama).
        /// </summary>
        public void AddTrackingScore(int points)
        {
            if (points <= 0)
            {
                return;
            }

            RegisterSliderCheckpoint(points, incrementCombo: false);
        }

        /// <summary>
        /// Mengatur ulang seluruh statistik skor, combo, akurasi, dan jumlah judgment ke nilai awal.
        /// </summary>
        public void ResetStats()
        {
            Score = 0;
            Combo = 0;
            MaxCombo = 0;
            Accuracy = 100f;
            Health = 100f;
            PerfectCount = 0;
            GreatCount = 0;
            GoodCount = 0;
            MissCount = 0;
        }

        private void ApplyHealthDelta(float delta)
        {
            Health = Mathf.Clamp(Health + delta, 0f, 100f);
            if (uiManager != null)
            {
                uiManager.UpdateHealth(Health / 100f);
            }

            if (enableFail && Health <= 0f && CurrentState == GameState.Playing)
            {
                FailGame();
            }
        }

        private static float GetHealthGainForJudgment(JudgmentType judgment)
        {
            switch (judgment)
            {
                case JudgmentType.Perfect:
                    return 5.5f;
                case JudgmentType.Great:
                    return 2.5f;
                case JudgmentType.Good:
                    return 0.5f;
                default:
                    return 0f;
            }
        }

        /// <summary>
        /// Menghitung grade akhir (SS, S, A, B, C, atau D) berdasarkan akurasi dan jumlah miss.
        /// </summary>
        public string CalculateGrade()
        {
            int totalHits = PerfectCount + GreatCount + GoodCount;
            if (Accuracy >= 99.99f && MissCount == 0 && totalHits > 0)
            {
                return "SS";
            }

            if (Accuracy >= 95f && MissCount == 0 && totalHits > 0)
            {
                return "S";
            }

            if (Accuracy >= 90f)
            {
                return "A";
            }

            if (Accuracy >= 80f)
            {
                return "B";
            }

            if (Accuracy >= 70f)
            {
                return "C";
            }

            return "D";
        }

        /// <summary>
        /// Menambah jumlah judgment untuk hit yang berhasil (Perfect, Great, atau Good).
        /// </summary>
        private void IncrementHitCount(JudgmentType judgment)
        {
            switch (judgment)
            {
                case JudgmentType.Perfect:
                    PerfectCount++;
                    break;
                case JudgmentType.Great:
                    GreatCount++;
                    break;
                case JudgmentType.Good:
                    GoodCount++;
                    break;
            }
        }

        /// <summary>
        /// Mengembalikan nilai skor dasar sesuai tipe judgment.
        /// </summary>
        private static int GetBaseScoreForJudgment(JudgmentType judgment)
        {
            switch (judgment)
            {
                case JudgmentType.Perfect:
                    return 300;
                case JudgmentType.Great:
                    return 100;
                case JudgmentType.Good:
                    return 50;
                default:
                    return 0;
            }
        }

        /// <summary>
        /// Menghitung ulang persentase akurasi berdasarkan bobot seluruh judgment yang tercatat.
        /// </summary>
        private void RecalculateAccuracy()
        {
            int totalNotes = PerfectCount + GreatCount + GoodCount + MissCount;
            if (totalNotes <= 0)
            {
                Accuracy = 100f;
                return;
            }

            float weightedScore = PerfectCount * 300f + GreatCount * 100f + GoodCount * 50f;
            Accuracy = (weightedScore / (totalNotes * 300f)) * 100f;
        }

        /// <summary>
        /// Memunculkan pop-up sprite judgment pada koordinat world note.
        /// </summary>
        private void SpawnJudgmentPopup(JudgmentType judgment, Vector3 worldPosition)
        {
            if (judgmentPopupPrefab == null)
            {
                return;
            }

            Sprite popupSprite = GetPopupSprite(judgment);
            if (popupSprite == null)
            {
                return;
            }

            JudgmentPopup popup = Instantiate(judgmentPopupPrefab, worldPosition, Quaternion.identity);
            popup.Initialize(popupSprite, judgment);
        }

        /// <summary>
        /// Mengembalikan sprite pop-up sesuai tipe judgment.
        /// </summary>
        private Sprite GetPopupSprite(JudgmentType judgment)
        {
            switch (judgment)
            {
                case JudgmentType.Perfect:
                    return perfectPopupSprite;
                case JudgmentType.Great:
                    return greatPopupSprite;
                case JudgmentType.Good:
                    return goodPopupSprite;
                default:
                    return missPopupSprite;
            }
        }

        /// <summary>
        /// Memperbarui teks Score, Combo, dan Accuracy di UIManager.
        /// </summary>
        private void RefreshHud()
        {
            if (uiManager != null)
            {
                uiManager.UpdateHUD(Score, Combo, Accuracy);
                uiManager.UpdateHealth(Health / 100f);
            }
        }
    }
}
