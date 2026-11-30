using System.Text;
using AMI.Recording;
using AMI.Sessions;
using UnityEngine;
using UnityEngine.UI;

namespace AMI.UI
{
    /// <summary>Top-left HUD: status, time, shots, score, per-shot list, plus the end-of-session banner.</summary>
    public class HudView
    {
        private readonly SessionManager session;
        private readonly ShotRecorder recorder;
        private readonly Text statusText;
        private readonly Text statsText;
        private readonly Text shotListText;
        private readonly Text bannerText;
        private readonly StringBuilder builder = new StringBuilder();

        private SessionState? lastState;
        private int lastTenths = -1;
        private int lastShots = -1;
        private int lastScore = -1;
        private int lastShotListCount = -1;

        public HudView(Transform canvasRoot, SessionManager session, ShotRecorder recorder)
        {
            this.session = session;
            this.recorder = recorder;

            Vector2 topLeft = new Vector2(0f, 1f);
            RectTransform panel = UiFactory.CreatePanel(canvasRoot, "HudPanel", new Color(0f, 0f, 0f, 0.45f), false);
            UiFactory.SetRect(panel, topLeft, topLeft, new Vector2(20f, -20f), new Vector2(560f, 640f));

            statusText = UiFactory.CreateText(panel, "Status", string.Empty, 40, TextAnchor.UpperLeft, Color.white);
            statusText.fontStyle = FontStyle.Bold;
            UiFactory.SetRect(statusText.rectTransform, topLeft, topLeft, new Vector2(20f, -15f), new Vector2(520f, 50f));

            statsText = UiFactory.CreateText(panel, "Stats", string.Empty, 32, TextAnchor.UpperLeft, Color.white);
            UiFactory.SetRect(statsText.rectTransform, topLeft, topLeft, new Vector2(20f, -75f), new Vector2(520f, 130f));

            shotListText = UiFactory.CreateText(panel, "ShotList", string.Empty, 26, TextAnchor.UpperLeft, Color.white);
            UiFactory.SetRect(shotListText.rectTransform, topLeft, topLeft, new Vector2(20f, -215f), new Vector2(520f, 410f));
            bannerText = UiFactory.CreateText(canvasRoot, "EndBanner", string.Empty, 38, TextAnchor.UpperCenter,
                                              new Color(1f, 0.7f, 0.2f));
            bannerText.fontStyle = FontStyle.Bold;
            UiFactory.SetRect(bannerText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                              new Vector2(0f, -30f), new Vector2(600f, 170f));
            bannerText.enabled = false;
        }

        public void Refresh()
        {
            UpdateStatus();
            UpdateStats();
            UpdateShotList();
        }

        private void UpdateStatus()
        {
            if (lastState == session.State) return;
            lastState = session.State;

            switch (session.State)
            {
                case SessionState.Running:
                    statusText.text = "RUNNING";
                    statusText.color = new Color(0.3f, 0.9f, 0.4f);
                    break;
                case SessionState.Paused:
                    statusText.text = "PAUSED";
                    statusText.color = new Color(1f, 0.9f, 0.3f);
                    break;
                case SessionState.Ended:
                    statusText.text = "ENDED";
                    statusText.color = new Color(1f, 0.4f, 0.4f);
                    break;
                default:
                    statusText.text = "NOT STARTED";
                    statusText.color = new Color(0.75f, 0.75f, 0.75f);
                    break;
            }

            bool ended = session.State == SessionState.Ended;
            bannerText.enabled = ended;
            if (ended)
            {
                bannerText.text = $"SESSION ENDED\n{Describe(session.EndReason)}\nFinal score: {recorder.TotalScore}";
            }
        }

        private void UpdateStats()
        {
            int tenths = Mathf.CeilToInt(session.RemainingSeconds * 10f);
            int shots = session.ShotsFired;
            int score = recorder.TotalScore;
            if (tenths == lastTenths && shots == lastShots && score == lastScore) return;

            lastTenths = tenths;
            lastShots = shots;
            lastScore = score;
            statsText.text = $"TIME LEFT   {tenths / 10f:F1} s\nSHOTS   {shots} / {session.MaxShots}\nSCORE   {score}";
        }

        private void UpdateShotList()
        {
            var shots = recorder.Shots;
            if (shots.Count == lastShotListCount) return;
            lastShotListCount = shots.Count;

            builder.Clear();
            builder.AppendLine("SHOT SCORES");
            if (shots.Count == 0)
            {
                builder.Append("No shots yet");
            }
            for (int i = 0; i < shots.Count; i++)
            {
                ShotRecord s = shots[i];
                builder.AppendLine($"#{s.ShotOrder:00}  {s.ZoneName}  {s.Points} pts  ({s.ElapsedSeconds:F1} s)");
            }
            shotListText.text = builder.ToString();
        }

        private string Describe(SessionEndReason reason)
        {
            switch (reason)
            {
                case SessionEndReason.TimeExpired: return "time expired";
                case SessionEndReason.ShotLimitReached: return $"all {session.MaxShots} shots fired";
                case SessionEndReason.UserEnded: return "ended by user";
                default: return "finished";
            }
        }
    }
}