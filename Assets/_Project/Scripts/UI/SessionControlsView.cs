using AMI.Sessions;
using UnityEngine;
using UnityEngine.UI;

namespace AMI.UI
{
    /// <summary>The five session buttons. Restart asks for confirmation before discarding progress.</summary>
    public class SessionControlsView
    {
        private readonly SessionManager session;
        private readonly ConfirmDialog dialog;
        private readonly Button startButton;
        private readonly Button pauseButton;
        private readonly Button resumeButton;
        private readonly Button restartButton;
        private readonly Button endButton;
        private readonly Text startLabel;

        public SessionControlsView(Transform canvasRoot, SessionManager session, ConfirmDialog dialog)
        {
            this.session = session;
            this.dialog = dialog;

            GameObject bar = new GameObject("ControlBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            bar.transform.SetParent(canvasRoot, false);
            UiFactory.SetRect(bar.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                              new Vector2(0f, 30f), new Vector2(1400f, 90f));

            HorizontalLayoutGroup layout = bar.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 20f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            Vector2 size = new Vector2(240f, 70f);
            startButton = UiFactory.CreateButton(bar.transform, "StartButton", "START", size, () => session.StartSession());
            pauseButton = UiFactory.CreateButton(bar.transform, "PauseButton", "PAUSE", size, () => session.PauseSession());
            resumeButton = UiFactory.CreateButton(bar.transform, "ResumeButton", "RESUME", size, () => session.ResumeSession());
            restartButton = UiFactory.CreateButton(bar.transform, "RestartButton", "RESTART", size, OnRestartClicked);
            endButton = UiFactory.CreateButton(bar.transform, "EndButton", "END", size, () => session.EndSession());
            startLabel = startButton.GetComponentInChildren<Text>();
        }

        public void Refresh()
        {
            SessionState state = session.State;
            bool free = !dialog.IsOpen;
            bool active = state == SessionState.Running || state == SessionState.Paused;

            startButton.interactable = free && (state == SessionState.NotStarted || state == SessionState.Ended);
            pauseButton.interactable = free && state == SessionState.Running;
            resumeButton.interactable = free && state == SessionState.Paused;
            restartButton.interactable = free && active;
            endButton.interactable = free && active;

            string label = state == SessionState.Ended ? "NEW SESSION" : "START";
            if (startLabel.text != label) startLabel.text = label;
        }

        private void OnRestartClicked()
        {
            if (session.State != SessionState.Running && session.State != SessionState.Paused) return;

            // Freeze the timer while the question is open; resume only if this click was what paused it.
            bool pausedByDialog = session.State == SessionState.Running;
            if (pausedByDialog) session.PauseSession();

            string message = $"Restart this session?\n\nYour {session.ShotsFired} recorded shot(s) and the current score will be discarded.";
            dialog.Show(
                message,
                "DISCARD & RESTART",
                () => session.RestartSession(),
                () => { if (pausedByDialog) session.ResumeSession(); });
        }
    }
}