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
        [SerializeField] private string beatmapRelativePath = "beatmap.osu";
        [SerializeField] private float approachTimeMs = 800f;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private AudioSource bgmAudioSource;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private bool autoLoadOnStart = true;

        [Header("Prefabs")]
        [SerializeField] private GameObject targetCirclePrefab;
        [SerializeField] private GameObject sliderObjectPrefab;

        [Header("Playfield Mapping")]
        [SerializeField] private Camera targetCamera;
        [SerializeField, Range(0.1f, 1f)] private float playfieldCoverage = 0.8f;

        private List<NoteData> notes = new List<NoteData>();
        private int nextNoteIndex;

        /// <summary>
        /// Mengambil referensi kamera utama dan memuat beatmap saat scene dimulai.
        /// </summary>
        private void Start()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }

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
            if (notes == null || nextNoteIndex >= notes.Count)
            {
                return;
            }

            AudioSource activeSource = GetActiveBgmSource();
            if (activeSource == null || !activeSource.isPlaying)
            {
                return;
            }

            float currentTimeMs = activeSource.time * 1000f;
            while (nextNoteIndex < notes.Count && currentTimeMs >= notes[nextNoteIndex].timeMs - approachTimeMs)
            {
                SpawnNote(notes[nextNoteIndex]);
                nextNoteIndex++;
            }
        }

        /// <summary>
        /// Memuat daftar NoteData dari file .osu di StreamingAssets dan mereset indeks spawn.
        /// </summary>
        public void LoadBeatmap(string relativeFilePath)
        {
            beatmapRelativePath = relativeFilePath;
            notes = BeatmapParser.ParseFromStreamingAssets(relativeFilePath);
            nextNoteIndex = 0;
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
        private void SpawnNote(NoteData note)
        {
            Vector3 startWorldPos = ConvertOsuToWorldPosition(note.startPosition);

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
                    GameManager resolvedGameManager = gameManager != null ? gameManager : GameManager.Instance;
                    targetCircle.Initialize(note.timeMs, approachTimeMs, resolvedGameManager, audioManager);
                }

                return;
            }

            if (note.noteType == NoteType.Slider)
            {
                if (sliderObjectPrefab == null)
                {
                    Debug.LogWarning("[TargetSpawner] sliderObjectPrefab belum di-assign.");
                    return;
                }

                GameObject sliderObj = Instantiate(sliderObjectPrefab, startWorldPos, Quaternion.identity, transform);
                Vector3 endWorldPos = ConvertOsuToWorldPosition(note.endPosition);

                if (sliderObj.TryGetComponent(out SliderObject sliderComponent))
                {
                    GameManager resolvedGameManager = gameManager != null ? gameManager : GameManager.Instance;
                    sliderComponent.Initialize(startWorldPos, endWorldPos, note.timeMs, approachTimeMs, resolvedGameManager, audioManager);
                }
                else
                {
                    ConfigureLinearSliderVisual(sliderObj, startWorldPos, endWorldPos);
                }
            }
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
