using System.Globalization;
using System.Text;
using AMI.Recording;
using UnityEngine;

namespace AMI.Analysis
{
    /// <summary>Statistics derived from the shots of one session.</summary>
    public sealed class SessionAnalysis
    {
        public bool HasShots { get; set; }
        public int ShotCount { get; set; }
        public int Hits { get; set; }
        public int Misses { get; set; }
        public int TotalScore { get; set; }
        public float AverageScore { get; set; }
        public float HitRatePercent { get; set; }
        public int BestPoints { get; set; }
        public int WorstPoints { get; set; }
        public float FirstShotSeconds { get; set; }
        public float LastShotSeconds { get; set; }
        public float AverageIntervalSeconds { get; set; }
        public float AverageDistanceFromCenter { get; set; }
        public Vector2 GroupCenter { get; set; }
        public float GroupSpread { get; set; }

        /// <summary>Plain-text summary (culture-independent numbers). Reused by the report in Step 10.</summary>
        public string ToText()
        {
            if (!HasShots) return "No shots were fired in this session.";

            CultureInfo c = CultureInfo.InvariantCulture;
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Format(c, "Shots: {0}  (hits {1}, misses {2}, hit rate {3:F0} %)",
                ShotCount, Hits, Misses, HitRatePercent));
            sb.AppendLine(string.Format(c, "Total score: {0}   Average: {1:F2}   Best: {2}   Worst: {3}",
                TotalScore, AverageScore, BestPoints, WorstPoints));
            sb.AppendLine(string.Format(c, "First shot at {0:F1} s, last shot at {1:F1} s, average interval {2:F1} s",
                FirstShotSeconds, LastShotSeconds, AverageIntervalSeconds));
            sb.AppendLine(string.Format(c, "Average distance from center: {0:F2} m", AverageDistanceFromCenter));
            sb.Append(string.Format(c,
                "Group center (x right, y up): ({0:+0.00;-0.00;0.00}, {1:+0.00;-0.00;0.00}) m   Group spread: {2:F2} m",
                GroupCenter.x, GroupCenter.y, GroupSpread));
            return sb.ToString();
        }
    }

    public static class SessionAnalyzer
    {
        public static SessionAnalysis Analyze(SessionRecord record)
        {
            SessionAnalysis result = new SessionAnalysis();
            if (record == null || record.Shots.Count == 0) return result;

            var shots = record.Shots;
            int count = shots.Count;
            int hits = 0;
            int best = int.MinValue;
            int worst = int.MaxValue;
            float distanceSum = 0f;
            Vector2 offsetSum = Vector2.zero;

            for (int i = 0; i < count; i++)
            {
                ShotRecord s = shots[i];
                if (s.IsHit) hits++;
                if (s.Points > best) best = s.Points;
                if (s.Points < worst) worst = s.Points;
                distanceSum += s.DistanceFromCenter;
                offsetSum += s.ImpactOffsetFromCenter;
            }

            Vector2 center = offsetSum / count;
            float spread = 0f;
            for (int i = 0; i < count; i++)
            {
                spread += Vector2.Distance(shots[i].ImpactOffsetFromCenter, center);
            }

            float first = shots[0].ElapsedSeconds;
            float last = shots[count - 1].ElapsedSeconds;

            result.HasShots = true;
            result.ShotCount = count;
            result.Hits = hits;
            result.Misses = count - hits;
            result.TotalScore = record.TotalScore;
            result.AverageScore = (float)record.TotalScore / count;
            result.HitRatePercent = hits * 100f / count;
            result.BestPoints = best;
            result.WorstPoints = worst;
            result.FirstShotSeconds = first;
            result.LastShotSeconds = last;
            result.AverageIntervalSeconds = count > 1 ? (last - first) / (count - 1) : 0f;
            result.AverageDistanceFromCenter = distanceSum / count;
            result.GroupCenter = center;
            result.GroupSpread = spread / count;
            return result;
        }
    }
}