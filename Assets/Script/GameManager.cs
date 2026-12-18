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

            if (audioManager.IsBgmPlaying)
            {
                bgmStartedInSession = true;
                return;
            }

            bool noRemainingNotes = targetSpawner == null || targetSpawner.transform.childCount == 0;
            if (bgmStartedInSession && noRemainingNotes)
            {
                EndGame();
            }
        }

        /// <summary>
        /// Memulai sesi permainan, mereset statistik, memuat beatmap, dan memutar BGM.
        /// </summary>
        public void StartGame(string beatmapPath = null)
        {
            ResetStats();
            bgmStartedInSession = false;
            SetState(GameState.Playing);

            if (targetSpawner != null && !string.IsNullOrEmpty(beatmapPath))
            {
                targetSpawner.LoadBeatmap(beatmapPath);
            }

            if (audioManager != null)
            {
                audioManager.PlayBgm();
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
        /// Mencatat hasil judgment note, memperbarui skor, combo, max combo, akurasi, dan HUD.
        /// </summary>
        public void RegisterJudgment(JudgmentType judgment)
        {
            if (CurrentState != GameState.Playing)
            {
                return;
            }

            int baseScore = GetBaseScoreForJudgment(judgment);

            if (judgment == JudgmentType.Miss)
            {
                MissCount++;
                Combo = 0;
            }
            else
            {
                IncrementHitCount(judgment);
                Combo++;
                if (Combo > MaxCombo)
                {
                    MaxCombo = Combo;
                }

                Score += Mathf.RoundToInt(baseScore * (1f + Combo * 0.1f));
            }

            RecalculateAccuracy();
            RefreshHud();
        }

        /// <summary>
        /// Menambahkan skor tracking berkala (misalnya dari SliderObject) dan memperbarui HUD.
        /// </summary>
        public void AddTrackingScore(int points)
        {
            if (CurrentState != GameState.Playing || points <= 0)
            {
                return;
            }

            Score += points;
            RefreshHud();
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
