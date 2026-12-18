using System.Collections.Generic;
using UnityEngine;

namespace OsuLowBudget.Gameplay
{
    /// <summary>
    /// Memunculkan TargetCircle dan SliderObject berdasarkan waktu BGM dan data beatmap .osu.
    /// </summary>
    public class TargetSpawner : MonoBehaviour
    {
        private const float OsuWidth = 512f;
        private const float OsuHeight = 384f;
        private const float OsuHalfWidth = OsuWidth * 0.5f;
        private const float OsuHalfHeight = OsuHeight * 0.5f;
        private const float OsuAspect = OsuWidth / OsuHeight;

        [Header("Beatmap & Audio")]
        [SerializeField] private string beatmapRelativePath = "Songs/Fallen Down/toby fox - Fallen Down (Kyrian) [Normal].osu";
        [SerializeField] private float approachTimeMs = 800f;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private AudioSource bgmAudioSource;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private BackgroundController backgroundController;
        [SerializeField] private bool autoLoadOnStart = true;

        [Header("Prefabs & Visuals")]
        [SerializeField] private GameObject targetCirclePrefab;
        [SerializeField] private GameObject sliderObjectPrefab;
        [SerializeField] private GameObject spinnerObjectPrefab;
        [SerializeField] private Sprite followPointSprite;
        [SerializeField] private Sprite spinnerDiscSprite;
        [SerializeField] private Sprite spinnerRingGlowSprite;
        [SerializeField] private Sprite spinnerApproachSprite;
        [SerializeField] private Sprite spinnerGlowSprite;

        [Header("Playfield Mapping")]
        [SerializeField] private Camera targetCamera;
        [SerializeField, Range(0.1f, 1f)] private float playfieldCoverage = 0.8f;

        private List<NoteData> notes = new List<NoteData>();
        private int nextNoteIndex;
        private int spawnOrderIndex;
        private int currentDifficultyMultiplier = 3;
        private Vector3 lastSpawnedEndWorldPos;
        private float lastSpawnedEndTimeMs;
        private bool lastSpawnedWasSpinner;

        public BeatmapData CurrentBeatmap { get; private set; }
        public string BeatmapRelativePath => beatmapRelativePath;
        public float ApproachTimeMs => approachTimeMs;

        /// <summary>
        /// Mengembalikan true jika seluruh note pada beatmap sudah selesai di-spawn dan tidak ada note aktif tersisa.
        /// </summary>
        public bool HasNoActiveOrPendingNotes => (notes == null || nextNoteIndex >= notes.Count) && transform.childCount == 0;

        /// <summary>
        /// Mengambil referensi kamera utama dan memuat beatmap saat scene dimulai.
        /// </summary>
        private void Start()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }

            EnsureBackgroundController();
            EnsureFollowPointSprite();

            if (autoLoadOnStart)
            {
                LoadBeatmap(beatmapRelativePath);
            }
        }

        /// <summary>
        /// Memeriksa waktu BGM setiap frame untuk memunculkan note sesuai approachTimeMs.
        /// </summary>
        private void Update()
        {
            GameManager resolvedGm = gameManager != null ? gameManager : GameManager.Instance;
            if (resolvedGm != null && resolvedGm.CurrentState != GameState.Playing)
            {
                return;
            }

            if (notes == null || nextNoteIndex >= notes.Count)
            {
                return;
            }

            if (!TryGetCurrentSongTimeMs(out float currentTimeMs))
            {
                return;
            }

            while (nextNoteIndex < notes.Count && currentTimeMs >= notes[nextNoteIndex].timeMs - approachTimeMs)
            {
                SpawnNote(notes[nextNoteIndex], nextNoteIndex);
                nextNoteIndex++;
            }
        }

        /// <summary>
        /// Mengambil waktu lagu aktif dari AudioManager (termasuk lead-in) atau fallback AudioSource.
        /// </summary>
        private bool TryGetCurrentSongTimeMs(out float currentTimeMs)
        {
            if (audioManager != null && audioManager.IsSongRunning)
            {
                currentTimeMs = audioManager.BgmTimeMs;
                return true;
            }

            AudioSource activeSource = GetActiveBgmSource();
            if (activeSource != null && activeSource.isPlaying)
            {
                currentTimeMs = activeSource.time * 1000f;
                return true;
            }

            currentTimeMs = 0f;
            return false;
        }

        /// <summary>
        /// Memuat daftar NoteData, metadata lagu, dan melakukan preload audio dari folder lagu di StreamingAssets.
        /// </summary>
        public void LoadBeatmap(string relativeFilePath)
        {
            beatmapRelativePath = relativeFilePath;
            CurrentBeatmap = BeatmapParser.ParseBeatmapFromStreamingAssets(relativeFilePath);
            notes = CurrentBeatmap.notes ?? new List<NoteData>();
            currentDifficultyMultiplier = CurrentBeatmap.difficultyMultiplier;
            ResetSpawnState();

            if (audioManager != null && !string.IsNullOrWhiteSpace(CurrentBeatmap.audioRelativePath))
            {
                audioManager.PreloadBgmFromStreamingAssets(CurrentBeatmap.audioRelativePath);
            }

            EnsureBackgroundController();
            if (backgroundController != null)
            {
                backgroundController.LoadBackgroundFromStreamingAssets(CurrentBeatmap.backgroundRelativePath);
            }
        }

        private void EnsureBackgroundController()
        {
            if (backgroundController == null)
            {
                backgroundController = FindAnyObjectByType<BackgroundController>();
            }

            if (backgroundController == null)
            {
                backgroundController = gameObject.AddComponent<BackgroundController>();
            }
        }

        private void EnsureFollowPointSprite()
        {
            if (followPointSprite == null && targetCirclePrefab != null &&
                targetCirclePrefab.TryGetComponent(out SpriteRenderer circleRenderer))
            {
                followPointSprite = circleRenderer.sprite;
            }
        }

        /// <summary>
        /// Menghapus note yang masih aktif dan mengulang indeks spawn dari awal beatmap.
        /// </summary>
        public void ResetSpawnState()
        {
            nextNoteIndex = 0;
            spawnOrderIndex = 0;
            lastSpawnedWasSpinner = false;
            NoteLockTracker.ClearAll();

            GameManager resolvedGameManager = gameManager != null ? gameManager : GameManager.Instance;
            if (resolvedGameManager != null)
            {
                resolvedGameManager.SetDifficultyMultiplier(currentDifficultyMultiplier);
            }

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }
        }

        /// <summary>
        /// Mengembalikan AudioSource BGM yang aktif dari bgmAudioSource atau AudioManager.
        /// </summary>
        private AudioSource GetActiveBgmSource()
        {
            if (bgmAudioSource != null)
            {
                return bgmAudioSource;
            }

            return audioManager != null ? audioManager.BgmSource : null;
        }

        /// <summary>
        /// Menginstansiasi prefab TargetCircle atau SliderObject sesuai tipe NoteData.
        /// </summary>
        private void SpawnNote(NoteData note, int noteIndex)
        {
            Vector3 startWorldPos = ConvertOsuToWorldPosition(note.startPosition);
            int sortingOrderBase = Mathf.Max(-32000, -spawnOrderIndex * 8);
            spawnOrderIndex++;

            Color comboColor = GetComboColor(note.comboColorIndex);
            GameManager resolvedGameManager = gameManager != null ? gameManager : GameManager.Instance;

            if (noteIndex > 0 && !note.isNewCombo && !lastSpawnedWasSpinner && note.noteType != NoteType.Spinner)
            {
                SpawnFollowPointLine(lastSpawnedEndWorldPos, startWorldPos, lastSpawnedEndTimeMs, note.timeMs, sortingOrderBase - 1);
            }

            Vector3 noteEndWorldPos = startWorldPos;
            float noteEndTimeMs = note.timeMs;

            if (note.noteType == NoteType.Circle)
            {
                if (targetCirclePrefab == null)
                {
                    Debug.LogWarning("[TargetSpawner] targetCirclePrefab belum di-assign.");
                    return;
                }

                GameObject circleObj = Instantiate(targetCirclePrefab, startWorldPos, Quaternion.identity, transform);
                if (circleObj.TryGetComponent(out TargetCircle targetCircle))
                {
                    targetCircle.Initialize(note.timeMs, approachTimeMs, resolvedGameManager, audioManager, sortingOrderBase);
                    targetCircle.ConfigureStyleAndAudio(comboColor, note.hitSound, note.comboNumber);
                }

                lastSpawnedWasSpinner = false;
            }
            else if (note.noteType == NoteType.Slider)
            {
                if (sliderObjectPrefab == null)
                {
                    Debug.LogWarning("[TargetSpawner] sliderObjectPrefab belum di-assign.");
                    return;
                }

                GameObject sliderObj = Instantiate(sliderObjectPrefab, startWorldPos, Quaternion.identity, transform);
                List<Vector3> worldCurve = ConvertCurveToWorldPositions(note);

                if (sliderObj.TryGetComponent(out SliderObject sliderComponent))
                {
                    sliderComponent.Initialize(
                        worldCurve,
                        note.timeMs,
                        approachTimeMs,
                        note.singleSlideDurationMs,
                        note.slides,
                        note.sliderEvents,
                        resolvedGameManager,
                        audioManager,
                        sortingOrderBase);
                    sliderComponent.ConfigureComboColor(comboColor);
                    sliderComponent.ConfigureComboNumber(note.comboNumber);
                }
                else
                {
                    Vector3 endWorldPos = worldCurve.Count > 0 ? worldCurve[worldCurve.Count - 1] : ConvertOsuToWorldPosition(note.endPosition);
                    ConfigureLinearSliderVisual(sliderObj, startWorldPos, endWorldPos);
                }

                Vector3 curveEnd = worldCurve.Count > 0 ? worldCurve[worldCurve.Count - 1] : ConvertOsuToWorldPosition(note.endPosition);
                noteEndWorldPos = (note.slides % 2 == 0) ? startWorldPos : curveEnd;
                noteEndTimeMs = note.timeMs + note.TotalDurationMs;
                lastSpawnedWasSpinner = false;
            }
            else if (note.noteType == NoteType.Spinner)
            {
                Vector3 centerWorldPos = ConvertOsuToWorldPosition(new Vector2(SliderCurveBuilder.PlayfieldWidth * 0.5f, SliderCurveBuilder.PlayfieldHeight * 0.5f));
                GameObject spinnerObj = spinnerObjectPrefab != null
                    ? Instantiate(spinnerObjectPrefab, centerWorldPos, Quaternion.identity, transform)
                    : new GameObject("SpinnerObject", typeof(SpinnerObject));

                if (spinnerObjectPrefab == null)
                {
                    spinnerObj.transform.SetParent(transform, false);
                    spinnerObj.transform.position = centerWorldPos;
                }

                SpinnerObject spinner = spinnerObj.GetComponent<SpinnerObject>();
                if (spinner == null)
                {
                    spinner = spinnerObj.AddComponent<SpinnerObject>();
                }

                float od = CurrentBeatmap != null ? CurrentBeatmap.overallDifficulty : 5f;
                spinner.Initialize(
                    note.timeMs,
                    note.endTimeMs,
                    od,
                    note.hitSound,
                    resolvedGameManager,
                    audioManager,
                    sortingOrderBase,
                    spinnerDiscSprite,
                    spinnerRingGlowSprite,
                    spinnerApproachSprite,
                    spinnerGlowSprite);

                noteEndWorldPos = centerWorldPos;
                noteEndTimeMs = note.endTimeMs;
                lastSpawnedWasSpinner = true;
            }

            lastSpawnedEndWorldPos = noteEndWorldPos;
            lastSpawnedEndTimeMs = noteEndTimeMs;
        }

        private void SpawnFollowPointLine(
            Vector3 startWorld,
            Vector3 endWorld,
            float startTimeMs,
            float endTimeMs,
            int sortingOrder)
        {
            EnsureFollowPointSprite();
            if (followPointSprite == null)
            {
                return;
            }

            GameObject followObj = new GameObject("FollowPoints", typeof(FollowPointLine));
            followObj.transform.SetParent(transform, false);
            FollowPointLine line = followObj.GetComponent<FollowPointLine>();
            line.Initialize(startWorld, endWorld, startTimeMs, endTimeMs, approachTimeMs, followPointSprite, audioManager, sortingOrder);
        }

        private Color GetComboColor(int colorIndex)
        {
            if (CurrentBeatmap != null && CurrentBeatmap.comboColors != null && CurrentBeatmap.comboColors.Count > 0)
            {
                int safeIndex = ((colorIndex % CurrentBeatmap.comboColors.Count) + CurrentBeatmap.comboColors.Count) % CurrentBeatmap.comboColors.Count;
                return CurrentBeatmap.comboColors[safeIndex];
            }

            return new Color(0f, 0.9f, 1f, 1f);
        }

        /// <summary>
        /// Mengonversi seluruh titik kurva osu! pada NoteData menjadi posisi world 2D.
        /// </summary>
        private List<Vector3> ConvertCurveToWorldPositions(NoteData note)
        {
            List<Vector3> worldPoints = new List<Vector3>();
            if (note.curvePoints != null && note.curvePoints.Count >= 2)
            {
                for (int i = 0; i < note.curvePoints.Count; i++)
                {
                    worldPoints.Add(ConvertOsuToWorldPosition(note.curvePoints[i]));
                }
            }
            else
            {
                worldPoints.Add(ConvertOsuToWorldPosition(note.startPosition));
                worldPoints.Add(ConvertOsuToWorldPosition(note.endPosition));
            }

            return worldPoints;
        }

        /// <summary>
        /// Mengatur LineRenderer pada SliderObject jika tersedia agar menampilkan jalur linear slider.
        /// </summary>
        private void ConfigureLinearSliderVisual(GameObject sliderObj, Vector3 startWorldPos, Vector3 endWorldPos)
        {
            if (sliderObj.TryGetComponent(out LineRenderer lineRenderer))
            {
                lineRenderer.useWorldSpace = true;
                lineRenderer.positionCount = 2;
                lineRenderer.SetPosition(0, startWorldPos);
                lineRenderer.SetPosition(1, endWorldPos);
            }
        }

        /// <summary>
        /// Mengonversi koordinat osu! (512x384, Y ke bawah) ke posisi world 2D di tengah layar kamera.
        /// </summary>
        public Vector3 ConvertOsuToWorldPosition(Vector2 osuPosition)
        {
            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam == null)
            {
                return Vector3.zero;
            }

            float maxHalfHeight = cam.orthographicSize * playfieldCoverage;
            float maxHalfWidth = cam.orthographicSize * cam.aspect * playfieldCoverage;

            float playfieldHalfHeight = Mathf.Min(maxHalfHeight, maxHalfWidth / OsuAspect);
            float playfieldHalfWidth = playfieldHalfHeight * OsuAspect;

            float normalizedX = (osuPosition.x - OsuHalfWidth) / OsuHalfWidth;
            float normalizedY = (OsuHalfHeight - osuPosition.y) / OsuHalfHeight;

            Vector3 camPos = cam.transform.position;
            float worldX = camPos.x + normalizedX * playfieldHalfWidth;
            float worldY = camPos.y + normalizedY * playfieldHalfHeight;

            return new Vector3(worldX, worldY, 0f);
        }
    }
}
