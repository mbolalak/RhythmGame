using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace OsuLowBudget.Gameplay
{
    public enum JudgmentType
    {
        Perfect,
        Great,
        Good,
        Miss
    }

    /// <summary>
    /// Mengatur animasi approach circle, deteksi aim & tap, perhitungan judgment, dan penghancuran target circle.
    /// </summary>
    public class TargetCircle : MonoBehaviour
    {
        [Header("Approach Circle")]
        [SerializeField] private Transform approachCircle;
        [SerializeField] private float approachStartScale = 3f;
        [SerializeField] private float approachEndScale = 1f;

        [Header("Timing & Aim")]
        [SerializeField] private float targetTimeMs;
        [SerializeField] private float approachTimeMs = 800f;
        [SerializeField] private float hitRadius = 0.7f;
        [SerializeField] private float perfectWindowMs = 50f;
        [SerializeField] private float greatWindowMs = 100f;
        [SerializeField] private float goodWindowMs = 150f;

        private GameManager gameManager;
        private AudioManager audioManager;
        private Camera mainCamera;
        private bool isResolved;

        /// <summary>
        /// Menginisialisasi parameter timing dan referensi manager saat circle di-spawn.
        /// </summary>
        public void Initialize(float noteTimeMs, float noteApproachTimeMs, GameManager gm, AudioManager am)
        {
            targetTimeMs = noteTimeMs;
            approachTimeMs = Mathf.Max(1f, noteApproachTimeMs);
            gameManager = gm;
            audioManager = am;
        }

        /// <summary>
        /// Mengambil referensi kamera, manager, dan mengatur skala awal approach circle.
        /// </summary>
        private void Start()
        {
            mainCamera = Camera.main;

            if (gameManager == null)
            {
                gameManager = GameManager.Instance != null ? GameManager.Instance : FindFirstObjectByType<GameManager>();
            }

            if (audioManager == null)
            {
                audioManager = FindFirstObjectByType<AudioManager>();
            }

            if (approachCircle != null)
            {
                approachCircle.localScale = Vector3.one * approachStartScale;
            }
        }

        /// <summary>
        /// Memperbarui ukuran approach circle dan memeriksa input tap atau timeout miss setiap frame.
        /// </summary>
        private void Update()
        {
            if (isResolved)
            {
                return;
            }

            if (gameManager != null && gameManager.CurrentState != GameState.Playing)
            {
                return;
            }

            float currentTimeMs = GetCurrentTimeMs();
            UpdateApproachCircle(currentTimeMs);

            if (currentTimeMs > targetTimeMs + goodWindowMs)
            {
                ResolveCircle(JudgmentType.Miss, playHitSound: false);
                return;
            }

            if (IsTapPressedThisFrame() && IsCursorWithinTarget())
            {
                float deltaMs = Mathf.Abs(currentTimeMs - targetTimeMs);
                if (deltaMs <= goodWindowMs)
                {
                    JudgmentType judgment = EvaluateJudgment(deltaMs);
                    ResolveCircle(judgment, playHitSound: true);
                }
            }
        }

        /// <summary>
        /// Mengambil waktu BGM saat ini dalam milidetik dari AudioManager.
        /// </summary>
        private float GetCurrentTimeMs()
        {
            return audioManager != null ? audioManager.BgmTimeMs : Time.time * 1000f;
        }

        /// <summary>
        /// Mengecilkan skala approachCircle secara linear menuju targetTimeMs.
        /// </summary>
        private void UpdateApproachCircle(float currentTimeMs)
        {
            if (approachCircle == null)
            {
                return;
            }

            float spawnTimeMs = targetTimeMs - approachTimeMs;
            float progress = Mathf.Clamp01((currentTimeMs - spawnTimeMs) / Mathf.Max(1f, approachTimeMs));
            float currentScale = Mathf.Lerp(approachStartScale, approachEndScale, progress);
            approachCircle.localScale = Vector3.one * currentScale;
        }

        /// <summary>
        /// Memeriksa apakah kursor mouse berada di dalam area radius target circle pada world 2D.
        /// </summary>
        private bool IsCursorWithinTarget()
        {
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
                if (mainCamera == null)
                {
                    return false;
                }
            }

            Vector2 screenPosition = GetMouseScreenPosition();
            float depth = Mathf.Abs(mainCamera.transform.position.z - transform.position.z);
            Vector3 worldPosition = mainCamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, depth));
            worldPosition.z = transform.position.z;

            return Vector2.Distance(worldPosition, transform.position) <= hitRadius;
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
        /// Mendeteksi input tap dari tombol Z, X, atau klik kiri mouse pada frame ini.
        /// </summary>
        private static bool IsTapPressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            bool keyPressed = Keyboard.current != null &&
                              (Keyboard.current.zKey.wasPressedThisFrame || Keyboard.current.xKey.wasPressedThisFrame);
            bool mousePressed = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            return keyPressed || mousePressed;
#else
            return Input.GetKeyDown(KeyCode.Z) ||
                   Input.GetKeyDown(KeyCode.X) ||
                   Input.GetMouseButtonDown(0);
#endif
        }

        /// <summary>
        /// Menentukan hasil judgment berdasarkan selisih waktu absolut terhadap targetTimeMs.
        /// </summary>
        private JudgmentType EvaluateJudgment(float absDeltaMs)
        {
            if (absDeltaMs <= perfectWindowMs)
            {
                return JudgmentType.Perfect;
            }

            if (absDeltaMs <= greatWindowMs)
            {
                return JudgmentType.Great;
            }

            if (absDeltaMs <= goodWindowMs)
            {
                return JudgmentType.Good;
            }

            return JudgmentType.Miss;
        }

        /// <summary>
        /// Mengirim judgment ke GameManager, memutar hit sound jika kena, lalu menghancurkan objek.
        /// </summary>
        private void ResolveCircle(JudgmentType judgment, bool playHitSound)
        {
            isResolved = true;

            if (playHitSound && audioManager != null)
            {
                audioManager.PlayHitSound();
            }

            if (gameManager != null)
            {
                gameManager.RegisterJudgment(judgment);
            }

            Destroy(gameObject);
        }
    }
}
