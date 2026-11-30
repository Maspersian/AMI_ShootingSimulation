using System;
using System.Collections.Generic;
using AMI.Sessions;

namespace AMI.Recording
{
    /// <summary>Used from Step 8 to show whether the MySQL save worked.</summary>
    public enum PersistenceStatus
    {
        NotAttempted,
        Saving,
        Saved,
        Failed
    }

    /// <summary>Complete, immutable summary of one finished session (plus mutable database status).</summary>
    public sealed class SessionRecord
    {
        public string SessionId { get; }
        public string ShooterId { get; }
        public string ShooterName { get; }
        public string ScenarioName { get; }
        public string ScenarioDescription { get; }
        public string TargetDescription { get; }
        public float TargetDistanceMeters { get; }
        public DateTime StartedAt { get; }
        public float DurationSeconds { get; }
        public float ConfiguredDurationSeconds { get; }
        public int MaxShots { get; }
        public SessionEndReason EndReason { get; }
        public string CompletionStatus { get; }
        public int TotalScore { get; }
        public int ShotCount { get; }
        public IReadOnlyList<ShotRecord> Shots { get; }

        public PersistenceStatus DatabaseStatus { get; set; } = PersistenceStatus.NotAttempted;
        public string DatabaseMessage { get; set; } = string.Empty;

        public SessionRecord(
            string sessionId,
            string shooterId,
            string shooterName,
            string scenarioName,
            string scenarioDescription,
            string targetDescription,
            float targetDistanceMeters,
            DateTime startedAt,
            float durationSeconds,
            float configuredDurationSeconds,
            int maxShots,
            SessionEndReason endReason,
            int totalScore,
            IReadOnlyList<ShotRecord> shots)
        {
            SessionId = sessionId;
            ShooterId = shooterId;
            ShooterName = shooterName;
            ScenarioName = scenarioName;
            ScenarioDescription = scenarioDescription;
            TargetDescription = targetDescription;
            TargetDistanceMeters = targetDistanceMeters;
            StartedAt = startedAt;
            DurationSeconds = durationSeconds;
            ConfiguredDurationSeconds = configuredDurationSeconds;
            MaxShots = maxShots;
            EndReason = endReason;
            CompletionStatus = endReason == SessionEndReason.UserEnded ? "EndedEarly" : "Completed";
            TotalScore = totalScore;
            Shots = new List<ShotRecord>(shots).AsReadOnly();
            ShotCount = Shots.Count;
        }
    }
}