using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace OsuLowBudget.Gameplay
{
    /// <summary>
    /// Membaca file beatmap .osu dari StreamingAssets dan mem-parse [General], [Metadata], [Difficulty], [TimingPoints], dan [HitObjects].
    /// </summary>
    public class BeatmapParser : MonoBehaviour
    {
        private struct ParsedNoteEntry
        {
            public NoteData note;
            public int colorSkip;
        }

        private const int CircleTypeBit = 1;
        private const int SliderTypeBit = 2;
        private const int NewComboBit = 4;
        private const int SpinnerTypeBit = 8;
        private const float DefaultSliderMultiplier = 1.4f;
        private const float DefaultSliderTickRate = 1f;
        private const float DefaultBeatLengthMs = 500f;

        [SerializeField] private string defaultBeatmapPath = "Songs/Fallen Down/toby fox - Fallen Down (Kyrian) [Normal].osu";

        /// <summary>
        /// Memuat dan mem-parse daftar note beatmap default yang diatur di Inspector.
        /// </summary>
        public List<NoteData> ParseDefaultBeatmap()
        {
            return ParseFromStreamingAssets(defaultBeatmapPath);
        }

        /// <summary>
        /// Memuat dan mem-parse seluruh BeatmapData dari beatmap default di Inspector.
        /// </summary>
        public BeatmapData ParseDefaultBeatmapData()
        {
            return ParseBeatmapFromStreamingAssets(defaultBeatmapPath);
        }

        /// <summary>
        /// Memindai seluruh file .osu di dalam folder StreamingAssets/Songs (atau subfolder tertentu) untuk Song Select.
        /// </summary>
        public static List<string> DiscoverBeatmapsInStreamingAssets(string songsSubfolder = "Songs")
        {
            List<string> results = new List<string>();
            string streamingRoot = Path.GetFullPath(Application.streamingAssetsPath);
            string searchRoot = string.IsNullOrWhiteSpace(songsSubfolder)
                ? streamingRoot
                : Path.GetFullPath(Path.Combine(streamingRoot, songsSubfolder.TrimStart('/', '\\')));

            if (!Directory.Exists(searchRoot))
            {
                return results;
            }

            string[] osuFiles = Directory.GetFiles(searchRoot, "*.osu", SearchOption.AllDirectories);
            string normalizedRoot = streamingRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;

            for (int i = 0; i < osuFiles.Length; i++)
            {
                string fullFile = Path.GetFullPath(osuFiles[i]);
                if (fullFile.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
                {
                    string relative = fullFile.Substring(normalizedRoot.Length).Replace('\\', '/');
                    results.Add(relative);
                }
            }

            results.Sort(StringComparer.OrdinalIgnoreCase);
            return results;
        }

        /// <summary>
        /// Membaca file .osu dari folder StreamingAssets dan mengembalikan daftar NoteData.
        /// </summary>
        public static List<NoteData> ParseFromStreamingAssets(string relativeFilePath)
        {
            return ParseBeatmapFromStreamingAssets(relativeFilePath).notes;
        }

        /// <summary>
        /// Membaca file .osu dari folder StreamingAssets dan mengembalikan BeatmapData lengkap beserta path audio relatifnya.
        /// </summary>
        public static BeatmapData ParseBeatmapFromStreamingAssets(string relativeFilePath)
        {
            if (string.IsNullOrWhiteSpace(relativeFilePath))
            {
                Debug.LogError("[BeatmapParser] Path file .osu tidak boleh kosong.");
                return new BeatmapData();
            }

            string normalizedPath = relativeFilePath.TrimStart('/', '\\').Replace('\\', '/');
            string fullPath = Path.Combine(Application.streamingAssetsPath, normalizedPath);

            if (!File.Exists(fullPath))
            {
                Debug.LogError($"[BeatmapParser] File beatmap tidak ditemukan di: {fullPath}");
                return new BeatmapData();
            }

            string[] lines = File.ReadAllLines(fullPath);
            BeatmapData beatmap = ParseBeatmapLines(lines);

            beatmap.beatmapRelativePath = normalizedPath;
            string folder = Path.GetDirectoryName(normalizedPath);
            beatmap.songFolderRelativePath = string.IsNullOrEmpty(folder) ? string.Empty : folder.Replace('\\', '/');

            if (!string.IsNullOrWhiteSpace(beatmap.audioFilename))
            {
                beatmap.audioRelativePath = ResolveRelativeAssetPath(beatmap.songFolderRelativePath, beatmap.audioFilename);
            }

            if (!string.IsNullOrWhiteSpace(beatmap.backgroundFilename))
            {
                beatmap.backgroundRelativePath = ResolveRelativeAssetPath(beatmap.songFolderRelativePath, beatmap.backgroundFilename);
            }

            return beatmap;
        }

        /// <summary>
        /// Membaca header beatmap (.osu) dari StreamingAssets secara cepat tanpa mem-parse HitObjects untuk daftar Song Select.
        /// </summary>
        public static BeatmapData ParseBeatmapHeaderFromStreamingAssets(string relativeFilePath)
        {
            if (string.IsNullOrWhiteSpace(relativeFilePath))
            {
                return new BeatmapData();
            }

            string normalizedPath = relativeFilePath.TrimStart('/', '\\').Replace('\\', '/');
            string fullPath = Path.Combine(Application.streamingAssetsPath, normalizedPath);
            if (!File.Exists(fullPath))
            {
                return new BeatmapData();
            }

            BeatmapData beatmap = new BeatmapData
            {
                sliderMultiplier = DefaultSliderMultiplier,
                sliderTickRate = DefaultSliderTickRate,
                beatmapRelativePath = normalizedPath
            };

            string folder = Path.GetDirectoryName(normalizedPath);
            beatmap.songFolderRelativePath = string.IsNullOrEmpty(folder) ? string.Empty : folder.Replace('\\', '/');

            string currentSection = string.Empty;
            foreach (string rawLine in File.ReadLines(fullPath))
            {
                string line = rawLine.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith("//", StringComparison.Ordinal))
                {
                    continue;
                }

                if (line.StartsWith("[", StringComparison.Ordinal) && line.EndsWith("]", StringComparison.Ordinal))
                {
                    currentSection = line;
                    if (string.Equals(currentSection, "[TimingPoints]", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(currentSection, "[HitObjects]", StringComparison.OrdinalIgnoreCase))
                    {
                        break;
                    }

                    continue;
                }

                if (string.Equals(currentSection, "[General]", StringComparison.OrdinalIgnoreCase))
                {
                    ParseGeneralLine(line, beatmap);
                }
                else if (string.Equals(currentSection, "[Metadata]", StringComparison.OrdinalIgnoreCase))
                {
                    ParseMetadataLine(line, beatmap);
                }
                else if (string.Equals(currentSection, "[Difficulty]", StringComparison.OrdinalIgnoreCase))
                {
                    ParseDifficultyLine(line, beatmap);
                }
                else if (string.Equals(currentSection, "[Events]", StringComparison.OrdinalIgnoreCase))
                {
                    ParseEventLine(line, beatmap);
                }
            }

            if (!string.IsNullOrWhiteSpace(beatmap.audioFilename))
            {
                beatmap.audioRelativePath = ResolveRelativeAssetPath(beatmap.songFolderRelativePath, beatmap.audioFilename);
            }

            if (!string.IsNullOrWhiteSpace(beatmap.backgroundFilename))
            {
                beatmap.backgroundRelativePath = ResolveRelativeAssetPath(beatmap.songFolderRelativePath, beatmap.backgroundFilename);
            }

            return beatmap;
        }

        private static string ResolveRelativeAssetPath(string folderRelativePath, string filename)
        {
            string cleanFile = filename.Trim().Trim('"').TrimStart('/', '\\').Replace('\\', '/');
            return string.IsNullOrEmpty(folderRelativePath)
                ? cleanFile
                : $"{folderRelativePath}/{cleanFile}";
        }

        /// <summary>
        /// Mem-parse isi teks file .osu secara langsung dan mengembalikan daftar NoteData.
        /// </summary>
        public static List<NoteData> ParseFromText(string osuContent)
        {
            return ParseBeatmapFromText(osuContent).notes;
        }

        /// <summary>
        /// Mem-parse isi teks file .osu secara langsung dan mengembalikan BeatmapData lengkap.
        /// </summary>
        public static BeatmapData ParseBeatmapFromText(string osuContent)
        {
            if (string.IsNullOrEmpty(osuContent))
            {
                return new BeatmapData();
            }

            string[] lines = osuContent.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
            return ParseBeatmapLines(lines);
        }

        /// <summary>
        /// Wrapper kompatibilitas menuju SliderEventGenerator.Generate(...).
        /// </summary>
        public static List<SliderEventData> GenerateSliderEvents(
            float startTimeMs,
            int slides,
            float singleSlideDurationMs,
            float pixelLength,
            float beatLengthMs,
            float sliderMultiplier,
            float svMultiplier,
            float sliderTickRate,
            List<HitSoundType> edgeSounds = null,
            HitSoundType defaultHitSound = HitSoundType.Normal)
        {
            return SliderEventGenerator.Generate(
                startTimeMs,
                slides,
                singleSlideDurationMs,
                pixelLength,
                beatLengthMs,
                sliderMultiplier,
                svMultiplier,
                sliderTickRate,
                edgeSounds,
                defaultHitSound);
        }

        /// <summary>
        /// Mem-parse section [General], [Metadata], [Difficulty], [Events], [TimingPoints], [Colours], dan [HitObjects].
        /// </summary>
        private static BeatmapData ParseBeatmapLines(string[] lines)
        {
            BeatmapData beatmap = new BeatmapData
            {
                sliderMultiplier = DefaultSliderMultiplier,
                sliderTickRate = DefaultSliderTickRate
            };

            List<TimingPointData> timingPoints = new List<TimingPointData>();
            List<string> hitObjectLines = new List<string>();
            string currentSection = string.Empty;

            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith("//", StringComparison.Ordinal))
                {
                    continue;
                }

                if (line.StartsWith("[", StringComparison.Ordinal) && line.EndsWith("]", StringComparison.Ordinal))
                {
                    currentSection = line;
                    continue;
                }

                if (string.Equals(currentSection, "[General]", StringComparison.OrdinalIgnoreCase))
                {
                    ParseGeneralLine(line, beatmap);
                }
                else if (string.Equals(currentSection, "[Metadata]", StringComparison.OrdinalIgnoreCase))
                {
                    ParseMetadataLine(line, beatmap);
                }
                else if (string.Equals(currentSection, "[Difficulty]", StringComparison.OrdinalIgnoreCase))
                {
                    ParseDifficultyLine(line, beatmap);
                }
                else if (string.Equals(currentSection, "[Events]", StringComparison.OrdinalIgnoreCase))
                {
                    ParseEventLine(line, beatmap);
                }
                else if (string.Equals(currentSection, "[TimingPoints]", StringComparison.OrdinalIgnoreCase))
                {
                    if (TryParseTimingPointLine(line, out TimingPointData timingPoint))
                    {
                        timingPoints.Add(timingPoint);
                    }
                }
                else if (string.Equals(currentSection, "[Colours]", StringComparison.OrdinalIgnoreCase))
                {
                    ParseColourLine(line, beatmap);
                }
                else if (string.Equals(currentSection, "[HitObjects]", StringComparison.OrdinalIgnoreCase))
                {
                    hitObjectLines.Add(line);
                }
            }

            EnsureDefaultComboColors(beatmap);
            timingPoints.Sort((a, b) => a.timeMs.CompareTo(b.timeMs));

            List<ParsedNoteEntry> parsedEntries = new List<ParsedNoteEntry>(hitObjectLines.Count);
            foreach (string hitLine in hitObjectLines)
            {
                if (TryParseHitObjectLine(hitLine, timingPoints, beatmap.sliderMultiplier, beatmap.sliderTickRate, out NoteData note, out int colorSkip))
                {
                    parsedEntries.Add(new ParsedNoteEntry { note = note, colorSkip = colorSkip });
                }
            }

            parsedEntries.Sort((a, b) => a.note.timeMs.CompareTo(b.note.timeMs));

            List<NoteData> notes = new List<NoteData>(parsedEntries.Count);
            int colorCount = beatmap.comboColors.Count;
            int currentColorIndex = 0;
            int currentComboNumber = 1;
            bool previousWasSpinner = false;

            for (int i = 0; i < parsedEntries.Count; i++)
            {
                ParsedNoteEntry entry = parsedEntries[i];
                if (i == 0)
                {
                    currentColorIndex = 0;
                    currentComboNumber = 1;
                }
                else if (entry.note.isNewCombo || previousWasSpinner)
                {
                    currentColorIndex = (currentColorIndex + 1 + entry.colorSkip) % colorCount;
                    currentComboNumber = 1;
                }
                else
                {
                    currentComboNumber++;
                }

                entry.note.comboColorIndex = currentColorIndex;
                entry.note.comboNumber = currentComboNumber;
                previousWasSpinner = entry.note.noteType == NoteType.Spinner;
                notes.Add(entry.note);
            }

            beatmap.notes = notes;
            beatmap.difficultyMultiplier = CalculateDifficultyMultiplier(beatmap);
            return beatmap;
        }

        /// <summary>
        /// Membaca baris event background (tipe 0) pada section [Events].
        /// </summary>
        private static void ParseEventLine(string line, BeatmapData beatmap)
        {
            if (!string.IsNullOrEmpty(beatmap.backgroundFilename))
            {
                return;
            }

            string[] parts = line.Split(',');
            if (parts.Length < 3 || !string.Equals(parts[0].Trim(), "0", StringComparison.Ordinal))
            {
                return;
            }

            string bg = parts[2].Trim().Trim('"');
            if (!string.IsNullOrEmpty(bg))
            {
                beatmap.backgroundFilename = bg;
            }
        }

        /// <summary>
        /// Membaca definisi Combo1..Combo8 (R,G,B) pada section [Colours].
        /// </summary>
        private static void ParseColourLine(string line, BeatmapData beatmap)
        {
            if (!TrySplitKeyValue(line, out string key, out string val) ||
                !key.StartsWith("Combo", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            string[] rgb = val.Split(',');
            if (rgb.Length < 3)
            {
                return;
            }

            if (int.TryParse(rgb[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int r) &&
                int.TryParse(rgb[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int g) &&
                int.TryParse(rgb[2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int b))
            {
                beatmap.comboColors.Add(new Color32(
                    (byte)Mathf.Clamp(r, 0, 255),
                    (byte)Mathf.Clamp(g, 0, 255),
                    (byte)Mathf.Clamp(b, 0, 255),
                    255));
            }
        }

        /// <summary>
        /// Menyediakan palet warna combo default jika file .osu tidak memiliki blok [Colours].
        /// </summary>
        private static void EnsureDefaultComboColors(BeatmapData beatmap)
        {
            if (beatmap.comboColors.Count > 0)
            {
                return;
            }

            beatmap.comboColors.Add(new Color32(0, 229, 255, 255));
            beatmap.comboColors.Add(new Color32(255, 92, 168, 255));
            beatmap.comboColors.Add(new Color32(255, 200, 87, 255));
            beatmap.comboColors.Add(new Color32(100, 245, 161, 255));
        }

        /// <summary>
        /// Membaca AudioFilename, AudioLeadIn, dan PreviewTime pada section [General].
        /// </summary>
        private static void ParseGeneralLine(string line, BeatmapData beatmap)
        {
            if (!TrySplitKeyValue(line, out string key, out string val))
            {
                return;
            }

            if (string.Equals(key, "AudioFilename", StringComparison.OrdinalIgnoreCase))
            {
                beatmap.audioFilename = val;
            }
            else if (string.Equals(key, "AudioLeadIn", StringComparison.OrdinalIgnoreCase) &&
                     float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out float leadIn))
            {
                beatmap.audioLeadInMs = Mathf.Max(0f, leadIn);
            }
            else if (string.Equals(key, "PreviewTime", StringComparison.OrdinalIgnoreCase) &&
                     int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int previewTime))
            {
                beatmap.previewTimeMs = previewTime;
            }
            else if (string.Equals(key, "Mode", StringComparison.OrdinalIgnoreCase) &&
                     int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int mode))
            {
                beatmap.mode = mode;
            }
        }

        /// <summary>
        /// Membaca Title, Artist, Creator, dan Version pada section [Metadata].
        /// </summary>
        private static void ParseMetadataLine(string line, BeatmapData beatmap)
        {
            if (!TrySplitKeyValue(line, out string key, out string val))
            {
                return;
            }

            if (string.Equals(key, "Title", StringComparison.OrdinalIgnoreCase))
            {
                beatmap.title = val;
            }
            else if (string.Equals(key, "Artist", StringComparison.OrdinalIgnoreCase))
            {
                beatmap.artist = val;
            }
            else if (string.Equals(key, "Creator", StringComparison.OrdinalIgnoreCase))
            {
                beatmap.creator = val;
            }
            else if (string.Equals(key, "Version", StringComparison.OrdinalIgnoreCase))
            {
                beatmap.version = val;
            }
        }

        /// <summary>
        /// Membaca parameter HPDrainRate, CircleSize, OverallDifficulty, SliderMultiplier, dan SliderTickRate pada [Difficulty].
        /// </summary>
        private static void ParseDifficultyLine(string line, BeatmapData beatmap)
        {
            if (!TrySplitKeyValue(line, out string key, out string val) ||
                !float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
            {
                return;
            }

            if (string.Equals(key, "HPDrainRate", StringComparison.OrdinalIgnoreCase))
            {
                beatmap.hpDrainRate = Mathf.Clamp(parsed, 0f, 10f);
            }
            else if (string.Equals(key, "CircleSize", StringComparison.OrdinalIgnoreCase))
            {
                beatmap.circleSize = Mathf.Clamp(parsed, 0f, 10f);
            }
            else if (string.Equals(key, "OverallDifficulty", StringComparison.OrdinalIgnoreCase))
            {
                beatmap.overallDifficulty = Mathf.Clamp(parsed, 0f, 10f);
            }
            else if (string.Equals(key, "SliderMultiplier", StringComparison.OrdinalIgnoreCase) && parsed > 0f)
            {
                beatmap.sliderMultiplier = parsed;
            }
            else if (string.Equals(key, "SliderTickRate", StringComparison.OrdinalIgnoreCase) && parsed > 0f)
            {
                beatmap.sliderTickRate = parsed;
            }
        }

        /// <summary>
        /// Memisahkan baris format "Key: Value" menjadi key dan value yang sudah di-trim.
        /// </summary>
        private static bool TrySplitKeyValue(string line, out string key, out string value)
        {
            int colonIndex = line.IndexOf(':');
            if (colonIndex <= 0)
            {
                key = string.Empty;
                value = string.Empty;
                return false;
            }

            key = line.Substring(0, colonIndex).Trim();
            value = line.Substring(colonIndex + 1).Trim();
            return true;
        }

        /// <summary>
        /// Menghitung difficulty multiplier klasik osu! (rentang 2..6) berdasarkan HP, CS, OD, dan kepadatan note.
        /// </summary>
        private static int CalculateDifficultyMultiplier(BeatmapData beatmap)
        {
            if (beatmap.notes == null || beatmap.notes.Count == 0)
            {
                return 3;
            }

            float firstTimeMs = beatmap.notes[0].timeMs;
            NoteData lastNote = beatmap.notes[beatmap.notes.Count - 1];
            float lastTimeMs = lastNote.timeMs + lastNote.TotalDurationMs;
            float drainTimeSec = Mathf.Max(1f, (lastTimeMs - firstTimeMs) / 1000f);
            float objectDensity = Mathf.Clamp((beatmap.notes.Count / drainTimeSec) * 8f, 0f, 16f);

            float raw = ((beatmap.hpDrainRate + beatmap.circleSize + beatmap.overallDifficulty + objectDensity) / 38f) * 5f;
            return Mathf.Clamp(Mathf.RoundToInt(raw), 2, 6);
        }

        /// <summary>
        /// Mem-parse satu baris pada section [TimingPoints] menjadi TimingPointData.
        /// </summary>
        private static bool TryParseTimingPointLine(string line, out TimingPointData timingPoint)
        {
            timingPoint = default;
            string[] parts = line.Split(',');
            if (parts.Length < 2)
            {
                return false;
            }

            if (!float.TryParse(parts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float timeMs) ||
                !float.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float beatLength))
            {
                return false;
            }

            bool uninherited = beatLength > 0f;
            if (parts.Length >= 7 && int.TryParse(parts[6].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int uninheritedFlag))
            {
                uninherited = uninheritedFlag == 1;
            }

            float svMultiplier = 1f;
            if (!uninherited && beatLength < 0f)
            {
                svMultiplier = Mathf.Clamp(-100f / beatLength, 0.1f, 10f);
            }

            timingPoint = new TimingPointData
            {
                timeMs = timeMs,
                beatLengthMs = beatLength,
                uninherited = uninherited,
                sliderVelocityMultiplier = svMultiplier
            };
            return true;
        }

        /// <summary>
        /// Menghitung beatLength dan slider velocity multiplier aktif untuk timestamp tertentu.
        /// </summary>
        private static void GetTimingAtTime(
            List<TimingPointData> timingPoints,
            int timeMs,
            out float beatLengthMs,
            out float svMultiplier)
        {
            beatLengthMs = DefaultBeatLengthMs;
            svMultiplier = 1f;

            if (timingPoints == null || timingPoints.Count == 0)
            {
                return;
            }

            // Cari uninherited timing point pertama sebagai fallback jika note berada sebelum timing point awal.
            for (int i = 0; i < timingPoints.Count; i++)
            {
                if (timingPoints[i].uninherited && timingPoints[i].beatLengthMs > 0f)
                {
                    beatLengthMs = timingPoints[i].beatLengthMs;
                    break;
                }
            }

            float lastUninheritedTime = float.MinValue;
            for (int i = 0; i < timingPoints.Count; i++)
            {
                TimingPointData tp = timingPoints[i];
                if (tp.timeMs > timeMs)
                {
                    break;
                }

                if (tp.uninherited && tp.beatLengthMs > 0f)
                {
                    beatLengthMs = tp.beatLengthMs;
                    svMultiplier = 1f;
                    lastUninheritedTime = tp.timeMs;
                }
                else if (!tp.uninherited && tp.timeMs >= lastUninheritedTime)
                {
                    svMultiplier = tp.sliderVelocityMultiplier;
                }
            }
        }

        /// <summary>
        /// Mem-parse satu baris [HitObjects] menjadi NoteData (circle atau slider dengan kurva, durasi, hitsound, dan event slider).
        /// </summary>
        private static bool TryParseHitObjectLine(
            string line,
            List<TimingPointData> timingPoints,
            float sliderMultiplier,
            float sliderTickRate,
            out NoteData note,
            out int colorSkip)
        {
            note = null;
            colorSkip = 0;

            string[] parts = line.Split(',');
            if (parts.Length < 4)
            {
                return false;
            }

            if (!TryParseClampedCoordinate(parts[0], SliderCurveBuilder.PlayfieldWidth, out float x) ||
                !TryParseClampedCoordinate(parts[1], SliderCurveBuilder.PlayfieldHeight, out float y) ||
                !TryParseTimeMs(parts[2], out int timeMs) ||
                !int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int rawType))
            {
                return false;
            }

            Vector2 startPosition = new Vector2(x, y);
            bool isNewCombo = (rawType & NewComboBit) != 0;
            colorSkip = (rawType >> 4) & 7;
            HitSoundType hitSound = parts.Length > 4 ? ParseHitSoundMask(parts[4]) : HitSoundType.Normal;

            if ((rawType & CircleTypeBit) != 0)
            {
                note = new NoteData(NoteType.Circle, timeMs, startPosition, startPosition)
                {
                    isNewCombo = isNewCombo,
                    hitSound = hitSound
                };
                return true;
            }

            if ((rawType & SliderTypeBit) != 0)
            {
                string curveData = parts.Length > 5 ? parts[5] : string.Empty;
                int slides = 1;
                if (parts.Length > 6 && int.TryParse(parts[6].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedSlides))
                {
                    slides = Mathf.Max(1, parsedSlides);
                }

                float pixelLength = 0f;
                if (parts.Length > 7 && float.TryParse(parts[7].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float parsedLength))
                {
                    pixelLength = Mathf.Max(0f, parsedLength);
                }

                List<HitSoundType> edgeSounds = parts.Length > 8 ? ParseEdgeSounds(parts[8]) : null;
                List<Vector2> curvePoints = SliderCurveBuilder.BuildSliderCurvePoints(curveData, startPosition, pixelLength);
                Vector2 endPosition = curvePoints.Count > 0 ? curvePoints[curvePoints.Count - 1] : startPosition;

                GetTimingAtTime(timingPoints, timeMs, out float beatLengthMs, out float svMultiplier);
                float singleSlideDurationMs = pixelLength > 0f
                    ? (pixelLength / (sliderMultiplier * 100f * svMultiplier)) * beatLengthMs
                    : beatLengthMs;

                List<SliderEventData> sliderEvents = SliderEventGenerator.Generate(
                    timeMs,
                    slides,
                    singleSlideDurationMs,
                    pixelLength,
                    beatLengthMs,
                    sliderMultiplier,
                    svMultiplier,
                    sliderTickRate,
                    edgeSounds,
                    hitSound);

                note = new NoteData(
                    NoteType.Slider,
                    timeMs,
                    startPosition,
                    endPosition,
                    curvePoints,
                    slides,
                    singleSlideDurationMs,
                    pixelLength,
                    sliderEvents)
                {
                    isNewCombo = isNewCombo,
                    hitSound = hitSound,
                    edgeSounds = edgeSounds
                };
                return true;
            }

            if ((rawType & SpinnerTypeBit) != 0)
            {
                int endTimeMs = timeMs + 1000;
                if (parts.Length > 5 && TryParseTimeMs(parts[5], out int parsedEndTime))
                {
                    endTimeMs = Mathf.Max(timeMs + 100, parsedEndTime);
                }

                Vector2 center = new Vector2(SliderCurveBuilder.PlayfieldWidth * 0.5f, SliderCurveBuilder.PlayfieldHeight * 0.5f);
                note = new NoteData(NoteType.Spinner, timeMs, center, center)
                {
                    endTimeMs = endTimeMs,
                    isNewCombo = isNewCombo,
                    hitSound = hitSound
                };
                return true;
            }

            return false;
        }

        private static HitSoundType ParseHitSoundMask(string value)
        {
            if (int.TryParse(value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int mask))
            {
                HitSoundType parsed = (HitSoundType)(mask & 15);
                return parsed == HitSoundType.None ? HitSoundType.Normal : parsed;
            }

            return HitSoundType.Normal;
        }

        private static List<HitSoundType> ParseEdgeSounds(string rawEdgeSounds)
        {
            if (string.IsNullOrWhiteSpace(rawEdgeSounds))
            {
                return null;
            }

            string[] tokens = rawEdgeSounds.Split('|');
            List<HitSoundType> results = new List<HitSoundType>(tokens.Length);
            for (int i = 0; i < tokens.Length; i++)
            {
                results.Add(ParseHitSoundMask(tokens[i]));
            }

            return results;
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
