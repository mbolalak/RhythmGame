using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace OsuLowBudget.Gameplay
{
    /// <summary>
    /// Membangun polyline kurva slider (Linear, Bezier, Catmull, Perfect) dalam koordinat playfield osu!.
    /// </summary>
    public static class SliderCurveBuilder
    {
        public const float PlayfieldWidth = 512f;
        public const float PlayfieldHeight = 384f;
        private const int CurveSamplesPerSegment = 24;
        private const int MaxPerfectCircleSamples = 256;

        /// <summary>
        /// Membangun daftar titik kurva slider dan memangkas panjangnya tepat ke pixelLength.
        /// </summary>
        public static List<Vector2> BuildSliderCurvePoints(string curveData, Vector2 startPosition, float pixelLength)
        {
            if (string.IsNullOrWhiteSpace(curveData))
            {
                return new List<Vector2> { startPosition, startPosition };
            }

            string[] tokens = curveData.Split('|');
            char curveType = tokens[0].Trim().Length > 0 ? char.ToUpperInvariant(tokens[0].Trim()[0]) : 'L';

            List<Vector2> controlPoints = new List<Vector2> { startPosition };
            for (int i = 1; i < tokens.Length; i++)
            {
                string[] coords = tokens[i].Split(':');
                if (coords.Length >= 2 &&
                    TryParseUnclampedCoordinate(coords[0], out float px) &&
                    TryParseUnclampedCoordinate(coords[1], out float py))
                {
                    controlPoints.Add(new Vector2(px, py));
                }
            }

            if (controlPoints.Count < 2)
            {
                return new List<Vector2> { startPosition, startPosition };
            }

            List<Vector2> rawCurve;
            switch (curveType)
            {
                case 'B':
                    rawCurve = EvaluatePiecewiseBezier(controlPoints);
                    break;
                case 'P':
                    rawCurve = EvaluatePerfectCircle(controlPoints);
                    break;
                case 'C':
                    rawCurve = EvaluateCatmull(controlPoints);
                    break;
                default:
                    rawCurve = new List<Vector2>(controlPoints);
                    break;
            }

            if (pixelLength > 0f)
            {
                rawCurve = TrimPolylineToLength(rawCurve, pixelLength);
            }

            for (int i = 0; i < rawCurve.Count; i++)
            {
                rawCurve[i] = new Vector2(
                    Mathf.Clamp(rawCurve[i].x, 0f, PlayfieldWidth),
                    Mathf.Clamp(rawCurve[i].y, 0f, PlayfieldHeight));
            }

            return rawCurve;
        }

        /// <summary>
        /// Mengevaluasi kurva Bezier bertingkat dengan pemecahan segmen di titik kontrol kembar (red anchor).
        /// </summary>
        private static List<Vector2> EvaluatePiecewiseBezier(List<Vector2> controlPoints)
        {
            List<Vector2> result = new List<Vector2>();
            List<Vector2> segment = new List<Vector2>();

            for (int i = 0; i < controlPoints.Count; i++)
            {
                Vector2 point = controlPoints[i];
                bool isRepeatedAnchor = segment.Count > 0 && Vector2.SqrMagnitude(point - segment[segment.Count - 1]) < 0.0001f;

                if (isRepeatedAnchor)
                {
                    AppendBezierSegment(result, segment);
                    segment.Clear();
                }

                segment.Add(point);
            }

            if (segment.Count > 0)
            {
                AppendBezierSegment(result, segment);
            }

            return result.Count >= 2 ? result : new List<Vector2>(controlPoints);
        }

        /// <summary>
        /// Mengambil sampel titik-titik pada satu segmen kurva Bezier memakai algoritma De Casteljau.
        /// </summary>
        private static void AppendBezierSegment(List<Vector2> output, List<Vector2> segment)
        {
            if (segment.Count == 0)
            {
                return;
            }

            if (segment.Count == 1)
            {
                AddUniquePoint(output, segment[0]);
                return;
            }

            if (segment.Count == 2)
            {
                AddUniquePoint(output, segment[0]);
                AddUniquePoint(output, segment[1]);
                return;
            }

            int steps = Mathf.Max(CurveSamplesPerSegment, segment.Count * 8);
            Vector2[] buffer = new Vector2[segment.Count];

            for (int step = 0; step <= steps; step++)
            {
                float t = (float)step / steps;
                for (int i = 0; i < segment.Count; i++)
                {
                    buffer[i] = segment[i];
                }

                for (int level = segment.Count - 1; level > 0; level--)
                {
                    for (int i = 0; i < level; i++)
                    {
                        buffer[i] = Vector2.Lerp(buffer[i], buffer[i + 1], t);
                    }
                }

                AddUniquePoint(output, buffer[0]);
            }
        }

        /// <summary>
        /// Mengevaluasi kurva busur lingkaran sempurna dari 3 titik kontrol (fallback ke Bezier jika segaris).
        /// </summary>
        private static List<Vector2> EvaluatePerfectCircle(List<Vector2> controlPoints)
        {
            if (controlPoints.Count != 3)
            {
                return EvaluatePiecewiseBezier(controlPoints);
            }

            Vector2 a = controlPoints[0];
            Vector2 b = controlPoints[1];
            Vector2 c = controlPoints[2];

            float d = 2f * (a.x * (b.y - c.y) + b.x * (c.y - a.y) + c.x * (a.y - b.y));
            if (Mathf.Abs(d) < 0.001f)
            {
                return new List<Vector2>(controlPoints);
            }

            float aSq = a.sqrMagnitude;
            float bSq = b.sqrMagnitude;
            float cSq = c.sqrMagnitude;

            Vector2 center = new Vector2(
                (aSq * (b.y - c.y) + bSq * (c.y - a.y) + cSq * (a.y - b.y)) / d,
                (aSq * (c.x - b.x) + bSq * (a.x - c.x) + cSq * (b.x - a.x)) / d);

            float radius = Vector2.Distance(center, a);
            float startAngle = Mathf.Atan2(a.y - center.y, a.x - center.x);
            float midAngle = Mathf.Atan2(b.y - center.y, b.x - center.x);
            float endAngle = Mathf.Atan2(c.y - center.y, c.x - center.x);

            float totalSweep = NormalizeAngleDiff(startAngle, endAngle);
            float midSweep = NormalizeAngleDiff(startAngle, midAngle);
            if (midSweep > totalSweep)
            {
                totalSweep -= 2f * Mathf.PI;
            }

            int samples = Mathf.Clamp(
                Mathf.Max(CurveSamplesPerSegment, Mathf.CeilToInt(Mathf.Abs(totalSweep) * radius / 6f)),
                CurveSamplesPerSegment,
                MaxPerfectCircleSamples);

            List<Vector2> points = new List<Vector2>(samples + 1);
            for (int i = 0; i <= samples; i++)
            {
                float angle = startAngle + totalSweep * ((float)i / samples);
                points.Add(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
            }

            return points;
        }

        /// <summary>
        /// Mengevaluasi kurva Catmull-Rom untuk slider tipe C.
        /// </summary>
        private static List<Vector2> EvaluateCatmull(List<Vector2> controlPoints)
        {
            if (controlPoints.Count < 3)
            {
                return new List<Vector2>(controlPoints);
            }

            List<Vector2> result = new List<Vector2>();
            for (int i = 0; i < controlPoints.Count - 1; i++)
            {
                Vector2 p0 = i > 0 ? controlPoints[i - 1] : controlPoints[i];
                Vector2 p1 = controlPoints[i];
                Vector2 p2 = controlPoints[i + 1];
                Vector2 p3 = i + 2 < controlPoints.Count ? controlPoints[i + 2] : controlPoints[i + 1];

                for (int step = 0; step <= 12; step++)
                {
                    float t = step / 12f;
                    Vector2 point = 0.5f * (
                        (2f * p1) +
                        (-p0 + p2) * t +
                        (2f * p0 - 5f * p1 + 4f * p2 - p3) * (t * t) +
                        (-p0 + 3f * p1 - 3f * p2 + p3) * (t * t * t));
                    AddUniquePoint(result, point);
                }
            }

            return result;
        }

        /// <summary>
        /// Memangkas atau memperpanjang polyline tepat sepanjang targetLength dalam koordinat osu!.
        /// </summary>
        private static List<Vector2> TrimPolylineToLength(List<Vector2> points, float targetLength)
        {
            if (points.Count < 2)
            {
                return points;
            }

            List<Vector2> trimmed = new List<Vector2> { points[0] };
            float accumulated = 0f;

            for (int i = 1; i < points.Count; i++)
            {
                Vector2 prev = points[i - 1];
                Vector2 curr = points[i];
                float segLen = Vector2.Distance(prev, curr);
                if (segLen < 0.0001f)
                {
                    continue;
                }

                if (accumulated + segLen >= targetLength)
                {
                    float remain = targetLength - accumulated;
                    Vector2 endPoint = Vector2.Lerp(prev, curr, remain / segLen);
                    AddUniquePoint(trimmed, endPoint);
                    return trimmed;
                }

                accumulated += segLen;
                AddUniquePoint(trimmed, curr);
            }

            if (accumulated < targetLength && trimmed.Count >= 2)
            {
                Vector2 last = trimmed[trimmed.Count - 1];
                Vector2 dir = (last - trimmed[trimmed.Count - 2]).normalized;
                if (dir.sqrMagnitude > 0.0001f)
                {
                    trimmed[trimmed.Count - 1] = last + dir * (targetLength - accumulated);
                }
            }

            return trimmed;
        }

        /// <summary>
        /// Menambahkan titik ke daftar jika jaraknya cukup berbeda dari titik terakhir.
        /// </summary>
        private static void AddUniquePoint(List<Vector2> list, Vector2 point)
        {
            if (list.Count == 0 || Vector2.SqrMagnitude(list[list.Count - 1] - point) > 0.0001f)
            {
                list.Add(point);
            }
        }

        /// <summary>
        /// Menormalisasi selisih sudut radian ke rentang [0, 2*PI).
        /// </summary>
        private static float NormalizeAngleDiff(float from, float to)
        {
            float diff = (to - from) % (2f * Mathf.PI);
            if (diff < 0f)
            {
                diff += 2f * Mathf.PI;
            }

            return diff;
        }

        /// <summary>
        /// Mengonversi string koordinat menjadi float tanpa clamping untuk perhitungan kurva kontrol.
        /// </summary>
        private static bool TryParseUnclampedCoordinate(string value, out float result)
        {
            return float.TryParse(value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out result);
        }
    }
}
