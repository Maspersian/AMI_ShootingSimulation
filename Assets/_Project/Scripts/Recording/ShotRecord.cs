using AMI.Scoring;
using UnityEngine;

namespace AMI.Recording
{
    /// <summary>Everything recorded about one shot. Immutable after creation.</summary>
    public sealed class ShotRecord
    {
        public string SessionId { get; }
        public string ShotId { get; }
        public int ShotOrder { get; }
        public float ElapsedSeconds { get; }
        public Vector2 MouseScreenPosition { get; }
        public Vector3 TrajectoryStart { get; }
        public Vector3 ImpactPoint { get; }
        public Vector2 ImpactOffsetFromCenter { get; }
        public bool IsHit { get; }
        public int Points { get; }
        public string ZoneName { get; }
        public float DistanceFromCenter { get; }

        public ShotRecord(
            string sessionId,
            int shotOrder,
            float elapsedSeconds,
            Vector2 mouseScreenPosition,
            Vector3 trajectoryStart,
            Vector3 impactPoint,
            Vector2 impactOffsetFromCenter,
            ScoreResult score)
        {
            SessionId = sessionId;
            ShotOrder = shotOrder;
            ShotId = $"{sessionId}-S{shotOrder:00}";
            ElapsedSeconds = elapsedSeconds;
            MouseScreenPosition = mouseScreenPosition;
            TrajectoryStart = trajectoryStart;
            ImpactPoint = impactPoint;
            ImpactOffsetFromCenter = impactOffsetFromCenter;
            IsHit = score.IsHit;
            Points = score.Points;
            ZoneName = score.ZoneName;
            DistanceFromCenter = score.DistanceFromCenter;
        }
    }
}