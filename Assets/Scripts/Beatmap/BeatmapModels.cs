using System;
using System.Collections.Generic;
using UnityEngine;

namespace OsuLowBudget.Gameplay
{
    public enum NoteType
    {
        Circle = 1,
        Slider = 2,
        Spinner = 8
    }

    [Flags]
    public enum HitSoundType
    {
        None = 0,
        Normal = 1,
        Whistle = 2,
        Finish = 4,
        Clap = 8
    }

    public enum SliderEventType
    {
        Head,
        Tick,
        Repeat,
        Tail
    }

    /// <summary>
    /// Menyimpan satu event scoring pada sepanjang slider (Head, Tick, Repeat, atau Tail).
    /// </summary>
    [Serializable]
    public struct SliderEventData
    {
        public SliderEventType eventType;
        public float timeMs;
        public float pathProgress;
        public int spanIndex;
        public HitSoundType hitSound;
    }

    /// <summary>
    /// Menyimpan data timing point (uninherited BPM atau inherited slider velocity) dari blok [TimingPoints].
    /// </summary>
    [Serializable]
    public struct TimingPointData
    {
        public float timeMs;
        public float beatLengthMs;
        public bool uninherited;
        public float sliderVelocityMultiplier;
    }

    /// <summary>
    /// Menyimpan data satu hit object hasil parsing file .osu beserta jalur kurva dan durasi slider.
    /// </summary>
    [Serializable]
    public class NoteData
    {
        public NoteType noteType;
        public int timeMs;
        public int endTimeMs;
        public Vector2 startPosition;
        public Vector2 endPosition;
        public List<Vector2> curvePoints;
        public int slides;
        public float singleSlideDurationMs;
        public float pixelLength;
        public List<SliderEventData> sliderEvents;
        public bool isNewCombo;
        public int comboColorIndex;
        public int comboNumber = 1;
        public HitSoundType hitSound = HitSoundType.Normal;
        public List<HitSoundType> edgeSounds;

        public float TotalDurationMs => noteType == NoteType.Spinner
            ? Mathf.Max(0f, endTimeMs - timeMs)
            : singleSlideDurationMs * Mathf.Max(1, slides);

        /// <summary>
        /// Inisialisasi data note dasar (kompatibel dengan circle maupun slider sederhana).
        /// </summary>
        public NoteData(NoteType noteType, int timeMs, Vector2 startPosition, Vector2 endPosition)
            : this(noteType, timeMs, startPosition, endPosition, null, 1, 0f, 0f, null)
        {
        }

        /// <summary>
        /// Inisialisasi data note lengkap dengan titik kurva, jumlah repeat (slides), dan durasi per slide.
        /// </summary>
        public NoteData(
            NoteType noteType,
            int timeMs,
            Vector2 startPosition,
            Vector2 endPosition,
            List<Vector2> curvePoints,
            int slides,
            float singleSlideDurationMs)
            : this(noteType, timeMs, startPosition, endPosition, curvePoints, slides, singleSlideDurationMs, 0f, null)
        {
        }

        /// <summary>
        /// Inisialisasi data note lengkap termasuk pixelLength dan daftar SliderEventData hasil generasi.
        /// </summary>
        public NoteData(
            NoteType noteType,
            int timeMs,
            Vector2 startPosition,
            Vector2 endPosition,
            List<Vector2> curvePoints,
            int slides,
            float singleSlideDurationMs,
            float pixelLength,
            List<SliderEventData> sliderEvents)
        {
            this.noteType = noteType;
            this.timeMs = timeMs;
            this.startPosition = startPosition;
            this.endPosition = endPosition;
            this.curvePoints = curvePoints ?? new List<Vector2> { startPosition, endPosition };
            this.slides = Mathf.Max(1, slides);
            this.singleSlideDurationMs = Mathf.Max(0f, singleSlideDurationMs);
            this.pixelLength = Mathf.Max(0f, pixelLength);
            this.sliderEvents = sliderEvents ?? new List<SliderEventData>();
        }
    }

    /// <summary>
    /// Menyimpan metadata lagu, kesulitan beatmap, path audio relatif, dan daftar hit object hasil parsing .osu.
    /// </summary>
    [Serializable]
    public class BeatmapData
    {
        public string beatmapRelativePath;
        public string songFolderRelativePath;
        public string audioFilename;
        public string audioRelativePath;
        public float audioLeadInMs;
        public int previewTimeMs;
        public int mode;
        public string title;
        public string artist;
        public string creator;
        public string version;

        public string backgroundFilename;
        public string backgroundRelativePath;
        public List<Color> comboColors = new List<Color>();

        public List<NoteData> notes = new List<NoteData>();
        public float hpDrainRate = 5f;
        public float circleSize = 4f;
        public float overallDifficulty = 5f;
        public float sliderMultiplier = 1.4f;
        public float sliderTickRate = 1f;
        public int difficultyMultiplier = 3;
    }
}
