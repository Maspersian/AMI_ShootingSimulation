using System;
using System.Collections.Generic;
using AMI.Sessions;
using UnityEngine;

namespace AMI.Recording
{
    /// <summary>Stores the shots of the current session. Cleared when a new session starts.</summary>
    public class ShotRecorder : MonoBehaviour
    {
        [SerializeField] private SessionManager session;

        private readonly List<ShotRecord> shots = new List<ShotRecord>();

        public IReadOnlyList<ShotRecord> Shots => shots;
        public int TotalScore { get; private set; }

        public event Action<ShotRecord> ShotRecorded;
        public event Action Cleared;

        private void OnEnable()
        {
            if (session != null) session.SessionStarted += HandleSessionStarted;
        }

        private void OnDisable()
        {
            if (session != null) session.SessionStarted -= HandleSessionStarted;
        }

        private void HandleSessionStarted(string sessionId)
        {
            shots.Clear();
            TotalScore = 0;
            Cleared?.Invoke();
        }

        /// <summary>Adds a shot only if the session is Running, below the limit, and the shot belongs to it.</summary>
        public bool TryRecord(ShotRecord shot)
        {
            if (shot == null || session == null) return false;
            if (!session.CanShoot) return false;
            if (shot.SessionId != session.SessionId) return false;
            if (shot.ShotOrder != shots.Count + 1) return false;

            shots.Add(shot);
            TotalScore += shot.Points;
            ShotRecorded?.Invoke(shot);
            return true;
        }
    }
}