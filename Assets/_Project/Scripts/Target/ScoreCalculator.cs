using System.Collections.Generic;
using AMI.Targets;

namespace AMI.Scoring
{
    /// <summary>Outcome of evaluating one impact point.</summary>
    public readonly struct ScoreResult
    {
        public readonly bool IsHit;
        public readonly int Points;
        public readonly string ZoneName;
        public readonly float DistanceFromCenter;

        public ScoreResult(bool isHit, int points, string zoneName, float distanceFromCenter)
        {
            IsHit = isHit;
            Points = points;
            ZoneName = zoneName;
            DistanceFromCenter = distanceFromCenter;
        }

        public static ScoreResult Miss(float distanceFromCenter)
        {
            return new ScoreResult(false, 0, "Miss", distanceFromCenter);
        }
    }

    /// <summary>Pure scoring logic. Zones must be sorted by outerRadius, smallest first.</summary>
    public static class ScoreCalculator
    {
        public static ScoreResult Evaluate(float distanceFromCenter, IReadOnlyList<TargetZone> zones)
        {
            if (zones == null || float.IsNaN(distanceFromCenter))
            {
                return ScoreResult.Miss(distanceFromCenter);
            }

            for (int i = 0; i < zones.Count; i++)
            {
                if (distanceFromCenter <= zones[i].outerRadius)
                {
                    return new ScoreResult(true, zones[i].points, zones[i].name, distanceFromCenter);
                }
            }

            return ScoreResult.Miss(distanceFromCenter);
        }
    }
}