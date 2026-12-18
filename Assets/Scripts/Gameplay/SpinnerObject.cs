using UnityEngine;

namespace OsuLowBudget.Gameplay
{
    /// <summary>
    /// Mengatur logika gameplay dan visual Spinner (disc, ring glow, spinner aura, approach circle, dan bonus spin).
    /// </summary>
    public class SpinnerObject : MonoBehaviour
    {
        [Header("Sprites")]
        [SerializeField] private Sprite discSprite;
        [SerializeField] private Sprite ringGlowSprite;
        [SerializeField] private Sprite approachSprite;
        [SerializeField] private Sprite spinnerGlowSprite;

        [Header("Spinner Settings")]
        [SerializeField] private float approachStartScale = 4.8f;
        [SerializeField] private float approachEndScale = 0.9f;
        [SerializeField] private int bonusScorePerExtraSpin = 1000;
        [SerializeField] private float exitFadeDuration = 0.2f;

        private GameManager gameManager;
        private AudioManager audioManager;
        private Camera mainCamera;

        private Transform discTransform;
        private Transform ringTransform;
        private Transform auraTransform;
        private Transform approachTransform;

        private SpriteRenderer discRenderer;
        private SpriteRenderer ringRenderer;
        private SpriteRenderer auraRenderer;
        private SpriteRenderer approachRenderer;

        private float startTimeMs;
        private float endTimeMs;
        private float requiredSpins = 3f;
        private HitSoundType hitSound = HitSoundType.Normal;
        private int sortingOrderBase;

        private bool hasInitialAngle;
        private float lastAngleDeg;
        private float totalSpins;
        private int lastFullSpinCount;
        private float visualSpinAngleDeg;

        private bool isCompleted;
        private bool isAnimatingExit;
        private float exitElapsed;

        private Color discBaseColor = new Color(0.18f, 0.78f, 1f, 0.92f);
        private Color ringBaseColor = new Color(1f, 1f, 1f, 0.88f);
        private Color auraBaseColor = new Color(0.35f, 0.85f, 1f, 0.45f);

        /// <summary>
        /// Menginisialisasi durasi spinner, target putaran dari OD, hitsound, manager, sorting order, dan sprite visual.
        /// </summary>
        public void Initialize(
            float spinnerStartMs,
            float spinnerEndMs,
            float overallDifficulty,
            HitSoundType spinnerHitSound,
            GameManager gm,
            AudioManager am,
            int noteSortingOrderBase,
            Sprite disc = null,
            Sprite ringGlow = null,
            Sprite approach = null,
            Sprite glow = null)
        {
            startTimeMs = spinnerStartMs;
            endTimeMs = Mathf.Max(spinnerStartMs + 100f, spinnerEndMs);
            hitSound = spinnerHitSound == HitSoundType.None ? HitSoundType.Normal : spinnerHitSound;
            gameManager = gm;
            audioManager = am;
            sortingOrderBase = noteSortingOrderBase;

            if (disc != null) discSprite = disc;
            if (ringGlow != null) ringGlowSprite = ringGlow;
            if (approach != null) approachSprite = approach;
            if (glow != null) spinnerGlowSprite = glow;

            float durationSec = Mathf.Max(0.1f, (endTimeMs - startTimeMs) / 1000f);
            float od = Mathf.Clamp(overallDifficulty, 0f, 10f);
            float spinsPerSec = od < 5f ? 3f + 0.4f * od : 5f + 0.5f * (od - 5f);
            requiredSpins = Mathf.Max(1f, durationSec * spinsPerSec * 0.5f);

            EnsureVisualLayers();
            ApplySortingOrders();
            UpdateVisualProgress(0f);
        }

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

            EnsureVisualLayers();
            ApplySortingOrders();
        }

        private void Update()
        {
            if (isAnimatingExit)
            {
                UpdateExitAnimation();
                return;
            }

            if (isCompleted)
            {
                return;
            }

            if (gameManager != null && gameManager.CurrentState != GameState.Playing)
            {
                return;
            }

            float currentTimeMs = audioManager != null ? audioManager.BgmTimeMs : Time.time * 1000f;

            if (currentTimeMs < startTimeMs)
            {
                SetVisualsActive(false);
                return;
            }

            SetVisualsActive(true);

            float duration = Mathf.Max(1f, endTimeMs - startTimeMs);
            float timeProgress = Mathf.Clamp01((currentTimeMs - startTimeMs) / duration);
            if (approachTransform != null)
            {
                float scale = Mathf.Lerp(approachStartScale, approachEndScale, timeProgress);
                approachTransform.localScale = Vector3.one * scale;
            }

            UpdateSpinInput();

            float spinProgress = Mathf.Clamp01(totalSpins / Mathf.Max(0.1f, requiredSpins));
            UpdateVisualProgress(spinProgress);

            if (currentTimeMs >= endTimeMs)
            {
                CompleteSpinner();
            }
        }

        private void UpdateSpinInput()
        {
            if (!GameplayInput.IsHoldPressed())
            {
                hasInitialAngle = false;
                return;
            }

            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            if (!GameplayInput.TryGetPointerWorldPosition(mainCamera, transform.position.z, out Vector3 worldPos))
            {
                return;
            }

            Vector2 offset = new Vector2(worldPos.x - transform.position.x, worldPos.y - transform.position.y);
            if (offset.sqrMagnitude < 0.0025f)
            {
                return;
            }

            float currentAngleDeg = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;
            if (!hasInitialAngle)
            {
                hasInitialAngle = true;
                lastAngleDeg = currentAngleDeg;
                return;
            }

            float deltaDeg = Mathf.DeltaAngle(lastAngleDeg, currentAngleDeg);
            lastAngleDeg = currentAngleDeg;

            float absDelta = Mathf.Abs(deltaDeg);
            if (absDelta <= 0.01f)
            {
                return;
            }

            totalSpins += absDelta / 360f;
            visualSpinAngleDeg += deltaDeg;

            if (discTransform != null)
            {
                discTransform.rotation = Quaternion.Euler(0f, 0f, visualSpinAngleDeg);
            }

            if (auraTransform != null)
            {
                auraTransform.rotation = Quaternion.Euler(0f, 0f, visualSpinAngleDeg * 0.5f);
            }

            int fullSpins = Mathf.FloorToInt(totalSpins);
            if (fullSpins > lastFullSpinCount)
            {
                int gainedSpins = fullSpins - lastFullSpinCount;
                lastFullSpinCount = fullSpins;

                for (int i = 0; i < gainedSpins; i++)
                {
                    if (totalSpins >= requiredSpins)
                    {
                        if (audioManager != null)
                        {
                            audioManager.PlayHitSound(HitSoundType.Whistle, 0.85f);
                        }

                        if (gameManager != null)
                        {
                            gameManager.AddTrackingScore(bonusScorePerExtraSpin);
                        }
                    }
                    else if (audioManager != null)
                    {
                        audioManager.PlayHitSound(HitSoundType.Normal, 0.65f);
                    }
                }
            }
        }

        private void UpdateVisualProgress(float spinProgress)
        {
            bool isCleared = totalSpins >= requiredSpins;

            if (discTransform != null)
            {
                float discScale = Mathf.Lerp(1.1f, 2.05f, spinProgress);
                discTransform.localScale = Vector3.one * discScale;
            }

            if (ringTransform != null)
            {
                float ringScale = Mathf.Lerp(1.22f, 2.25f, spinProgress);
                ringTransform.localScale = Vector3.one * ringScale;
            }

            if (discRenderer != null)
            {
                discBaseColor = isCleared
                    ? new Color(1f, 0.84f, 0.35f, 0.94f)
                    : Color.Lerp(new Color(0.18f, 0.78f, 1f, 0.90f), new Color(0.95f, 0.98f, 1f, 0.95f), spinProgress);
                discRenderer.color = discBaseColor;
            }

            if (ringRenderer != null)
            {
                ringBaseColor = isCleared
                    ? new Color(1f, 0.9f, 0.4f, 1f)
                    : new Color(1f, 1f, 1f, Mathf.Lerp(0.6f, 0.95f, spinProgress));
                ringRenderer.color = ringBaseColor;
            }

            if (auraRenderer != null)
            {
                auraBaseColor = isCleared
                    ? new Color(1f, 0.82f, 0.3f, 0.72f)
                    : new Color(0.35f, 0.85f, 1f, Mathf.Lerp(0.25f, 0.62f, spinProgress));
                auraRenderer.color = auraBaseColor;
            }
        }

        private void CompleteSpinner()
        {
            isCompleted = true;

            float ratio = totalSpins / Mathf.Max(0.1f, requiredSpins);
            JudgmentType judgment = EvaluateSpinnerJudgment(ratio);

            if (judgment != JudgmentType.Miss && audioManager != null)
            {
                audioManager.PlayHitSound(hitSound);
            }

            if (approachTransform != null)
            {
                approachTransform.gameObject.SetActive(false);
            }

            if (gameManager != null)
            {
                gameManager.RegisterJudgment(judgment, transform.position);
            }

            isAnimatingExit = true;
            exitElapsed = 0f;
        }

        private void UpdateExitAnimation()
        {
            exitElapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(exitElapsed / Mathf.Max(0.01f, exitFadeDuration));
            float alphaFactor = 1f - progress;

            if (discRenderer != null)
            {
                Color c = discBaseColor;
                c.a = discBaseColor.a * alphaFactor;
                discRenderer.color = c;
            }

            if (ringRenderer != null)
            {
                Color c = ringBaseColor;
                c.a = ringBaseColor.a * alphaFactor;
                ringRenderer.color = c;
            }

            if (auraRenderer != null)
            {
                Color c = auraBaseColor;
                c.a = auraBaseColor.a * alphaFactor;
                auraRenderer.color = c;
            }

            if (progress >= 1f)
            {
                Destroy(gameObject);
            }
        }

        private void EnsureVisualLayers()
        {
            if (auraTransform == null)
            {
                auraTransform = FindOrCreateLayer("SpinnerAura", new Vector3(450f, 2.8f, 1f), spinnerGlowSprite, auraBaseColor, out auraRenderer);
            }
            else if (auraRenderer == null)
            {
                auraRenderer = auraTransform.GetComponent<SpriteRenderer>();
                if (spinnerGlowSprite != null && auraRenderer != null) auraRenderer.sprite = spinnerGlowSprite;
            }

            if (discTransform == null)
            {
                discTransform = FindOrCreateLayer("SpinnerDisc", Vector3.one * 1.1f, discSprite, discBaseColor, out discRenderer);
            }
            else if (discRenderer == null)
            {
                discRenderer = discTransform.GetComponent<SpriteRenderer>();
                if (discSprite != null && discRenderer != null) discRenderer.sprite = discSprite;
            }

            if (ringTransform == null)
            {
                ringTransform = FindOrCreateLayer("SpinnerRing", Vector3.one * 1.22f, ringGlowSprite, ringBaseColor, out ringRenderer);
            }
            else if (ringRenderer == null)
            {
                ringRenderer = ringTransform.GetComponent<SpriteRenderer>();
                if (ringGlowSprite != null && ringRenderer != null) ringRenderer.sprite = ringGlowSprite;
            }

            if (approachTransform == null)
            {
                approachTransform = FindOrCreateLayer("ApproachCircle", Vector3.one * approachStartScale, approachSprite, Color.white, out approachRenderer);
            }
            else if (approachRenderer == null)
            {
                approachRenderer = approachTransform.GetComponent<SpriteRenderer>();
                if (approachSprite != null && approachRenderer != null) approachRenderer.sprite = approachSprite;
            }
        }

        private Transform FindOrCreateLayer(
            string childName,
            Vector3 defaultScale,
            Sprite sprite,
            Color color,
            out SpriteRenderer sr)
        {
            Transform existing = transform.Find(childName);
            GameObject go = existing != null
                ? existing.gameObject
                : new GameObject(childName, typeof(SpriteRenderer));
            if (existing == null)
            {
                go.transform.SetParent(transform, false);
                go.transform.localScale = defaultScale;
            }

            sr = go.GetComponent<SpriteRenderer>();
            if (sprite != null)
            {
                sr.sprite = sprite;
            }

            sr.color = color;
            return go.transform;
        }

        private void ApplySortingOrders()
        {
            if (auraRenderer != null) auraRenderer.sortingOrder = sortingOrderBase + 1;
            if (discRenderer != null) discRenderer.sortingOrder = sortingOrderBase + 2;
            if (ringRenderer != null) ringRenderer.sortingOrder = sortingOrderBase + 3;
            if (approachRenderer != null) approachRenderer.sortingOrder = sortingOrderBase + 5;
        }

        private void SetVisualsActive(bool active)
        {
            if (auraTransform != null && auraTransform.gameObject.activeSelf != active) auraTransform.gameObject.SetActive(active);
            if (discTransform != null && discTransform.gameObject.activeSelf != active) discTransform.gameObject.SetActive(active);
            if (ringTransform != null && ringTransform.gameObject.activeSelf != active) ringTransform.gameObject.SetActive(active);
            if (approachTransform != null && approachTransform.gameObject.activeSelf != active) approachTransform.gameObject.SetActive(active);
        }

        private static JudgmentType EvaluateSpinnerJudgment(float ratio)
        {
            if (ratio >= 1f)
            {
                return JudgmentType.Perfect;
            }

            if (ratio >= 0.75f)
            {
                return JudgmentType.Great;
            }

            if (ratio >= 0.4f)
            {
                return JudgmentType.Good;
            }

            return JudgmentType.Miss;
        }
    }
}
