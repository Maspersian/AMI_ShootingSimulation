using AMI.Recording;
using UnityEngine;

namespace AMI.Replay
{
    /// <summary>Playback clock for one archived session. Pure logic, driven by Tick().</summary>
    public class ReplayController
    {
        private const float TailSeconds = 0.5f;
        private static readonly float[] SpeedSteps = { 1f, 2f, 4f };

        private int speedIndex;

        public SessionRecord Session { get; private set; }
        public bool IsPlaying { get; private set; }
        public float PlaybackTime { get; private set; }
        public int VisibleShotCount { get; private set; }
        public float Speed => SpeedSteps[speedIndex];

        /// <summary>Session duration plus a short tail so the last trajectory can finish drawing.</summary>
        public float TotalTime
        {
            get
            {
                if (Session == null) return 0f;
                float last = Session.Shots.Count > 0 ? Session.Shots[Session.Shots.Count - 1].ElapsedSeconds : 0f;
                return Mathf.Max(Session.DurationSeconds, last) + TailSeconds;
            }
        }

        public void Load(SessionRecord session)
        {
            Session = session;
            ShowAll();
        }

        public void ShowAll()
        {
            IsPlaying = false;
            PlaybackTime = TotalTime;
            VisibleShotCount = Session != null ? Session.Shots.Count : 0;
        }

        /// <summary>Starts (or restarts) the replay from time zero.</summary>
        public void Play()
        {
            if (Session == null || Session.Shots.Count == 0) return;
            IsPlaying = true;
            PlaybackTime = 0f;
            VisibleShotCount = CountShotsUpTo(0f);
        }

        public void Stop()
        {
            IsPlaying = false;
        }

        public void CycleSpeed()
        {
            speedIndex = (speedIndex + 1) % SpeedSteps.Length;
        }

        public void Tick(float deltaTime)
        {
            if (!IsPlaying || Session == null) return;

            PlaybackTime += deltaTime * Speed;
            if (PlaybackTime >= TotalTime)
            {
                ShowAll();
                return;
            }
            VisibleShotCount = CountShotsUpTo(PlaybackTime);
        }

        private int CountShotsUpTo(float time)
        {
            int count = 0;
            var shots = Session.Shots;
            while (count < shots.Count && shots[count].ElapsedSeconds <= time)
            {
                count++;
            }
            return count;
        }
    }
}