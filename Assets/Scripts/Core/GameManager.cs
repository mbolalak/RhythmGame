using UnityEngine;

namespace OsuLowBudget.Gameplay
{
    public enum GameState
    {
        Menu,
        Playing,
        Result
    }

    /// <summary>
    /// Mengelola state permainan, skor, combo, max combo, akurasi, dan jumlah setiap judgment.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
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

        public int PerfectCount { get; private set; }
        public int GreatCount { get; private set; }
        public int GoodCount { get; private set; }
        public int MissCount { get; private set; }

        private bool bgmStartedInSession;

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

        /// <summary>
        /// Mengatur state awal permainan dan menyinkronkan tampilan UI.
        /// </summary>
        private void Start()
        {
            SetState(initialState);
            if (initialState == GameState.Playing)
            {
                StartGame();
            }
        }

        /// <summary>
        /// Memantau berakhirnya BGM saat bermain untuk otomatis masuk ke state Result.
        /// </summary>
        private void Update()
        {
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
                return;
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

            if (audioManager != null)
            {
                BeatmapData activeBeatmap = targetSpawner != null ? targetSpawner.CurrentBeatmap : null;
                if (activeBeatmap != null && !string.IsNullOrWhiteSpace(activeBeatmap.audioRelativePath))
                {
                    float? leadInOverride = activeBeatmap.audioLeadInMs > 0f
                        ? (float?)Mathf.Max(1000f, activeBeatmap.audioLeadInMs)
                        : null;
                    audioManager.PlayBgmFromStreamingAssets(
                        activeBeatmap.audioRelativePath,
                        loop: false,
                        leadInOverrideMs: leadInOverride);
                }
                else
                {
                    audioManager.PlayBgm();
                }
            }

            RefreshHud();
        }

        /// <summary>
        /// Mengakhiri sesi permainan, menghentikan BGM, dan menampilkan panel Result.
        /// </summary>
        public void EndGame()
        {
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
            if (audioManager != null)
            {
                audioManager.StopBgm();
            }

            SetState(GameState.Menu);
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
            }
            else
            {
                IncrementHitCount(judgment);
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
            PerfectCount = 0;
            GreatCount = 0;
            GoodCount = 0;
            MissCount = 0;
        }

        /// <summary>
        /// Menghitung grade akhir (S, A, B, atau C) berdasarkan akurasi dan jumlah miss.
        /// </summary>
        public string CalculateGrade()
        {
            if (Accuracy >= 95f && MissCount == 0)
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

            return "C";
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
            }
        }
    }
}
