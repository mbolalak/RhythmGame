using System.Collections.Generic;
using UnityEngine;

namespace OsuLowBudget.Gameplay
{
    /// <summary>
    /// Menampilkan garis titik-titik Follow Points progresif di antara dua note berurutan dalam satu combo.
    /// </summary>
    public class FollowPointLine : MonoBehaviour
    {
        private struct DotEntry
        {
            public Transform transform;
            public SpriteRenderer renderer;
            public float fadeInTimeMs;
            public float fadeOutTimeMs;
        }

        private const float EndPaddingWorld = 0.55f;
        private const float DotSpacingWorld = 0.55f;
        private const float DotBaseScale = 0.11f;
        private const float DotMaxAlpha = 0.72f;
        private const float FadeInDurationMs = 160f;
        private const float FadeOutDurationMs = 140f;

        private readonly List<DotEntry> dots = new List<DotEntry>();
        private AudioManager audioManager;
        private float endTimeMs;
        private bool isInitialized;

        /// <summary>
        /// Membangun titik-titik Follow Point di antara startWorld dan endWorld beserta jadwal fade-in/out.
        /// </summary>
        public void Initialize(
            Vector3 startWorld,
            Vector3 endWorld,
            float startTimeMs,
            float targetEndTimeMs,
            float approachTimeMs,
            Sprite dotSprite,
            AudioManager am,
            int sortingOrder)
        {
            audioManager = am;
            endTimeMs = targetEndTimeMs;

            if (dotSprite == null)
            {
                Destroy(gameObject);
                return;
            }

            Vector3 delta = endWorld - startWorld;
            delta.z = 0f;
            float distance = delta.magnitude;
            if (distance < 0.85f)
            {
                Destroy(gameObject);
                return;
            }

            Vector3 dir = delta / distance;
            float usableLength = distance - EndPaddingWorld * 2f;
            if (usableLength <= 0.1f)
            {
                Destroy(gameObject);
                return;
            }

            Vector3 paddedStart = startWorld + dir * EndPaddingWorld;
            Vector3 paddedEnd = endWorld - dir * EndPaddingWorld;
            int dotCount = Mathf.Clamp(Mathf.RoundToInt(usableLength / DotSpacingWorld), 1, 16);

            float leadStartMs = Mathf.Min(startTimeMs - approachTimeMs * 0.65f, targetEndTimeMs - approachTimeMs);
            float leadEndMs = targetEndTimeMs - approachTimeMs * 0.25f;

            for (int i = 0; i < dotCount; i++)
            {
                float fraction = (i + 1f) / (dotCount + 1f);
                Vector3 pos = Vector3.Lerp(paddedStart, paddedEnd, fraction);
                pos.z = 0f;

                GameObject dotObj = new GameObject($"FollowDot_{i}", typeof(SpriteRenderer));
                dotObj.transform.SetParent(transform, false);
                dotObj.transform.position = pos;
                dotObj.transform.localScale = Vector3.one * (DotBaseScale * 0.7f);

                SpriteRenderer sr = dotObj.GetComponent<SpriteRenderer>();
                sr.sprite = dotSprite;
                sr.color = new Color(1f, 1f, 1f, 0f);
                sr.sortingOrder = sortingOrder;

                dots.Add(new DotEntry
                {
                    transform = dotObj.transform,
                    renderer = sr,
                    fadeInTimeMs = Mathf.Lerp(leadStartMs, leadEndMs, fraction),
                    fadeOutTimeMs = Mathf.Lerp(startTimeMs, targetEndTimeMs, fraction)
                });
            }

            isInitialized = true;
        }

        /// <summary>
        /// Mengatur transparansi dan skala tiap titik sesuai waktu BGM saat ini.
        /// </summary>
        private void Update()
        {
            if (!isInitialized)
            {
                return;
            }

            float currentTimeMs = audioManager != null ? audioManager.BgmTimeMs : Time.time * 1000f;
            if (currentTimeMs > endTimeMs + FadeOutDurationMs + 20f)
            {
                Destroy(gameObject);
                return;
            }

            for (int i = 0; i < dots.Count; i++)
            {
                DotEntry dot = dots[i];
                if (dot.renderer == null)
                {
                    continue;
                }

                float inAlpha = Mathf.Clamp01((currentTimeMs - dot.fadeInTimeMs) / FadeInDurationMs);
                float outAlpha = 1f - Mathf.Clamp01((currentTimeMs - dot.fadeOutTimeMs) / FadeOutDurationMs);
                float alpha = Mathf.Min(inAlpha, outAlpha) * DotMaxAlpha;

                dot.renderer.color = new Color(1f, 1f, 1f, alpha);
                dot.transform.localScale = Vector3.one * (DotBaseScale * Mathf.Lerp(0.7f, 1f, inAlpha));
            }
        }
    }
}
