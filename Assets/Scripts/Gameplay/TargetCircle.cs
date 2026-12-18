using TMPro;
using UnityEngine;

namespace OsuLowBudget.Gameplay
{
    /// <summary>
    /// Mengatur animasi approach circle, note lock, aim & tap, hit burst, dan judgment target circle.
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

        [Header("Hit Burst Animation")]
        [SerializeField] private float burstDuration = 0.18f;
        [SerializeField] private float burstEndScale = 1.45f;
        [SerializeField] private float missFadeDuration = 0.12f;

        private GameManager gameManager;
        private AudioManager audioManager;
        private Camera mainCamera;
        private SpriteRenderer mainRenderer;
        private SpriteRenderer overlayRenderer;
        private SpriteRenderer approachRenderer;
        private TextMeshPro comboNumberText;
        private Color baseColor = Color.white;
        private Color overlayBaseColor = new Color(1f, 1f, 1f, 0.85f);
        private bool hasCustomColor;
        private HitSoundType hitSound = HitSoundType.Normal;
        private Vector3 initialScale = Vector3.one;
        private int sortingOrderBase;

        private bool isResolved;
        private bool isAnimatingExit;
        private bool isMissExit;
        private float exitElapsed;

        /// <summary>
        /// Menginisialisasi parameter timing, referensi manager, sorting order, dan mendaftarkan note ke NoteLockTracker.
        /// </summary>
        public void Initialize(
            float noteTimeMs,
            float noteApproachTimeMs,
            GameManager gm,
            AudioManager am,
            int noteSortingOrderBase = 0)
        {
            targetTimeMs = noteTimeMs;
            approachTimeMs = Mathf.Max(1f, noteApproachTimeMs);
            gameManager = gm;
            audioManager = am;
            SetSortingOrderBase(noteSortingOrderBase);

            if (!isResolved)
            {
                NoteLockTracker.Register(this, targetTimeMs);
            }
        }

        /// <summary>
        /// Mengatur warna combo, tipe hitsound (Normal/Whistle/Finish/Clap), dan nomor combo di tengah circle.
        /// </summary>
        public void ConfigureStyleAndAudio(Color comboColor, HitSoundType noteHitSound, int comboNumber = 1)
        {
            hitSound = noteHitSound == HitSoundType.None ? HitSoundType.Normal : noteHitSound;
            baseColor = comboColor;
            hasCustomColor = true;

            if (mainRenderer == null)
            {
                mainRenderer = GetComponent<SpriteRenderer>();
            }

            if (mainRenderer != null)
            {
                mainRenderer.color = baseColor;
            }

            comboNumberText = EnsureComboNumberText(transform, comboNumberText, comboNumber, sortingOrderBase + 6);
        }

        internal static TextMeshPro EnsureComboNumberText(Transform parent, TextMeshPro existing, int comboNumber, int sortingOrder)
        {
            if (parent == null)
            {
                return existing;
            }

            TextMeshPro tmp = existing;
            if (tmp == null)
            {
                Transform child = parent.Find("ComboNumber");
                GameObject numObj = child != null ? child.gameObject : new GameObject("ComboNumber");
                if (child == null)
                {
                    numObj.transform.SetParent(parent, false);
                }

                tmp = numObj.GetComponent<TextMeshPro>();
                if (tmp == null)
                {
                    tmp = numObj.AddComponent<TextMeshPro>();
                }
            }

            tmp.text = Mathf.Max(1, comboNumber).ToString();
            tmp.fontSize = 4.2f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.sortingOrder = sortingOrder;
            tmp.gameObject.SetActive(true);

            RectTransform rect = tmp.rectTransform;
            if (rect != null)
            {
                rect.sizeDelta = new Vector2(1.4f, 1.4f);
                rect.localPosition = new Vector3(0f, 0f, -0.01f);
                rect.localScale = Vector3.one;
            }

            return tmp;
        }

        /// <summary>
        /// Mengatur urutan sorting render agar note yang lebih awal selalu tampil di atas note berikutnya.
        /// </summary>
        public void SetSortingOrderBase(int baseOrder)
        {
            sortingOrderBase = baseOrder;

            if (mainRenderer == null)
            {
                mainRenderer = GetComponent<SpriteRenderer>();
            }

            if (approachRenderer == null && approachCircle != null)
            {
                approachRenderer = approachCircle.GetComponent<SpriteRenderer>();
            }

            if (overlayRenderer == null)
            {
                Transform overlayTransform = transform.Find("CircleOverlay");
                if (overlayTransform != null)
                {
                    overlayRenderer = overlayTransform.GetComponent<SpriteRenderer>();
                    if (overlayRenderer != null)
                    {
                        overlayBaseColor = overlayRenderer.color;
                    }
                }
            }

            if (mainRenderer != null)
            {
                mainRenderer.sortingOrder = sortingOrderBase + 4;
            }

            if (overlayRenderer != null)
            {
                overlayRenderer.sortingOrder = sortingOrderBase + 5;
            }

            if (approachRenderer != null)
            {
                approachRenderer.sortingOrder = sortingOrderBase + 7;
            }

            if (comboNumberText != null)
            {
                comboNumberText.sortingOrder = sortingOrderBase + 6;
            }
        }

        /// <summary>
        /// Mengambil referensi kamera, SpriteRenderer, manager, dan mengatur skala awal approach circle.
        /// </summary>
        private void Start()
        {
            mainCamera = Camera.main;
            mainRenderer = GetComponent<SpriteRenderer>();
            if (approachCircle != null)
            {
                approachRenderer = approachCircle.GetComponent<SpriteRenderer>();
            }

            initialScale = transform.localScale;

            if (mainRenderer != null)
            {
                if (hasCustomColor)
                {
                    mainRenderer.color = baseColor;
                }
                else
                {
                    baseColor = mainRenderer.color;
                }
            }

            if (gameManager == null)
            {
                gameManager = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
            }

            if (audioManager == null)
            {
                audioManager = FindAnyObjectByType<AudioManager>();
            }

            if (approachCircle != null)
            {
                approachCircle.localScale = Vector3.one * approachStartScale;
            }

            SetSortingOrderBase(sortingOrderBase);

            if (!isResolved)
            {
                NoteLockTracker.Register(this, targetTimeMs);
            }
        }

        /// <summary>
        /// Memastikan note terlepas dari NoteLockTracker saat GameObject dihancurkan.
        /// </summary>
        private void OnDestroy()
        {
            NoteLockTracker.Unregister(this);
        }

        /// <summary>
        /// Memperbarui approach circle, animasi hit burst, serta memeriksa input tap (dengan Note Lock) atau timeout miss.
        /// </summary>
        private void Update()
        {
            if (isAnimatingExit)
            {
                UpdateExitAnimation();
                return;
            }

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

            if (GameplayInput.HasUnconsumedTapThisFrame() &&
                IsCursorWithinTarget() &&
                NoteLockTracker.IsEarliestNote(this, targetTimeMs))
            {
                float deltaMs = Mathf.Abs(currentTimeMs - targetTimeMs);
                if (deltaMs <= goodWindowMs)
                {
                    GameplayInput.ConsumeTapThisFrame();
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
            }

            if (!GameplayInput.TryGetPointerWorldPosition(mainCamera, transform.position.z, out Vector3 worldPosition))
            {
                return false;
            }

            return Vector2.Distance(worldPosition, transform.position) <= hitRadius;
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
        /// Mengirim judgment ke GameManager, memutar hit sound jika kena, lalu memicu animasi hit burst/fade.
        /// </summary>
        private void ResolveCircle(JudgmentType judgment, bool playHitSound)
        {
            isResolved = true;
            NoteLockTracker.Unregister(this);

            if (approachCircle != null)
            {
                approachCircle.gameObject.SetActive(false);
            }

            if (playHitSound && audioManager != null)
            {
                audioManager.PlayHitSound(hitSound);
            }

            if (gameManager != null)
            {
                gameManager.RegisterJudgment(judgment, transform.position);
            }

            isAnimatingExit = true;
            isMissExit = judgment == JudgmentType.Miss;
            exitElapsed = 0f;

            if (!isMissExit && comboNumberText != null)
            {
                comboNumberText.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Menjalankan animasi hit burst (membesar & memudar) atau miss fade sebelum objek dihancurkan.
        /// </summary>
        private void UpdateExitAnimation()
        {
            exitElapsed += Time.deltaTime;
            float duration = isMissExit ? missFadeDuration : burstDuration;
            float progress = Mathf.Clamp01(exitElapsed / Mathf.Max(0.01f, duration));

            if (!isMissExit)
            {
                float scaleFactor = Mathf.Lerp(1f, burstEndScale, progress);
                transform.localScale = initialScale * scaleFactor;
            }
            else
            {
                transform.position += Vector3.down * (0.4f * Time.deltaTime);
            }

            if (mainRenderer != null)
            {
                Color color = baseColor;
                color.a = Mathf.Lerp(baseColor.a, 0f, progress);
                mainRenderer.color = color;
            }

            if (overlayRenderer != null)
            {
                Color oc = overlayBaseColor;
                oc.a = Mathf.Lerp(overlayBaseColor.a, 0f, progress);
                overlayRenderer.color = oc;
            }

            if (comboNumberText != null && comboNumberText.gameObject.activeSelf)
            {
                Color nc = comboNumberText.color;
                nc.a = Mathf.Lerp(1f, 0f, progress);
                comboNumberText.color = nc;
            }

            if (progress >= 1f)
            {
                Destroy(gameObject);
            }
        }
    }
}
