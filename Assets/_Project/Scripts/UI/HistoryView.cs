using System.Text;
using AMI.Core;
using AMI.Players;
using AMI.Recording;
using UnityEngine;
using UnityEngine.UI;

namespace AMI.UI
{
    /// <summary>Top-right panel: shooter, scenario, database status and the archived sessions (newest first).</summary>
    public class HistoryView
    {
        private const int MaxRows = 8;

        private readonly SessionRepository repository;
        private readonly Text databaseText;
        private readonly Text historyText;
        private readonly StringBuilder builder = new StringBuilder();

        public HistoryView(Transform canvasRoot, SessionRepository repository, ShooterIdentity shooter, ScenarioInfo scenario)
        {
            this.repository = repository;

            Vector2 topRight = new Vector2(1f, 1f);
            Vector2 topLeft = new Vector2(0f, 1f);

            RectTransform panel = UiFactory.CreatePanel(canvasRoot, "HistoryPanel", new Color(0f, 0f, 0f, 0.45f), false);
            UiFactory.SetRect(panel, topRight, topRight, new Vector2(-20f, -20f), new Vector2(640f, 540f));

            string shooterLine = shooter != null
                ? $"SHOOTER   {shooter.DisplayName} ({shooter.ShooterId})"
                : "SHOOTER   (not assigned)";
            string scenarioLine = scenario != null
                ? $"SCENARIO   {scenario.ScenarioName}"
                : "SCENARIO   (not assigned)";

            Text header = UiFactory.CreateText(panel, "Header", shooterLine + "\n" + scenarioLine, 24,
                                               TextAnchor.UpperLeft, Color.white);
            UiFactory.SetRect(header.rectTransform, topLeft, topLeft, new Vector2(20f, -15f), new Vector2(600f, 80f));

            databaseText = UiFactory.CreateText(panel, "DatabaseStatus", string.Empty, 20, TextAnchor.UpperLeft, Color.white);
            databaseText.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiFactory.SetRect(databaseText.rectTransform, topLeft, topLeft, new Vector2(20f, -100f), new Vector2(600f, 90f));

            historyText = UiFactory.CreateText(panel, "History", string.Empty, 20, TextAnchor.UpperLeft, Color.white);
            UiFactory.SetRect(historyText.rectTransform, topLeft, topLeft, new Vector2(20f, -230f), new Vector2(600f, 300f));

            Refresh();
        }

        public void Refresh()
        {
            var sessions = repository.Sessions;

            UpdateDatabaseLine();

            builder.Clear();
            builder.AppendLine("COMPLETED SESSIONS");
            if (sessions.Count == 0)
            {
                builder.Append("No completed sessions yet");
            }

            int shown = 0;
            for (int i = sessions.Count - 1; i >= 0 && shown < MaxRows; i--, shown++)
            {
                SessionRecord r = sessions[i];
                builder.AppendLine($"{r.SessionId}  {r.TotalScore} pts  {r.ShotCount}/{r.MaxShots}  {r.CompletionStatus}  {Tag(r.DatabaseStatus)}");
            }

            historyText.text = builder.ToString();
        }

        private void UpdateDatabaseLine()
        {
            var sessions = repository.Sessions;
            int failed = 0;
            bool saving = false;
            SessionRecord lastFailed = null;

            for (int i = 0; i < sessions.Count; i++)
            {
                if (sessions[i].DatabaseStatus == PersistenceStatus.Failed)
                {
                    failed++;
                    lastFailed = sessions[i];
                }
                else if (sessions[i].DatabaseStatus == PersistenceStatus.Saving)
                {
                    saving = true;
                }
            }

            SessionRecord latest = repository.Latest;

            if (failed > 0)
            {
                databaseText.color = new Color(1f, 0.45f, 0.45f);
                databaseText.text = $"DATABASE: {failed} session(s) NOT saved (kept in memory).\n{lastFailed.DatabaseMessage}\nUse RETRY SAVE when MySQL is available.";
            }
            else if (saving)
            {
                databaseText.color = new Color(1f, 0.9f, 0.3f);
                databaseText.text = "DATABASE: saving...";
            }
            else if (latest != null)
            {
                databaseText.color = latest.DatabaseStatus == PersistenceStatus.Saved
                    ? new Color(0.4f, 0.95f, 0.5f)
                    : Color.white;
                databaseText.text = $"DATABASE: {latest.DatabaseMessage}";
            }
            else
            {
                databaseText.color = Color.white;
                databaseText.text = "DATABASE: waiting for the first completed session";
            }
        }

        private static string Tag(PersistenceStatus status)
        {
            switch (status)
            {
                case PersistenceStatus.Saving: return "[DB saving...]";
                case PersistenceStatus.Saved: return "[DB saved]";
                case PersistenceStatus.Failed: return "[DB FAILED]";
                default: return "[DB -]";
            }
        }
    }
}