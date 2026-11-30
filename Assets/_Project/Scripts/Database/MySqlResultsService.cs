using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AMI.Recording;
using MySqlConnector;
using UnityEngine;

namespace AMI.Database
{
    /// <summary>
    /// Saves archived sessions to MySQL without blocking Unity. Failures never crash the simulation:
    /// the session stays in memory and can be retried.
    /// Only results are stored: no trajectory, bullet-path or replay data.
    /// </summary>
    public class MySqlResultsService : MonoBehaviour
    {
        private const string UpsertShooterSql =
            "INSERT INTO shooters (shooter_id, display_name) VALUES (@shooterId, @shooterName) " +
            "ON DUPLICATE KEY UPDATE display_name = @shooterName";

        private const string UpsertSessionSql =
            "INSERT INTO sessions (session_id, shooter_id, scenario_name, started_at, duration_seconds, " +
            "completion_status, end_reason, total_score, shot_count) " +
            "VALUES (@sessionId, @shooterId, @scenarioName, @startedAt, @duration, @status, @endReason, @totalScore, @shotCount) " +
            "ON DUPLICATE KEY UPDATE shooter_id = @shooterId, scenario_name = @scenarioName, started_at = @startedAt, " +
            "duration_seconds = @duration, completion_status = @status, end_reason = @endReason, " +
            "total_score = @totalScore, shot_count = @shotCount";

        private const string UpsertShotSql =
            "INSERT INTO shots (session_id, shot_order, shot_id, elapsed_seconds, is_hit, points, zone_name) " +
            "VALUES (@sessionId, @shotOrder, @shotId, @elapsed, @isHit, @points, @zone) " +
            "ON DUPLICATE KEY UPDATE shot_id = @shotId, elapsed_seconds = @elapsed, is_hit = @isHit, " +
            "points = @points, zone_name = @zone";

        [SerializeField] private SessionRepository repository;
        [SerializeField] private bool saveAutomatically = true;
        [SerializeField] private float saveTimeoutSeconds = 20f;

        private readonly Queue<SessionRecord> pending = new Queue<SessionRecord>();
        private CancellationTokenSource lifetime;
        private bool isProcessing;

        public bool IsSaving => isProcessing;

        public bool HasFailedSessions
        {
            get
            {
                if (repository == null) return false;
                foreach (SessionRecord record in repository.Sessions)
                {
                    if (record.DatabaseStatus == PersistenceStatus.Failed) return true;
                }
                return false;
            }
        }

        /// <summary>Raised whenever a session's DatabaseStatus or DatabaseMessage changes.</summary>
        public event Action<SessionRecord> StatusChanged;

        private void Awake()
        {
            lifetime = new CancellationTokenSource();
        }

        private void OnEnable()
        {
            if (repository != null) repository.SessionArchived += HandleArchived;
        }

        private void OnDisable()
        {
            if (repository != null) repository.SessionArchived -= HandleArchived;
        }

        private void OnDestroy()
        {
            lifetime?.Cancel();
        }

        private void HandleArchived(SessionRecord record)
        {
            if (!saveAutomatically)
            {
                SetStatus(record, PersistenceStatus.NotAttempted, "Automatic saving is switched off");
                return;
            }
            Enqueue(record);
        }

        /// <summary>Queues a session for saving (used for the first save and for retries).</summary>
        public void Enqueue(SessionRecord record)
        {
            if (record == null) return;

            SetStatus(record, PersistenceStatus.Saving, "Waiting to save...");
            pending.Enqueue(record);
            if (!isProcessing)
            {
                _ = ProcessQueueAsync();
            }
        }

        /// <summary>Re-queues every session whose last save failed.</summary>
        public void RetryFailed()
        {
            if (repository == null) return;
            foreach (SessionRecord record in repository.Sessions)
            {
                if (record.DatabaseStatus == PersistenceStatus.Failed)
                {
                    Enqueue(record);
                }
            }
        }

        private async Task ProcessQueueAsync()
        {
            isProcessing = true;
            try
            {
                while (pending.Count > 0 && !lifetime.IsCancellationRequested)
                {
                    SessionRecord record = pending.Dequeue();
                    await SaveOneAsync(record);
                }
            }
            finally
            {
                isProcessing = false;
            }
        }

        private async Task SaveOneAsync(SessionRecord record)
        {
            SetStatus(record, PersistenceStatus.Saving, "Saving to MySQL...");

            DatabaseSettings settings = DatabaseConfig.Load(out _);
            if (!DatabaseConfig.IsConfigured(settings, out string problem))
            {
                Fail(record, $"Database not configured: {problem}");
                return;
            }

            try
            {
                using (CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token))
                {
                    timeout.CancelAfter(TimeSpan.FromSeconds(saveTimeoutSeconds));
                    await WriteSessionAsync(settings, record, timeout.Token);
                }

                if (lifetime.IsCancellationRequested) return;

                SetStatus(record, PersistenceStatus.Saved, $"Saved to MySQL ({record.ShotCount} shots)");
                Debug.Log($"[DB] Saved {record.SessionId}: score {record.TotalScore}, {record.ShotCount} shots.");
            }
            catch (OperationCanceledException)
            {
                if (lifetime.IsCancellationRequested) return; // Play mode is stopping
                Fail(record, "Save timed out. The result is kept in memory.");
            }
            catch (Exception ex)
            {
                Fail(record, FriendlyMessage(ex));
            }
        }

        private static async Task WriteSessionAsync(DatabaseSettings settings, SessionRecord record, CancellationToken token)
        {
            using (MySqlConnection connection = new MySqlConnection(DatabaseConfig.BuildConnectionString(settings)))
            {
                await connection.OpenAsync(token);

                // If anything fails before Commit, disposing the transaction rolls everything back.
                using (MySqlTransaction transaction = await connection.BeginTransactionAsync(token))
                {
                    await ExecuteAsync(connection, transaction, UpsertShooterSql, token,
                        ("@shooterId", record.ShooterId),
                        ("@shooterName", record.ShooterName));

                    await ExecuteAsync(connection, transaction, UpsertSessionSql, token,
                        ("@sessionId", record.SessionId),
                        ("@shooterId", record.ShooterId),
                        ("@scenarioName", record.ScenarioName),
                        ("@startedAt", record.StartedAt),
                        ("@duration", (decimal)Math.Round(record.DurationSeconds, 2)),
                        ("@status", record.CompletionStatus),
                        ("@endReason", record.EndReason.ToString()),
                        ("@totalScore", record.TotalScore),
                        ("@shotCount", record.ShotCount));

                    foreach (ShotRecord shot in record.Shots)
                    {
                        await ExecuteAsync(connection, transaction, UpsertShotSql, token,
                            ("@sessionId", record.SessionId),
                            ("@shotOrder", shot.ShotOrder),
                            ("@shotId", shot.ShotId),
                            ("@elapsed", (decimal)Math.Round(shot.ElapsedSeconds, 2)),
                            ("@isHit", shot.IsHit ? 1 : 0),
                            ("@points", shot.Points),
                            ("@zone", shot.ZoneName));
                    }

                    await transaction.CommitAsync(token);
                }
            }
        }

        private static async Task ExecuteAsync(
            MySqlConnection connection,
            MySqlTransaction transaction,
            string sql,
            CancellationToken token,
            params (string name, object value)[] parameters)
        {
            using (MySqlCommand command = new MySqlCommand(sql, connection, transaction))
            {
                foreach ((string name, object value) in parameters)
                {
                    command.Parameters.AddWithValue(name, value);
                }
                await command.ExecuteNonQueryAsync(token);
            }
        }

        private void Fail(SessionRecord record, string message)
        {
            if (lifetime.IsCancellationRequested) return;

            SetStatus(record, PersistenceStatus.Failed, message);
            Debug.LogWarning($"[DB] Save failed for {record.SessionId}: {message} (result kept in memory, use RETRY SAVE)");
        }

        private void SetStatus(SessionRecord record, PersistenceStatus status, string message)
        {
            record.DatabaseStatus = status;
            record.DatabaseMessage = message;
            StatusChanged?.Invoke(record);
        }

        private static string FriendlyMessage(Exception ex)
        {
            string message = ex.Message ?? ex.GetType().Name;

            if (Contains(message, "Access denied"))
                return "Access denied: check the user and password in db_config.json.";
            if (Contains(message, "Unable to connect") || Contains(message, "Connection refused"))
                return "Cannot reach MySQL: is the MySQL service running?";
            if (Contains(message, "Unknown database"))
                return "Database not found: run schema.sql in Workbench.";
            if (Contains(message, "doesn't exist"))
                return "A table is missing: run schema.sql in Workbench.";

            string text = $"{ex.GetType().Name}: {message}";
            return text.Length > 140 ? text.Substring(0, 140) + "..." : text;
        }

        private static bool Contains(string text, string part)
        {
            return text.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}