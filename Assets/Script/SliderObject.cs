using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace OsuLowBudget.Gameplay
{
    /// <summary>
    /// Menggambar jalur linear slider menggunakan LineRenderer dan memberi skor tracking saat kursor mengikuti followBall.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class SliderObject : MonoBehaviour
    {
        [Header("Slider References")]
        [SerializeField] private LineRenderer lineRenderer;
        [SerializeField] private Transform followBall;
        [SerializeField] private Transform approachCircle;

        [Header("Approach & Timing")]
        [SerializeField] private float approachStartScale = 3f;
        [SerializeField] private float approachEndScale = 1f;
        [SerializeField] private float targetTimeMs;
        [SerializeField] private float approachTimeMs = 800f;
        [SerializeField] private float sliderDurationMs = 1000f;

        [Header("Tracking Settings")]
        [SerializeField] private float followRadius = 0.85f;
        [SerializeField] private float trackingTickIntervalMs = 100f;
        [SerializeField] private int trackingScorePerTick = 10;

        private Vector3 startWorldPosition;
        private Vector3 endWorldPosition;
        private GameManager gameManager;
        private AudioManager audioManager;
        private Camera mainCamera;

        private float previousTimeMs;
        private float trackingAccumulatorMs;
        private float trackedDurationMs;
        private bool hasEnteredSlidePhase;
        private bool hasPlayedStartSound;
        private bool isCompleted;

        /// <summary>
        /// Mengambil komponen LineRenderer pada objek slider saat Awake.
        /// </summary>
        private void Awake()
        {
            if (lineRenderer == null)
            {
                lineRenderer = GetComponent<LineRenderer>();
            }
        }

        /// <summary>
        /// Menginisialisasi titik awal, titik akhir, timing, dan referensi manager untuk linear slider.
        /// </summary>
        public void Initialize(
            Vector3 startWorld,
            Vector3 endWorld,
            float noteTimeMs,
            float noteApproachTimeMs,
            GameManager gm,
            AudioManager am)
        {
            startWorldPosition = startWorld;
            endWorldPosition = endWorld;
            targetTimeMs = noteTimeMs;
            approachTimeMs = Mathf.Max(1f, noteApproachTimeMs);
            gameManager = gm;
            audioManager = am;

            SetupLineRenderer();
            if (followBall != null)
            {
                followBall.position = startWorldPosition;
            }
        }

        /// <summary>
        /// Menyiapkan referensi kamera, manager fallback, garis slider, dan skala awal approach circle.
        /// </summary>
        private void Start()
        {
            mainCamera = Camera.main;

            if (gameManager == null)
            {
                gameManager = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
            }

            if (audioManager == null)
            {
                audioManager = FindAnyObjectByType<AudioManager>();
            }

            if (startWorldPosition == Vector3.zero && endWorldPosition == Vector3.zero)
            {
                startWorldPosition = transform.position;
                endWorldPosition = transform.position + Vector3.right * 2f;
            }

            SetupLineRenderer();

            if (followBall != null)
            {
                followBall.position = startWorldPosition;
            }

            if (approachCircle != null)
            {
                approachCircle.localScale = Vector3.one * approachStartScale;
            }

            previousTimeMs = GetCurrentTimeMs();
        }

        /// <summary>
        /// Mengatur pergerakan followBall, pengecekan tracking hold, dan penyelesaian slider setiap frame.
        /// </summary>
        private void Update()
        {
            if (isCompleted)
            {
                return;
            }

            if (gameManager != null && gameManager.CurrentState != GameState.Playing)
            {
                return;
            }

            float currentTimeMs = GetCurrentTimeMs();
            float deltaMs = Mathf.Max(0f, currentTimeMs - previousTimeMs);
            previousTimeMs = currentTimeMs;

            if (currentTimeMs < targetTimeMs)
            {
                UpdateApproachCircle(currentTimeMs);
                return;
            }

            if (!hasEnteredSlidePhase)
            {
                hasEnteredSlidePhase = true;
                if (approachCircle != null)
                {
                    approachCircle.gameObject.SetActive(false);
                }
            }

            float endTimeMs = targetTimeMs + Mathf.Max(1f, sliderDurationMs);
            float slideProgress = Mathf.Clamp01((currentTimeMs - targetTimeMs) / Mathf.Max(1f, sliderDurationMs));

            if (followBall != null)
            {
                followBall.position = Vector3.Lerp(startWorldPosition, endWorldPosition, slideProgress);
            }

            if (IsHoldPressed() && IsCursorWithinFollowBall())
            {
                if (!hasPlayedStartSound)
                {
                    hasPlayedStartSound = true;
                    if (audioManager != null)
                    {
                        audioManager.PlayHitSound();
                    }
                }

                trackedDurationMs += deltaMs;
                trackingAccumulatorMs += deltaMs;

                while (trackingAccumulatorMs >= Mathf.Max(10f, trackingTickIntervalMs))
                {
                    trackingAccumulatorMs -= Mathf.Max(10f, trackingTickIntervalMs);
                    if (gameManager != null)
                    {
                        gameManager.AddTrackingScore(trackingScorePerTick);
                    }
                }
            }
            else
            {
                trackingAccumulatorMs = 0f;
            }

            if (currentTimeMs >= endTimeMs)
            {
                CompleteSlider();
            }
        }

        /// <summary>
        /// Mengatur LineRenderer agar menggambar garis lurus dari titik awal ke titik akhir slider.
        /// </summary>
        private void SetupLineRenderer()
        {
            if (lineRenderer == null)
            {
                return;
            }

            lineRenderer.useWorldSpace = true;
            lineRenderer.positionCount = 2;
            lineRenderer.SetPosition(0, startWorldPosition);
            lineRenderer.SetPosition(1, endWorldPosition);
        }

        /// <summary>
        /// Mengambil waktu BGM saat ini dalam milidetik dari AudioManager.
        /// </summary>
        private float GetCurrentTimeMs()
        {
            return audioManager != null ? audioManager.BgmTimeMs : Time.time * 1000f;
        }

        /// <summary>
        /// Mengecilkan skala approachCircle menuju waktu mulai slider.
        /// </summary>
        private void UpdateApproachCircle(float currentTimeMs)
        {
            if (approachCircle == null)
            {
                return;
            }

            float spawnTimeMs = targetTimeMs - approachTimeMs;
            float progress = Mathf.Clamp01((currentTimeMs - spawnTimeMs) / Mathf.Max(1f, approachTimeMs));
            float scale = Mathf.Lerp(approachStartScale, approachEndScale, progress);
            approachCircle.localScale = Vector3.one * scale;
        }

        /// <summary>
        /// Memeriksa apakah pemain sedang menahan tombol kiri mouse atau tombol Z/X.
        /// </summary>
        private static bool IsHoldPressed()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            bool keyHeld = Keyboard.current != null &&
                           (Keyboard.current.zKey.isPressed || Keyboard.current.xKey.isPressed);
            bool mouseHeld = Mouse.current != null && Mouse.current.leftButton.isPressed;
            return keyHeld || mouseHeld;
#else
            return Input.GetKey(KeyCode.Z) ||
                   Input.GetKey(KeyCode.X) ||
                   Input.GetMouseButton(0);
#endif
        }

        /// <summary>
        /// Memeriksa apakah kursor mouse berada di dalam radius followBall di world 2D.
        /// </summary>
        private bool IsCursorWithinFollowBall()
        {
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
                if (mainCamera == null)
                {
                    return false;
                }
            }

            Vector3 ballPosition = followBall != null ? followBall.position : transform.position;
            Vector2 screenPosition = GetMouseScreenPosition();
            float depth = Mathf.Abs(mainCamera.transform.position.z - ballPosition.z);
            Vector3 worldPosition = mainCamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, depth));
            worldPosition.z = ballPosition.z;

            return Vector2.Distance(worldPosition, ballPosition) <= followRadius;
        }

        /// <summary>
        /// Membaca posisi kursor mouse di layar menggunakan Input System atau Legacy Input.
        /// </summary>
        private static Vector2 GetMouseScreenPosition()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
            return Input.mousePosition;
#endif
        }

        /// <summary>
        /// Menyelesaikan slider, mengirim judgment akhir ke GameManager, lalu menghancurkan objek.
        /// </summary>
        private void CompleteSlider()
        {
            isCompleted = true;

            float trackedRatio = trackedDurationMs / Mathf.Max(1f, sliderDurationMs);
            JudgmentType judgment = EvaluateSliderJudgment(trackedRatio);

            if (judgment != JudgmentType.Miss && audioManager != null)
            {
                audioManager.PlayHitSound();
            }

            if (gameManager != null)
            {
                gameManager.RegisterJudgment(judgment);
            }

            Destroy(gameObject);
        }

        /// <summary>
        /// Menentukan judgment akhir slider berdasarkan rasio durasi tracking pemain.
        /// </summary>
        private static JudgmentType EvaluateSliderJudgment(float trackedRatio)
        {
            if (trackedRatio >= 0.75f)
            {
                return JudgmentType.Perfect;
            }

            if (trackedRatio >= 0.45f)
            {
                return JudgmentType.Great;
            }

            if (trackedRatio >= 0.15f)
            {
                return JudgmentType.Good;
            }

            return JudgmentType.Miss;
        }
    }
}
