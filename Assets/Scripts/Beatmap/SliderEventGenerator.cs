using System.Collections.Generic;
using UnityEngine;

namespace OsuLowBudget.Gameplay
{
    /// <summary>
    /// Menghasilkan urutan event checkpoint slider (Head, Tick, Repeat, Tail) ala SliderEventGenerator di osu!.
    /// </summary>
    public static class SliderEventGenerator
    {
        private const float TailLeniencyMs = 36f;

        /// <summary>
        /// Membangun daftar SliderEventData berdasarkan waktu mulai, jumlah span, panjang piksel, BPM/tick rate, dan edge hitsound.
        /// </summary>
        public static List<SliderEventData> Generate(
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
            int safeSlides = Mathf.Max(1, slides);
            float safeSlideDurationMs = Mathf.Max(1f, singleSlideDurationMs);
            float totalDurationMs = safeSlideDurationMs * safeSlides;

            HitSoundType safeDefault = defaultHitSound == HitSoundType.None ? HitSoundType.Normal : defaultHitSound;
            HitSoundType headSound = GetEdgeHitSound(edgeSounds, 0, safeDefault);

            List<SliderEventData> events = new List<SliderEventData>
            {
                new SliderEventData
                {
                    eventType = SliderEventType.Head,
                    timeMs = startTimeMs,
                    pathProgress = 0f,
                    spanIndex = 0,
                    hitSound = headSound
                }
            };

            float pxPerBeat = Mathf.Max(0f, sliderMultiplier * 100f * svMultiplier);
            float velocityPxPerMs = beatLengthMs > 0f ? pxPerBeat / beatLengthMs : 0f;
            float tickDistance = (sliderTickRate > 0f && pxPerBeat > 0f) ? (pxPerBeat / sliderTickRate) : 0f;
            float minDistanceFromEnd = velocityPxPerMs * 10f;

            List<float> tickDistances = null;
            if (tickDistance > 0.001f && pixelLength > tickDistance + minDistanceFromEnd)
            {
                tickDistances = new List<float>();
                for (float d = tickDistance; d < pixelLength - minDistanceFromEnd; d += tickDistance)
                {
                    tickDistances.Add(d);
                }
            }

            for (int span = 0; span < safeSlides; span++)
            {
                bool reversed = (span % 2) == 1;
                float spanStartMs = startTimeMs + span * safeSlideDurationMs;

                if (tickDistances != null && tickDistances.Count > 0)
                {
                    if (!reversed)
                    {
                        for (int i = 0; i < tickDistances.Count; i++)
                        {
                            float progress = Mathf.Clamp01(tickDistances[i] / pixelLength);
                            events.Add(new SliderEventData
                            {
                                eventType = SliderEventType.Tick,
                                timeMs = spanStartMs + progress * safeSlideDurationMs,
                                pathProgress = progress,
                                spanIndex = span,
                                hitSound = HitSoundType.Normal
                            });
                        }
                    }
                    else
                    {
                        for (int i = tickDistances.Count - 1; i >= 0; i--)
                        {
                            float progress = Mathf.Clamp01(tickDistances[i] / pixelLength);
                            events.Add(new SliderEventData
                            {
                                eventType = SliderEventType.Tick,
                                timeMs = spanStartMs + (1f - progress) * safeSlideDurationMs,
                                pathProgress = progress,
                                spanIndex = span,
                                hitSound = HitSoundType.Normal
                            });
                        }
                    }
                }

                if (span < safeSlides - 1)
                {
                    events.Add(new SliderEventData
                    {
                        eventType = SliderEventType.Repeat,
                        timeMs = spanStartMs + safeSlideDurationMs,
                        pathProgress = reversed ? 0f : 1f,
                        spanIndex = span,
                        hitSound = GetEdgeHitSound(edgeSounds, span + 1, safeDefault)
                    });
                }
            }

            float tailTimeMs = Mathf.Max(startTimeMs + totalDurationMs * 0.5f, startTimeMs + totalDurationMs - TailLeniencyMs);
            events.Add(new SliderEventData
            {
                eventType = SliderEventType.Tail,
                timeMs = tailTimeMs,
                pathProgress = (safeSlides % 2) == 1 ? 1f : 0f,
                spanIndex = safeSlides - 1,
                hitSound = GetEdgeHitSound(edgeSounds, safeSlides, safeDefault)
            });

            return events;
        }

        private static HitSoundType GetEdgeHitSound(List<HitSoundType> edgeSounds, int edgeIndex, HitSoundType fallback)
        {
            if (edgeSounds != null && edgeIndex >= 0 && edgeIndex < edgeSounds.Count)
            {
                HitSoundType edge = edgeSounds[edgeIndex];
                return edge == HitSoundType.None ? HitSoundType.Normal : edge;
            }

            return fallback;
        }
    }
}
