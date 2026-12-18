using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace OsuLowBudget.Gameplay
{
    public enum NoteType
    {
        Circle = 1,
        Slider = 2
    }

    /// <summary>
    /// Menyimpan data satu hit object hasil parsing dari blok [HitObjects] file .osu.
    /// </summary>
    [Serializable]
    public class NoteData
    {
        public NoteType noteType;
        public int timeMs;
        public Vector2 startPosition;
        public Vector2 endPosition;

        /// <summary>
        /// Inisialisasi data note dengan tipe, waktu (ms), posisi awal, dan posisi akhir.
        /// </summary>
        public NoteData(NoteType noteType, int timeMs, Vector2 startPosition, Vector2 endPosition)
        {
            this.noteType = noteType;
            this.timeMs = timeMs;
            this.startPosition = startPosition;
            this.endPosition = endPosition;
        }
    }

    /// <summary>
    /// Membaca file beatmap .osu dari StreamingAssets dan mem-parse blok [HitObjects].
    /// </summary>
    public class BeatmapParser : MonoBehaviour
    {
        private const float PlayfieldWidth = 512f;
        private const float PlayfieldHeight = 384f;
        private const int CircleTypeBit = 1;
        private const int SliderTypeBit = 2;

        [SerializeField] private string defaultBeatmapPath = "beatmap.osu";

        /// <summary>
        /// Memuat dan mem-parse beatmap default yang diatur di Inspector.
        /// </summary>
        public List<NoteData> ParseDefaultBeatmap()
        {
            return ParseFromStreamingAssets(defaultBeatmapPath);
        }

        /// <summary>
        /// Membaca file .osu dari folder StreamingAssets dan mengembalikan daftar NoteData.
        /// </summary>
        public static List<NoteData> ParseFromStreamingAssets(string relativeFilePath)
        {
            if (string.IsNullOrWhiteSpace(relativeFilePath))
            {
                Debug.LogError("[BeatmapParser] Path file .osu tidak boleh kosong.");
                return new List<NoteData>();
            }

            string normalizedPath = relativeFilePath.TrimStart('/', '\\');
            string fullPath = Path.Combine(Application.streamingAssetsPath, normalizedPath);

            if (!File.Exists(fullPath))
            {
                Debug.LogError($"[BeatmapParser] File beatmap tidak ditemukan di: {fullPath}");
                return new List<NoteData>();
            }

            string[] lines = File.ReadAllLines(fullPath);
            return ParseHitObjects(lines);
        }

        /// <summary>
        /// Mem-parse isi teks file .osu secara langsung (berguna jika dimuat via UnityWebRequest).
        /// </summary>
        public static List<NoteData> ParseFromText(string osuContent)
        {
            if (string.IsNullOrEmpty(osuContent))
            {
                return new List<NoteData>();
            }

            string[] lines = osuContent.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
            return ParseHitObjects(lines);
        }

        /// <summary>
        /// Mengambil dan mem-parse baris-baris yang berada di dalam blok [HitObjects] saja.
        /// </summary>
        private static List<NoteData> ParseHitObjects(IEnumerable<string> lines)
        {
            List<NoteData> notes = new List<NoteData>();
            bool inHitObjectsSection = false;

            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith("//", StringComparison.Ordinal))
                {
                    continue;
                }

                if (line.StartsWith("[", StringComparison.Ordinal) && line.EndsWith("]", StringComparison.Ordinal))
                {
                    if (inHitObjectsSection)
                    {
                        break;
                    }

                    inHitObjectsSection = string.Equals(line, "[HitObjects]", StringComparison.OrdinalIgnoreCase);
                    continue;
                }

                if (!inHitObjectsSection)
                {
                    continue;
                }

                if (TryParseHitObjectLine(line, out NoteData note))
                {
                    notes.Add(note);
                }
            }

            notes.Sort((a, b) => a.timeMs.CompareTo(b.timeMs));
            return notes;
        }

        /// <summary>
        /// Mem-parse satu baris [HitObjects] menjadi NoteData untuk tipe circle (bit 1) atau slider (bit 2).
        /// </summary>
        private static bool TryParseHitObjectLine(string line, out NoteData note)
        {
            note = null;
            string[] parts = line.Split(',');
            if (parts.Length < 4)
            {
                return false;
            }

            if (!TryParseClampedCoordinate(parts[0], PlayfieldWidth, out float x) ||
                !TryParseClampedCoordinate(parts[1], PlayfieldHeight, out float y) ||
                !TryParseTimeMs(parts[2], out int timeMs) ||
                !int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int rawType))
            {
                return false;
            }

            Vector2 startPosition = new Vector2(x, y);

            if ((rawType & CircleTypeBit) != 0)
            {
                note = new NoteData(NoteType.Circle, timeMs, startPosition, startPosition);
                return true;
            }

            if ((rawType & SliderTypeBit) != 0)
            {
                Vector2 endPosition = parts.Length > 5
                    ? ParseSliderEndPoint(parts[5], startPosition)
                    : startPosition;

                // Disimpan hanya titik awal dan titik akhir terakhir sebagai linear slider.
                note = new NoteData(NoteType.Slider, timeMs, startPosition, endPosition);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Mengambil titik akhir terakhir dari parameter kurva slider (format: curveType|x1:y1|...|xn:yn).
        /// </summary>
        private static Vector2 ParseSliderEndPoint(string curveData, Vector2 fallbackPosition)
        {
            if (string.IsNullOrWhiteSpace(curveData))
            {
                return fallbackPosition;
            }

            string[] tokens = curveData.Split('|');
            for (int i = tokens.Length - 1; i >= 1; i--)
            {
                string[] coords = tokens[i].Split(':');
                if (coords.Length >= 2 &&
                    TryParseClampedCoordinate(coords[0], PlayfieldWidth, out float endX) &&
                    TryParseClampedCoordinate(coords[1], PlayfieldHeight, out float endY))
                {
                    return new Vector2(endX, endY);
                }
            }

            return fallbackPosition;
        }

        /// <summary>
        /// Mengonversi string koordinat menjadi float yang dibatasi ke ukuran playfield osu! (0-512 / 0-384).
        /// </summary>
        private static bool TryParseClampedCoordinate(string value, float max, out float result)
        {
            if (float.TryParse(value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
            {
                result = Mathf.Clamp(parsed, 0f, max);
                return true;
            }

            result = 0f;
            return false;
        }

        /// <summary>
        /// Mengonversi string timestamp milidetik menjadi integer.
        /// </summary>
        private static bool TryParseTimeMs(string value, out int timeMs)
        {
            string trimmed = value.Trim();
            if (int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out timeMs))
            {
                return true;
            }

            if (float.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsedFloat))
            {
                timeMs = Mathf.RoundToInt(parsedFloat);
                return true;
            }

            timeMs = 0;
            return false;
        }
    }
}
