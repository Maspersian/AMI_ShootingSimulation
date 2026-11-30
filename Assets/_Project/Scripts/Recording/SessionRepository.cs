using System;
using System.Collections.Generic;
using AMI.Core;
using AMI.Players;
using AMI.Sessions;
using UnityEngine;

namespace AMI.Recording
{
    /// <summary>Archives every session that ends. Restarted (discarded) sessions are never archived.</summary>
    public class SessionRepository : MonoBehaviour
    {
        [SerializeField] private SessionManager session;
        [SerializeField] private ShotRecorder recorder;
        [SerializeField] private ShooterIdentity shooter;
        [SerializeField] private ScenarioInfo scenario;

        private readonly List<SessionRecord> sessions = new List<SessionRecord>();

        public IReadOnlyList<SessionRecord> Sessions => sessions;
        public SessionRecord Latest => sessions.Count > 0 ? sessions[sessions.Count - 1] : null;

        public event Action<SessionRecord> SessionArchived;

        private void OnEnable()
        {
            if (session != null) session.SessionEnded += HandleSessionEnded;
        }

        private void OnDisable()
        {
            if (session != null) session.SessionEnded -= HandleSessionEnded;
        }

        private void HandleSessionEnded(SessionEndReason reason)
        {
            if (session == null || recorder == null)
            {
                Debug.LogError("SessionRepository: Session or Recorder is not assigned, the session was not archived.");
                return;
            }

            // Safety: never archive the same session twice.
            if (Latest != null && Latest.SessionId == session.SessionId) return;

            SessionRecord record = new SessionRecord(
                session.SessionId,
                shooter != null ? shooter.ShooterId : "UNKNOWN",
                shooter != null ? shooter.DisplayName : "Unknown shooter",
                scenario != null ? scenario.ScenarioName : "Unknown scenario",
                scenario != null ? scenario.Description : string.Empty,
                scenario != null ? scenario.BuildTargetDescription() : "Unknown target",
                scenario != null ? scenario.TargetDistanceMeters : 0f,
                session.StartedAt,
                session.ElapsedSeconds,
                session.DurationSeconds,
                session.MaxShots,
                reason,
                recorder.TotalScore,
                recorder.Shots);

            sessions.Add(record);

            Debug.Log($"[Archive] {record.SessionId} | {record.ShooterId} | {record.CompletionStatus} ({record.EndReason}) | " +
                      $"score {record.TotalScore} | shots {record.ShotCount}/{record.MaxShots} | " +
                      $"duration {record.DurationSeconds:F1}s | distance {record.TargetDistanceMeters:F1}m");

            SessionArchived?.Invoke(record);
        }
    }
}