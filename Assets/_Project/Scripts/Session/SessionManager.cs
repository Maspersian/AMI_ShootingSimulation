using System;
using UnityEngine;

namespace AMI.Sessions
{
    /// <summary>Owns the session state, timer and shot counter. Other systems listen to its events.</summary>
    public class SessionManager : MonoBehaviour
    {
        [Header("Session rules")]
        [SerializeField] private float sessionDurationSeconds = 60f;
        [SerializeField] private int maxShots = 10;

        public SessionState State { get; private set; } = SessionState.NotStarted;
        public SessionEndReason EndReason { get; private set; } = SessionEndReason.None;
        public string SessionId { get; private set; } = string.Empty;
        public DateTime StartedAt { get; private set; }
        public float ElapsedSeconds { get; private set; }
        public int ShotsFired { get; private set; }

        public float DurationSeconds => sessionDurationSeconds;
        public int MaxShots => maxShots;
        public float RemainingSeconds => Mathf.Max(0f, sessionDurationSeconds - ElapsedSeconds);

        /// <summary>True only while Running and the shot limit has not been reached.</summary>
        public bool CanShoot => State == SessionState.Running && ShotsFired < maxShots;

        /// <summary>Raised when a new session begins (Start or Restart). Recorders clear old data here.</summary>
        public event Action<string> SessionStarted;
        public event Action<SessionState> StateChanged;
        public event Action<SessionEndReason> SessionEnded;
        public event Action<int> ShotCountChanged;

        private void Update()
        {
            if (State != SessionState.Running) return;

            ElapsedSeconds += Time.deltaTime;
            if (ElapsedSeconds >= sessionDurationSeconds)
            {
                ElapsedSeconds = sessionDurationSeconds;
                FinishSession(SessionEndReason.TimeExpired);
            }
        }

        /// <summary>Starts a new session from NotStarted or Ended.</summary>
        public bool StartSession()
        {
            if (State != SessionState.NotStarted && State != SessionState.Ended) return false;
            BeginNewSession();
            return true;
        }

        /// <summary>Discards the current session's data and starts a fresh one. The UI must ask for confirmation first.</summary>
        public bool RestartSession()
        {
            if (State == SessionState.NotStarted) return false;
            BeginNewSession();
            return true;
        }

        public bool PauseSession()
        {
            if (State != SessionState.Running) return false;
            SetState(SessionState.Paused);
            return true;
        }

        public bool ResumeSession()
        {
            if (State != SessionState.Paused) return false;
            SetState(SessionState.Running);
            return true;
        }

        public bool EndSession()
        {
            if (State != SessionState.Running && State != SessionState.Paused) return false;
            FinishSession(SessionEndReason.UserEnded);
            return true;
        }

        /// <summary>
        /// Called by the shooting system for every accepted shot. Returns false if shooting is not allowed.
        /// Ends the session automatically on the 10th shot.
        /// </summary>
        public bool RegisterShot()
        {
            if (!CanShoot) return false;

            ShotsFired++;
            ShotCountChanged?.Invoke(ShotsFired);

            if (ShotsFired >= maxShots)
            {
                FinishSession(SessionEndReason.ShotLimitReached);
            }
            return true;
        }

        private void BeginNewSession()
        {
            SessionId = "SES-" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
            StartedAt = DateTime.Now;
            ElapsedSeconds = 0f;
            ShotsFired = 0;
            EndReason = SessionEndReason.None;

            SessionStarted?.Invoke(SessionId);
            ShotCountChanged?.Invoke(ShotsFired);
            SetState(SessionState.Running);
        }

        private void FinishSession(SessionEndReason reason)
        {
            EndReason = reason;
            SetState(SessionState.Ended);
            SessionEnded?.Invoke(reason);
        }

        private void SetState(SessionState newState)
        {
            if (State == newState) return;
            State = newState;
            StateChanged?.Invoke(newState);
        }
    }
}