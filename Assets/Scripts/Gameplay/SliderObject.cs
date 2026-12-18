using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace OsuLowBudget.Gameplay
{
    /// <summary>
    /// Menggambar slider 2 layer (border + isi combo), SliderHead/SliderEnd, validasi head tap, tick/repeat/tail, dan fade-out.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class SliderObject : MonoBehaviour
    {
        private struct TickMarkerEntry
        {
            public int eventIndex;
            public int spanIndex;
            public SpriteRenderer renderer;
        }

        [Header("Slider References")]
        [SerializeField] private LineRenderer lineRenderer;
        [SerializeField] private LineRenderer borderLineRenderer;
        [SerializeField] private Transform sliderHead;
        [SerializeField] private Transform sliderEnd;
        [SerializeField] private Transform followBall;
        [SerializeField] private Transform approachCircle;

        [Header("Track Visuals")]
        [SerializeField] private float bodyWidth = 0.72f;
        [SerializeField] private float borderWidth = 0.86f;
        [SerializeField] private Color borderColor = new Color(1f, 1f, 1f, 0.92f);
        [SerializeField] private Sprite reverseArrowSprite;
        [SerializeField] private Sprite sliderFollowCircleSprite;

        [Header("Approach & Timing")]
        [SerializeField] private float approachStartScale = 3f;
        [SerializeField] private float approachEndScale = 1f;
        [SerializeField] private float targetTimeMs;
        [SerializeField] private float approachTimeMs = 800f;
        [SerializeField] private float singleSlideDurationMs = 500f;
        [SerializeField] private int slides = 1;

        [Header("Head & Tracking Settings")]
        [SerializeField] private float hitRadius = 0.7f;
        [SerializeField] private float goodWindowMs = 150f;
        [SerializeField] private float followRadius = 0.85f;
        [SerializeField] private int headHitScore = 30;
        [SerializeField] private int tickHitScore = 10;
        [SerializeField] private int repeatBounceScore = 30;
        [SerializeField] private int tailHitScore = 30;
        [SerializeField] private float exitFadeDuration = 0.18f;
        [SerializeField] private float trackingBallScaleMultiplier = 1.18f;

        private readonly List<Vector3> worldCurvePoints = new List<Vector3>();
        private readonly List<float> cumulativeLengths = new List<float>();
        private readonly List<SliderEventData> sliderEvents = new List<SliderEventData>();
        private readonly List<TickMarkerEntry> tickMarkers = new List<TickMarkerEntry>();
        private float totalCurveLength;

        private GameManager gameManager;
        private AudioManager audioManager;
        private Camera mainCamera;
        private Transform reverseMarker;

        private SpriteRenderer headRenderer;
        private SpriteRenderer headOverlayRenderer;
        private SpriteRenderer endRenderer;
        private SpriteRenderer ballRenderer;
        private SpriteRenderer approachRenderer;
        private SpriteRenderer reverseRenderer;
        private Transform followRingTransform;
        private SpriteRenderer followRingRenderer;
        private TextMeshPro headComboNumberText;

        private Vector3 followBallBaseScale = new Vector3(0.55f, 0.55f, 1f);
        private Color lineStartBaseColor = new Color(0.16f, 0.22f, 0.36f, 0.90f);
        private Color lineEndBaseColor = new Color(0.08f, 0.12f, 0.24f, 0.90f);
        private Color borderBaseColor = new Color(1f, 1f, 1f, 0.92f);
        private Color headBaseColor = new Color(0f, 0.9f, 1f, 1f);
        private Color headOverlayBaseColor = new Color(1f, 1f, 1f, 0.85f);
        private Color endBaseColor = new Color(0.08f, 0.12f, 0.24f, 0.92f);
        private Color ballBaseColor = Color.white;
        private Color reverseBaseColor = new Color(1f, 0.9f, 0.25f, 0.95f);

        private bool hasCustomComboColor;
        private HitSoundType headHitSound = HitSoundType.Normal;
        private int sortingOrderBase;
        private int nextEventIndex;
        private int totalCheckpoints;
        private int hitCheckpoints;
        private bool headResolved;
        private bool tailEvaluated;
        private bool isCompleted;
        private bool isAnimatingExit;
        private float exitElapsed;

        private float TotalDurationMs => Mathf.Max(1f, singleSlideDurationMs) * Mathf.Max(1, slides);

        private void Awake()
        {
            CacheRenderers();
        }

        /// <summary>
        /// Menginisialisasi slider linear 2 titik (kompatibel dengan pemanggilan lama).
        /// </summary>
        public void Initialize(
            Vector3 startWorld,
            Vector3 endWorld,
            float noteTimeMs,
            float noteApproachTimeMs,
            GameManager gm,
            AudioManager am)
        {
            List<Vector3> linearPoints = new List<Vector3> { startWorld, endWorld };
            Initialize(linearPoints, noteTimeMs, noteApproachTimeMs, singleSlideDurationMs, 1, null, gm, am, 0);
        }

        /// <summary>
        /// Menginisialisasi kurva multi-titik, durasi per slide, jumlah repeat (slides), dan referensi manager.
        /// </summary>
        public void Initialize(
            List<Vector3> curvePointsWorld,
            float noteTimeMs,
            float noteApproachTimeMs,
            float slideDurationMs,
            int repeatCount,
            GameManager gm,
            AudioManager am)
        {
            Initialize(curvePointsWorld, noteTimeMs, noteApproachTimeMs, slideDurationMs, repeatCount, null, gm, am, 0);
        }

        /// <summary>
        /// Menginisialisasi kurva slider lengkap dengan SliderEventData dan sorting order bertingkat.
        /// </summary>
        public void Initialize(
            List<Vector3> curvePointsWorld,
            float noteTimeMs,
            float noteApproachTimeMs,
            float slideDurationMs,
            int repeatCount,
            List<SliderEventData> events,
            GameManager gm,
            AudioManager am,
            int noteSortingOrderBase = 0)
        {
            CacheRenderers();
            EnsureVisualLayers();

            targetTimeMs = noteTimeMs;
            approachTimeMs = Mathf.Max(1f, noteApproachTimeMs);
            singleSlideDurationMs = slideDurationMs > 0f ? slideDurationMs : 500f;
            slides = Mathf.Max(1, repeatCount);
            gameManager = gm;
            audioManager = am;

            SetCurvePoints(curvePointsWorld);
            SetSliderEvents(events);
            SetupLineRenderer();
            SetupHeadAndBall();
            SetupTickMarkers();
            SetupReverseMarker();
            SetSortingOrderBase(noteSortingOrderBase);

            if (!headResolved && !isCompleted)
            {
                NoteLockTracker.Register(this, targetTimeMs);
            }
        }

        /// <summary>
        /// Menerapkan warna combo pada SliderHead, isi track gelap, SliderEnd, serta border terang di tepi slider.
        /// </summary>
        public void ConfigureComboColor(Color comboColor)
        {
            hasCustomComboColor = true;
            EnsureVisualLayers();
            CacheRenderers();

            headBaseColor = comboColor;

            Color bodyStart = Color.Lerp(comboColor, new Color(0.06f, 0.07f, 0.12f, 1f), 0.56f);
            bodyStart.a = 0.90f;
            Color bodyEnd = Color.Lerp(comboColor, new Color(0.04f, 0.05f, 0.10f, 1f), 0.68f);
            bodyEnd.a = 0.90f;

            lineStartBaseColor = bodyStart;
            lineEndBaseColor = bodyEnd;
            endBaseColor = bodyEnd;
            borderBaseColor = borderColor;

            ApplyTrackColors(1f);
        }

        /// <summary>
        /// Menampilkan nomor urutan combo di tengah SliderHead.
        /// </summary>
        public void ConfigureComboNumber(int comboNumber)
        {
            if (sliderHead == null)
            {
                return;
            }

            headComboNumberText = TargetCircle.EnsureComboNumberText(sliderHead, headComboNumberText, comboNumber, sortingOrderBase + 6);
        }

        /// <summary>
        /// Mengatur urutan sorting 8-layer per note agar slider awal tampil di atas slider berikutnya.
        /// </summary>
        public void SetSortingOrderBase(int baseOrder)
        {
            sortingOrderBase = baseOrder;
            CacheRenderers();

            if (borderLineRenderer != null)
            {
                borderLineRenderer.sortingOrder = sortingOrderBase;
            }

            if (lineRenderer != null)
            {
                lineRenderer.sortingOrder = sortingOrderBase + 1;
            }

            if (endRenderer != null)
            {
                endRenderer.sortingOrder = sortingOrderBase + 2;
            }

            for (int i = 0; i < tickMarkers.Count; i++)
            {
                if (tickMarkers[i].renderer != null)
                {
                    tickMarkers[i].renderer.sortingOrder = sortingOrderBase + 3;
                }
            }

            if (headRenderer != null)
            {
                headRenderer.sortingOrder = sortingOrderBase + 4;
            }

            if (headOverlayRenderer != null)
            {
                headOverlayRenderer.sortingOrder = sortingOrderBase + 5;
            }

            if (ballRenderer != null)
            {
                ballRenderer.sortingOrder = sortingOrderBase + 5;
            }

            if (reverseRenderer != null)
            {
                reverseRenderer.sortingOrder = sortingOrderBase + 6;
            }

            if (approachRenderer != null)
            {
                approachRenderer.sortingOrder = sortingOrderBase + 7;
            }

            if (followRingRenderer != null)
            {
                followRingRenderer.sortingOrder = sortingOrderBase + 6;
            }

            if (headComboNumberText != null)
            {
                headComboNumberText.sortingOrder = sortingOrderBase + 6;
            }
        }

        private void Start()
        {
            mainCamera = Camera.main;
            CacheRenderers();
            EnsureVisualLayers();

            if (gameManager == null)
            {
                gameManager = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
            }

            if (audioManager == null)
            {
                audioManager = FindAnyObjectByType<AudioManager>();
            }

            if (worldCurvePoints.Count < 2)
            {
                SetCurvePoints(new List<Vector3>
                {
                    transform.position,
                    transform.position + Vector3.right * 2f
                });
            }

            if (sliderEvents.Count == 0)
            {
                SetSliderEvents(null);
            }

            SetupLineRenderer();
            SetupHeadAndBall();
            if (tickMarkers.Count == 0)
            {
                SetupTickMarkers();
            }

            SetupReverseMarker();
            SetSortingOrderBase(sortingOrderBase);

            if (approachCircle != null)
            {
                approachCircle.localScale = Vector3.one * approachStartScale;
            }

            if (!headResolved && !isCompleted)
            {
                NoteLockTracker.Register(this, targetTimeMs);
            }
        }

        private void OnDestroy()
        {
            NoteLockTracker.Unregister(this);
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

            float currentTimeMs = GetCurrentTimeMs();

            if (!headResolved)
            {
                EvaluateHeadTapOrTimeout(currentTimeMs);
            }

            if (currentTimeMs < targetTimeMs)
            {
                if (!headResolved)
                {
                    UpdateApproachCircle(currentTimeMs);
                }

                return;
            }

            HideApproachAndHead();

            float slideDuration = Mathf.Max(1f, singleSlideDurationMs);
            float totalElapsedMs = Mathf.Clamp(currentTimeMs - targetTimeMs, 0f, TotalDurationMs);
            int currentSlideIndex = Mathf.Min(slides - 1, Mathf.FloorToInt(totalElapsedMs / slideDuration));
            float localProgress = Mathf.Clamp01((totalElapsedMs - currentSlideIndex * slideDuration) / slideDuration);
            float pathT = (currentSlideIndex % 2 == 0) ? localProgress : (1f - localProgress);

            if (followBall != null)
            {
                if (!followBall.gameObject.activeSelf)
                {
                    followBall.gameObject.SetActive(true);
                }

                followBall.position = EvaluateCurveAtProgress(pathT);
            }

            UpdateReverseMarker(currentSlideIndex);
            UpdateTickMarkers(currentSlideIndex);

            bool isTracking = GameplayInput.IsHoldPressed() && IsCursorWithinFollowBall();
            UpdateFollowBallScale(isTracking);
            ProcessSliderEvents(currentTimeMs, isTracking);

            if (currentTimeMs >= targetTimeMs + TotalDurationMs)
            {
                CompleteSlider(currentTimeMs, isTracking);
            }
        }

        private void CacheRenderers()
        {
            if (lineRenderer == null)
            {
                lineRenderer = GetComponent<LineRenderer>();
            }

            if (!hasCustomComboColor && lineRenderer != null)
            {
                lineStartBaseColor = lineRenderer.startColor;
                lineEndBaseColor = lineRenderer.endColor;
            }

            if (borderLineRenderer != null && !hasCustomComboColor)
            {
                borderBaseColor = borderColor;
            }

            if (sliderHead != null)
            {
                if (headRenderer == null)
                {
                    headRenderer = sliderHead.GetComponent<SpriteRenderer>();
                    if (!hasCustomComboColor && headRenderer != null)
                    {
                        headBaseColor = headRenderer.color;
                    }
                }

                if (headOverlayRenderer == null)
                {
                    Transform overlayTransform = sliderHead.Find("HeadOverlay");
                    if (overlayTransform != null)
                    {
                        headOverlayRenderer = overlayTransform.GetComponent<SpriteRenderer>();
                        if (headOverlayRenderer != null)
                        {
                            headOverlayBaseColor = headOverlayRenderer.color;
                        }
                    }
                }
            }

            if (sliderEnd != null && endRenderer == null)
            {
                endRenderer = sliderEnd.GetComponent<SpriteRenderer>();
                if (!hasCustomComboColor && endRenderer != null)
                {
                    endBaseColor = endRenderer.color;
                }
            }

            if (followBall != null)
            {
                if (ballRenderer == null)
                {
                    ballRenderer = followBall.GetComponent<SpriteRenderer>();
                    if (ballRenderer != null)
                    {
                        ballBaseColor = ballRenderer.color;
                    }
                }

                if (followBall.localScale.sqrMagnitude > 0.0001f)
                {
                    followBallBaseScale = followBall.localScale;
                }

                EnsureFollowRing();
            }

            if (approachCircle != null && approachRenderer == null)
            {
                approachRenderer = approachCircle.GetComponent<SpriteRenderer>();
            }
        }

        private void EnsureFollowRing()
        {
            if (followBall == null)
            {
                return;
            }

            if (followRingSpriteFallback() == null)
            {
                return;
            }

            if (followRingTransform == null)
            {
                Transform existingRing = followBall.Find("FollowRing");
                GameObject ringObj = existingRing != null
                    ? existingRing.gameObject
                    : new GameObject("FollowRing", typeof(SpriteRenderer));
                if (existingRing == null)
                {
                    ringObj.transform.SetParent(followBall, false);
                }

                followRingTransform = ringObj.transform;
                followRingTransform.localPosition = Vector3.zero;
                followRingTransform.localScale = Vector3.one * 1.15f;
                followRingRenderer = ringObj.GetComponent<SpriteRenderer>();
            }

            if (followRingRenderer != null)
            {
                followRingRenderer.sprite = sliderFollowCircleSprite;
                followRingRenderer.color = new Color(1f, 1f, 1f, 0.25f);
                followRingRenderer.sortingOrder = sortingOrderBase + 6;
            }
        }

        private Sprite followRingSpriteFallback()
        {
#if UNITY_EDITOR
            if (sliderFollowCircleSprite == null)
            {
                sliderFollowCircleSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Skin/sliderfollowcircle.png");
            }
#endif
            return sliderFollowCircleSprite;
        }

        /// <summary>
        /// Membuat fallback SliderBorder dan SliderEnd secara otomatis bila prefab belum memiliki child tersebut.
        /// </summary>
        private void EnsureVisualLayers()
        {
            if (borderLineRenderer == null && lineRenderer != null)
            {
                Transform existingBorder = transform.Find("SliderBorder");
                GameObject borderObj = existingBorder != null
                    ? existingBorder.gameObject
                    : new GameObject("SliderBorder", typeof(LineRenderer));
                if (existingBorder == null)
                {
                    borderObj.transform.SetParent(transform, false);
                }

                borderLineRenderer = borderObj.GetComponent<LineRenderer>();
                borderLineRenderer.sharedMaterial = lineRenderer.sharedMaterial;
                borderLineRenderer.useWorldSpace = true;
                borderLineRenderer.numCornerVertices = 6;
                borderLineRenderer.numCapVertices = 8;
            }

            if (sliderEnd == null)
            {
                Transform existingEnd = transform.Find("SliderEnd");
                if (existingEnd != null)
                {
                    sliderEnd = existingEnd;
                }
                else
                {
                    Sprite capSprite = headRenderer != null && headRenderer.sprite != null
                        ? headRenderer.sprite
                        : (ballRenderer != null ? ballRenderer.sprite : null);
                    if (capSprite != null)
                    {
                        GameObject endObj = new GameObject("SliderEnd", typeof(SpriteRenderer));
                        endObj.transform.SetParent(transform, false);
                        endObj.transform.localScale = Vector3.one * 0.8f;

                        endRenderer = endObj.GetComponent<SpriteRenderer>();
                        endRenderer.sprite = capSprite;
                        endRenderer.color = endBaseColor;
                        sliderEnd = endObj.transform;
                    }
                }
            }
        }

        private void SetSliderEvents(List<SliderEventData> events)
        {
            sliderEvents.Clear();
            nextEventIndex = 0;
            totalCheckpoints = 0;
            hitCheckpoints = 0;
            headResolved = false;
            tailEvaluated = false;
            headHitSound = HitSoundType.Normal;

            if (events != null && events.Count > 0)
            {
                sliderEvents.AddRange(events);
            }
            else
            {
                List<SliderEventData> fallback = BeatmapParser.GenerateSliderEvents(
                    targetTimeMs,
                    slides,
                    singleSlideDurationMs,
                    0f,
                    singleSlideDurationMs,
                    1f,
                    1f,
                    1f);
                sliderEvents.AddRange(fallback);
            }

            for (int i = 0; i < sliderEvents.Count; i++)
            {
                if (sliderEvents[i].eventType == SliderEventType.Head)
                {
                    headHitSound = sliderEvents[i].hitSound == HitSoundType.None ? HitSoundType.Normal : sliderEvents[i].hitSound;
                    break;
                }
            }

            totalCheckpoints = Mathf.Max(1, sliderEvents.Count);
        }

        private void EvaluateHeadTapOrTimeout(float currentTimeMs)
        {
            float headDeadlineMs = Mathf.Min(targetTimeMs + goodWindowMs, targetTimeMs + TotalDurationMs);
            if (currentTimeMs > headDeadlineMs)
            {
                headResolved = true;
                NoteLockTracker.Unregister(this);
                HideApproachAndHead();
                if (gameManager != null)
                {
                    gameManager.RegisterSliderBreak();
                }

                return;
            }

            if (!GameplayInput.HasUnconsumedTapThisFrame() ||
                !NoteLockTracker.IsEarliestNote(this, targetTimeMs))
            {
                return;
            }

            float deltaMs = Mathf.Abs(currentTimeMs - targetTimeMs);
            if (deltaMs > goodWindowMs || !IsCursorWithinSliderHead(currentTimeMs))
            {
                return;
            }

            GameplayInput.ConsumeTapThisFrame();
            headResolved = true;
            hitCheckpoints++;
            NoteLockTracker.Unregister(this);
            HideApproachAndHead();

            if (followBall != null)
            {
                followBall.gameObject.SetActive(true);
            }

            if (audioManager != null)
            {
                audioManager.PlayHitSound(headHitSound);
            }

            if (gameManager != null)
            {
                gameManager.RegisterSliderCheckpoint(headHitScore, incrementCombo: true);
            }
        }

        private void ProcessSliderEvents(float currentTimeMs, bool isTracking)
        {
            while (nextEventIndex < sliderEvents.Count && currentTimeMs >= sliderEvents[nextEventIndex].timeMs)
            {
                SliderEventData ev = sliderEvents[nextEventIndex];

                switch (ev.eventType)
                {
                    case SliderEventType.Head:
                        break;

                    case SliderEventType.Tick:
                        HideTickMarkerForEvent(nextEventIndex);
                        if (isTracking)
                        {
                            hitCheckpoints++;
                            if (audioManager != null)
                            {
                                audioManager.PlaySliderTickSound();
                            }

                            if (gameManager != null)
                            {
                                gameManager.RegisterSliderCheckpoint(tickHitScore, incrementCombo: true);
                            }
                        }
                        else if (gameManager != null)
                        {
                            gameManager.RegisterSliderBreak();
                        }
                        break;

                    case SliderEventType.Repeat:
                        if (isTracking)
                        {
                            hitCheckpoints++;
                            if (audioManager != null)
                            {
                                audioManager.PlayHitSound(ev.hitSound, 0.9f);
                            }

                            if (gameManager != null)
                            {
                                gameManager.RegisterSliderCheckpoint(repeatBounceScore, incrementCombo: true);
                            }
                        }
                        else if (gameManager != null)
                        {
                            gameManager.RegisterSliderBreak();
                        }
                        break;

                    case SliderEventType.Tail:
                        if (!tailEvaluated)
                        {
                            tailEvaluated = true;
                            if (isTracking)
                            {
                                hitCheckpoints++;
                                if (audioManager != null)
                                {
                                    audioManager.PlayHitSound(ev.hitSound, 0.9f);
                                }

                                if (gameManager != null)
                                {
                                    gameManager.RegisterSliderCheckpoint(tailHitScore, incrementCombo: true);
                                }
                            }
                        }
                        break;
                }

                nextEventIndex++;
            }
        }

        private void HideApproachAndHead()
        {
            if (approachCircle != null && approachCircle.gameObject.activeSelf)
            {
                approachCircle.gameObject.SetActive(false);
            }

            if (sliderHead != null && sliderHead.gameObject.activeSelf)
            {
                sliderHead.gameObject.SetActive(false);
            }

            if (headComboNumberText != null && headComboNumberText.gameObject.activeSelf)
            {
                headComboNumberText.gameObject.SetActive(false);
            }
        }

        private void SetupHeadAndBall()
        {
            if (worldCurvePoints.Count == 0)
            {
                return;
            }

            Vector3 startPos = worldCurvePoints[0];
            Vector3 endPos = worldCurvePoints[worldCurvePoints.Count - 1];

            if (sliderHead != null)
            {
                sliderHead.position = startPos;
                sliderHead.gameObject.SetActive(true);
            }

            if (sliderEnd != null)
            {
                sliderEnd.position = endPos;
                sliderEnd.gameObject.SetActive(true);
            }

            if (followBall != null)
            {
                followBall.position = startPos;
                followBall.localScale = followBallBaseScale;
                followBall.gameObject.SetActive(false);
            }
        }

        private void SetupTickMarkers()
        {
            for (int i = 0; i < tickMarkers.Count; i++)
            {
                if (tickMarkers[i].renderer != null)
                {
                    Destroy(tickMarkers[i].renderer.gameObject);
                }
            }

            tickMarkers.Clear();

            Sprite tickSprite = ballRenderer != null && ballRenderer.sprite != null
                ? ballRenderer.sprite
                : (headRenderer != null ? headRenderer.sprite : null);
            if (tickSprite == null)
            {
                return;
            }

            for (int i = 0; i < sliderEvents.Count; i++)
            {
                SliderEventData ev = sliderEvents[i];
                if (ev.eventType != SliderEventType.Tick)
                {
                    continue;
                }

                GameObject tickObj = new GameObject($"SliderTick_{i}", typeof(SpriteRenderer));
                tickObj.transform.SetParent(transform, false);
                tickObj.transform.position = EvaluateCurveAtProgress(ev.pathProgress);
                tickObj.transform.localScale = Vector3.one * 0.16f;

                SpriteRenderer tickRenderer = tickObj.GetComponent<SpriteRenderer>();
                tickRenderer.sprite = tickSprite;
                tickRenderer.color = new Color(1f, 0.96f, 0.72f, 0.92f);
                tickRenderer.sortingOrder = sortingOrderBase + 3;

                tickObj.SetActive(ev.spanIndex == 0);
                tickMarkers.Add(new TickMarkerEntry
                {
                    eventIndex = i,
                    spanIndex = ev.spanIndex,
                    renderer = tickRenderer
                });
            }
        }

        private void UpdateTickMarkers(int currentSlideIndex)
        {
            for (int i = 0; i < tickMarkers.Count; i++)
            {
                TickMarkerEntry entry = tickMarkers[i];
                if (entry.renderer == null)
                {
                    continue;
                }

                bool shouldBeVisible = entry.spanIndex == currentSlideIndex && entry.eventIndex >= nextEventIndex;
                if (entry.renderer.gameObject.activeSelf != shouldBeVisible)
                {
                    entry.renderer.gameObject.SetActive(shouldBeVisible);
                }
            }
        }

        private void HideTickMarkerForEvent(int eventIndex)
        {
            for (int i = 0; i < tickMarkers.Count; i++)
            {
                if (tickMarkers[i].eventIndex == eventIndex && tickMarkers[i].renderer != null)
                {
                    tickMarkers[i].renderer.gameObject.SetActive(false);
                    break;
                }
            }
        }

        private void SetCurvePoints(List<Vector3> points)
        {
            worldCurvePoints.Clear();
            cumulativeLengths.Clear();
            totalCurveLength = 0f;

            if (points == null || points.Count == 0)
            {
                return;
            }

            for (int i = 0; i < points.Count; i++)
            {
                Vector3 pt = points[i];
                pt.z = 0f;
                worldCurvePoints.Add(pt);

                if (i == 0)
                {
                    cumulativeLengths.Add(0f);
                }
                else
                {
                    totalCurveLength += Vector3.Distance(worldCurvePoints[i - 1], pt);
                    cumulativeLengths.Add(totalCurveLength);
                }
            }
        }

        private void SetupLineRenderer()
        {
            if (worldCurvePoints.Count < 2)
            {
                return;
            }

            Vector3[] positions = worldCurvePoints.ToArray();

            if (lineRenderer != null)
            {
                lineRenderer.useWorldSpace = true;
                lineRenderer.startWidth = bodyWidth;
                lineRenderer.endWidth = bodyWidth;
                lineRenderer.numCornerVertices = 6;
                lineRenderer.numCapVertices = 8;
                lineRenderer.positionCount = positions.Length;
                lineRenderer.SetPositions(positions);
            }

            if (borderLineRenderer != null)
            {
                borderLineRenderer.useWorldSpace = true;
                borderLineRenderer.startWidth = borderWidth;
                borderLineRenderer.endWidth = borderWidth;
                borderLineRenderer.numCornerVertices = 6;
                borderLineRenderer.numCapVertices = 8;
                borderLineRenderer.positionCount = positions.Length;
                borderLineRenderer.SetPositions(positions);
            }

            ApplyTrackColors(1f);
        }

        private void ApplyTrackColors(float alphaFactor)
        {
            if (lineRenderer != null)
            {
                Color startCol = lineStartBaseColor;
                Color endCol = lineEndBaseColor;
                startCol.a = lineStartBaseColor.a * alphaFactor;
                endCol.a = lineEndBaseColor.a * alphaFactor;
                lineRenderer.startColor = startCol;
                lineRenderer.endColor = endCol;
            }

            if (borderLineRenderer != null)
            {
                Color bCol = borderBaseColor;
                bCol.a = borderBaseColor.a * alphaFactor;
                borderLineRenderer.startColor = bCol;
                borderLineRenderer.endColor = bCol;
            }

            if (headRenderer != null)
            {
                Color hCol = headBaseColor;
                hCol.a = headBaseColor.a * alphaFactor;
                headRenderer.color = hCol;
            }

            if (headOverlayRenderer != null)
            {
                Color hoCol = headOverlayBaseColor;
                hoCol.a = headOverlayBaseColor.a * alphaFactor;
                headOverlayRenderer.color = hoCol;
            }

            if (endRenderer != null)
            {
                Color eCol = endBaseColor;
                eCol.a = endBaseColor.a * alphaFactor;
                endRenderer.color = eCol;
            }
        }

        private void SetupReverseMarker()
        {
            if (slides <= 1 || reverseMarker != null)
            {
                return;
            }

            Sprite markerSprite = reverseArrowSprite != null
                ? reverseArrowSprite
                : (ballRenderer != null ? ballRenderer.sprite : null);
            if (markerSprite == null)
            {
                return;
            }

            GameObject markerObj = new GameObject("ReverseMarker", typeof(SpriteRenderer));
            markerObj.transform.SetParent(transform, false);
            markerObj.transform.localScale = Vector3.one * (reverseArrowSprite != null ? 0.68f : 0.28f);

            reverseRenderer = markerObj.GetComponent<SpriteRenderer>();
            reverseRenderer.sprite = markerSprite;
            reverseRenderer.color = reverseArrowSprite != null ? Color.white : reverseBaseColor;
            reverseRenderer.sortingOrder = sortingOrderBase + 6;

            reverseMarker = markerObj.transform;
            UpdateReverseMarker(0);
        }

        private void UpdateReverseMarker(int currentSlideIndex)
        {
            if (reverseMarker == null || worldCurvePoints.Count < 2)
            {
                return;
            }

            bool hasMoreRepeats = currentSlideIndex < slides - 1;
            reverseMarker.gameObject.SetActive(hasMoreRepeats);
            if (!hasMoreRepeats)
            {
                return;
            }

            bool atEnd = (currentSlideIndex % 2) == 0;
            int count = worldCurvePoints.Count;
            reverseMarker.position = atEnd ? worldCurvePoints[count - 1] : worldCurvePoints[0];

            if (reverseArrowSprite != null)
            {
                Vector3 dir = atEnd
                    ? (worldCurvePoints[count - 2] - worldCurvePoints[count - 1])
                    : (worldCurvePoints[1] - worldCurvePoints[0]);
                if (dir.sqrMagnitude > 0.0001f)
                {
                    float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                    reverseMarker.rotation = Quaternion.Euler(0f, 0f, angleDeg);
                }
            }
        }

        private Vector3 EvaluateCurveAtProgress(float progress)
        {
            if (worldCurvePoints.Count == 0)
            {
                return transform.position;
            }

            if (worldCurvePoints.Count == 1 || totalCurveLength <= 0.0001f)
            {
                return worldCurvePoints[0];
            }

            float targetDistance = Mathf.Clamp01(progress) * totalCurveLength;
            for (int i = 1; i < cumulativeLengths.Count; i++)
            {
                if (cumulativeLengths[i] >= targetDistance)
                {
                    float prevDist = cumulativeLengths[i - 1];
                    float segLen = Mathf.Max(0.0001f, cumulativeLengths[i] - prevDist);
                    float segT = (targetDistance - prevDist) / segLen;
                    return Vector3.Lerp(worldCurvePoints[i - 1], worldCurvePoints[i], segT);
                }
            }

            return worldCurvePoints[worldCurvePoints.Count - 1];
        }

        private float GetCurrentTimeMs()
        {
            return audioManager != null ? audioManager.BgmTimeMs : Time.time * 1000f;
        }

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

        private void UpdateFollowBallScale(bool isTracking)
        {
            if (followBall == null)
            {
                return;
            }

            float targetMult = isTracking ? trackingBallScaleMultiplier : 1f;
            float t = 1f - Mathf.Exp(-18f * Time.deltaTime);
            followBall.localScale = Vector3.Lerp(followBall.localScale, followBallBaseScale * targetMult, t);

            if (followRingTransform != null && followRingRenderer != null)
            {
                float targetRingScale = isTracking ? 2.15f : 1.15f;
                float targetRingAlpha = isTracking ? 0.95f : 0.25f;
                followRingTransform.localScale = Vector3.Lerp(followRingTransform.localScale, Vector3.one * targetRingScale, t);

                Color rc = followRingRenderer.color;
                rc.a = Mathf.Lerp(rc.a, targetRingAlpha, t);
                followRingRenderer.color = rc;
            }
        }

        private bool IsCursorWithinSliderHead(float currentTimeMs)
        {
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            Vector3 headPos = worldCurvePoints.Count > 0 ? worldCurvePoints[0] : transform.position;
            if (!GameplayInput.TryGetPointerWorldPosition(mainCamera, headPos.z, out Vector3 worldPosition))
            {
                return false;
            }

            if (Vector2.Distance(worldPosition, headPos) <= hitRadius)
            {
                return true;
            }

            if (currentTimeMs > targetTimeMs && followBall != null)
            {
                return Vector2.Distance(worldPosition, followBall.position) <= hitRadius;
            }

            return false;
        }

        private bool IsCursorWithinFollowBall()
        {
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            Vector3 ballPosition = followBall != null ? followBall.position : transform.position;
            if (!GameplayInput.TryGetPointerWorldPosition(mainCamera, ballPosition.z, out Vector3 worldPosition))
            {
                return false;
            }

            return Vector2.Distance(worldPosition, ballPosition) <= followRadius;
        }

        private void CompleteSlider(float currentTimeMs, bool isTracking)
        {
            if (!headResolved)
            {
                headResolved = true;
                NoteLockTracker.Unregister(this);
                HideApproachAndHead();
                if (gameManager != null)
                {
                    gameManager.RegisterSliderBreak();
                }
            }

            ProcessSliderEvents(currentTimeMs, isTracking);

            isCompleted = true;
            NoteLockTracker.Unregister(this);
            HideApproachAndHead();

            if (reverseMarker != null)
            {
                reverseMarker.gameObject.SetActive(false);
            }

            JudgmentType judgment = EvaluateSliderJudgment(hitCheckpoints, totalCheckpoints);
            Vector3 finalPosition = GetFinalEndpointWorldPosition();

            if (gameManager != null)
            {
                gameManager.RegisterJudgment(judgment, finalPosition, incrementComboOnHit: false);
            }

            isAnimatingExit = true;
            exitElapsed = 0f;
        }

        private void UpdateExitAnimation()
        {
            exitElapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(exitElapsed / Mathf.Max(0.01f, exitFadeDuration));
            float alphaFactor = 1f - progress;

            ApplyTrackColors(alphaFactor);

            if (ballRenderer != null && followBall != null && followBall.gameObject.activeSelf)
            {
                Color c = ballBaseColor;
                c.a = ballBaseColor.a * alphaFactor;
                ballRenderer.color = c;
            }

            if (followRingRenderer != null && followRingTransform != null && followRingTransform.gameObject.activeInHierarchy)
            {
                Color rc = followRingRenderer.color;
                rc.a *= alphaFactor;
                followRingRenderer.color = rc;
            }

            if (headComboNumberText != null && headComboNumberText.gameObject.activeInHierarchy)
            {
                Color nc = headComboNumberText.color;
                nc.a = alphaFactor;
                headComboNumberText.color = nc;
            }

            if (progress >= 1f)
            {
                Destroy(gameObject);
            }
        }

        private Vector3 GetFinalEndpointWorldPosition()
        {
            if (worldCurvePoints.Count == 0)
            {
                return transform.position;
            }

            return (slides % 2 == 1)
                ? worldCurvePoints[worldCurvePoints.Count - 1]
                : worldCurvePoints[0];
        }

        private static JudgmentType EvaluateSliderJudgment(int hits, int total)
        {
            int safeTotal = Mathf.Max(1, total);
            if (hits >= safeTotal)
            {
                return JudgmentType.Perfect;
            }

            if (hits * 2 >= safeTotal)
            {
                return JudgmentType.Great;
            }

            if (hits > 0)
            {
                return JudgmentType.Good;
            }

            return JudgmentType.Miss;
        }
    }
}
