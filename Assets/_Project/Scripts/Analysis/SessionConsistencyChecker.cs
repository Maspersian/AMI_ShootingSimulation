using System.Collections.Generic;
using AMI.Recording;
using AMI.Scoring;
using AMI.Sessions;
using AMI.Targets;
using UnityEngine;

namespace AMI.Analysis
{
    /// <summary>
    /// Integration safety net: validates every archived session and logs the result.
    /// It never changes data, it only reports.
    /// </summary>
    public class SessionConsistencyChecker : MonoBehaviour
    {
        [SerializeField] private SessionRepository repository;
        [Tooltip("Optional: when assigned, every shot is re-scored from its stored distance.")]
        [SerializeField] private CircleTarget target;
        [SerializeField] private float timeToleranceSeconds = 0.05f;

        public int LastProblemCount { get; private set; }

        private void OnEnable()
        {
            if (repository != null) repository.SessionArchived += OnArchived;
        }

        private void OnDisable()
        {
            if (repository != null) repository.SessionArchived -= OnArchived;
        }

        private void OnArchived(SessionRecord record)
        {
            Report(record);
        }

        [ContextMenu("Check All Archived Sessions")]
        private void CheckAll()
        {
            if (repository == null)
            {
                Debug.LogWarning("[Check] Assign the Repository field first.");
                return;
            }

            foreach (SessionRecord record in repository.Sessions) Report(record);
        }

        private void Report(SessionRecord record)
        {
            List<string> problems = Validate(record);
            LastProblemCount = problems.Count;

            if (problems.Count == 0)
            {
                Debug.Log($"[Check] {record.SessionId}: OK ({record.ShotCount} shots, score {record.TotalScore}, {record.EndReason})");
                return;
            }

            foreach (string problem in problems)
            {
                Debug.LogWarning($"[Check] {record.SessionId}: PROBLEM - {problem}");
            }
        }

        public List<string> Validate(SessionRecord r)
        {
            List<string> problems = new List<string>();
            if (r == null)
            {
                problems.Add("record is null");
                return problems;
            }

            var shots = r.Shots;

            if (shots.Count != r.ShotCount)
                problems.Add($"ShotCount {r.ShotCount} differs from the number of shot records ({shots.Count})");
            if (shots.Count > r.MaxShots)
                problems.Add($"{shots.Count} shots exceed the limit of {r.MaxShots}");
            if (r.DurationSeconds > r.ConfiguredDurationSeconds + timeToleranceSeconds)
                problems.Add($"duration {r.DurationSeconds:F2}s exceeds the limit of {r.ConfiguredDurationSeconds:F0}s");

            int pointsSum = 0;
            float previousTime = 0f;

            for (int i = 0; i < shots.Count; i++)
            {
                ShotRecord s = shots[i];
                int expectedOrder = i + 1;
                pointsSum += s.Points;

                if (s.SessionId != r.SessionId)
                    problems.Add($"shot {expectedOrder} belongs to session {s.SessionId}");
                if (s.ShotOrder != expectedOrder)
                    problems.Add($"shot at position {expectedOrder} has order {s.ShotOrder}");
                if (s.ShotId != $"{r.SessionId}-S{expectedOrder:00}")
                    problems.Add($"shot {expectedOrder} has an unexpected ID '{s.ShotId}'");
                if (s.ElapsedSeconds < 0f || s.ElapsedSeconds + timeToleranceSeconds < previousTime)
                    problems.Add($"shot {expectedOrder} time {s.ElapsedSeconds:F2}s is earlier than the previous shot");
                if (s.ElapsedSeconds > r.DurationSeconds + timeToleranceSeconds)
                    problems.Add($"shot {expectedOrder} time {s.ElapsedSeconds:F2}s is after the session ended");
                if (!s.IsHit && s.Points != 0)
                    problems.Add($"shot {expectedOrder} is a miss but scored {s.Points}");
                if (s.IsHit && s.Points <= 0)
                    problems.Add($"shot {expectedOrder} is a hit but scored {s.Points}");

                if (target != null)
                {
                    ScoreResult again = ScoreCalculator.Evaluate(s.DistanceFromCenter, target.Zones);
                    if (again.Points != s.Points || again.IsHit != s.IsHit)
                    {
                        problems.Add($"shot {expectedOrder} was recorded as {s.Points} pts but its distance " +
                                     $"{s.DistanceFromCenter:F3} m re-scores as {again.Points} pts");
                    }
                }

                previousTime = s.ElapsedSeconds;
            }

            if (pointsSum != r.TotalScore)
                problems.Add($"shot points add up to {pointsSum} but the total score is {r.TotalScore}");

            switch (r.EndReason)
            {
                case SessionEndReason.ShotLimitReached:
                    if (shots.Count != r.MaxShots)
                        problems.Add($"ended by the shot limit with {shots.Count} of {r.MaxShots} shots");
                    break;
                case SessionEndReason.TimeExpired:
                    if (r.DurationSeconds + timeToleranceSeconds < r.ConfiguredDurationSeconds)
                        problems.Add($"ended by time expiry at {r.DurationSeconds:F2}s, before the {r.ConfiguredDurationSeconds:F0}s limit");
                    break;
                case SessionEndReason.UserEnded:
                    if (shots.Count >= r.MaxShots)
                        problems.Add("ended by the user although the shot limit had been reached");
                    break;
                default:
                    problems.Add("end reason is not set");
                    break;
            }

            string expectedStatus = r.EndReason == SessionEndReason.UserEnded ? "EndedEarly" : "Completed";
            if (r.CompletionStatus != expectedStatus)
                problems.Add($"completion status '{r.CompletionStatus}' does not match end reason {r.EndReason}");

            return problems;
        }
    }
}