using System;
using System.IO;
using AMI.Core;
using AMI.Database;
using AMI.Networking;
using AMI.Players;
using AMI.Recording;
using AMI.Reporting;
using AMI.Sessions;
using AMI.Targets;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AMI.UI
{
    /// <summary>Builds the whole interface at startup and refreshes it every frame.</summary>
    public class GameUi : MonoBehaviour
    {
        [SerializeField] private SessionManager session;
        [SerializeField] private ShotRecorder recorder;
        [SerializeField] private SessionRepository repository;
        [SerializeField] private ShooterIdentity shooter;
        [SerializeField] private ScenarioInfo scenario;
        [SerializeField] private CircleTarget target;
        [SerializeField] private MySqlResultsService resultsService;
        [SerializeField] private UdpListenerService udpService;

        private HudView hud;
        private SessionControlsView controls;
        private ConfirmDialog dialog;
        private HistoryView history;
        private UdpPanelView udpPanel;
        private ReplayView replay;
        private Button analysisButton;
        private Button retryButton;
        private Button exportButton;
        private Button openReportButton;
        private Button openFolderButton;
        private Text reportStatusText;
        private ReportResult lastReport;

        private void Awake()
        {
            if (session == null || recorder == null || repository == null)
            {
                Debug.LogError("GameUi: assign Session, Recorder and Repository in the Inspector.");
                enabled = false;
                return;
            }

            if (FindFirstObjectByType<EventSystem>() == null)
            {
                Debug.LogWarning("GameUi: no EventSystem in the scene, buttons will not respond.");
            }

            Canvas canvas = UiFactory.CreateCanvas("GameCanvas");
            canvas.transform.SetParent(transform, false);

            hud = new HudView(canvas.transform, session, recorder);
            history = new HistoryView(canvas.transform, repository, shooter, scenario);
            if (udpService != null) udpPanel = new UdpPanelView(canvas.transform, udpService);
            dialog = new ConfirmDialog(canvas.transform);
            controls = new SessionControlsView(canvas.transform, session, dialog);

            Vector2 bottomRight = new Vector2(1f, 0f);
            Vector2 bottomLeft = new Vector2(0f, 0f);
            Vector2 buttonSize = new Vector2(260f, 70f);
            Vector2 reportButtonSize = new Vector2(240f, 70f);

            analysisButton = UiFactory.CreateButton(canvas.transform, "AnalysisButton", "ANALYSIS",
                buttonSize, () => replay.Open());
            UiFactory.SetRect(analysisButton.GetComponent<RectTransform>(), bottomRight, bottomRight,
                new Vector2(-30f, 30f), buttonSize);

            retryButton = UiFactory.CreateButton(canvas.transform, "RetrySaveButton", "RETRY SAVE",
                buttonSize, () => { if (resultsService != null) resultsService.RetryFailed(); });
            UiFactory.SetRect(retryButton.GetComponent<RectTransform>(), bottomRight, bottomRight,
                new Vector2(-30f, 115f), buttonSize);

            exportButton = UiFactory.CreateButton(canvas.transform, "ExportReportButton", "EXPORT",
                reportButtonSize, OnExportClicked);
            UiFactory.SetRect(exportButton.GetComponent<RectTransform>(), bottomLeft, bottomLeft,
                new Vector2(20f, 30f), reportButtonSize);

            openReportButton = UiFactory.CreateButton(canvas.transform, "OpenReportButton", "OPEN REPORT",
                reportButtonSize, () => OpenInShell(lastReport != null ? lastReport.HtmlPath : string.Empty, false));
            UiFactory.SetRect(openReportButton.GetComponent<RectTransform>(), bottomLeft, bottomLeft,
                new Vector2(20f, 115f), reportButtonSize);

            openFolderButton = UiFactory.CreateButton(canvas.transform, "OpenFolderButton", "OPEN FOLDER",
                reportButtonSize, () => OpenInShell(ReportExporter.ReportFolder, true));
            UiFactory.SetRect(openFolderButton.GetComponent<RectTransform>(), bottomLeft, bottomLeft,
                new Vector2(20f, 200f), reportButtonSize);

            reportStatusText = UiFactory.CreateText(canvas.transform, "ReportStatus", string.Empty, 20,
                TextAnchor.LowerLeft, Color.white);
            reportStatusText.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiFactory.SetRect(reportStatusText.rectTransform, bottomLeft, bottomLeft,
                new Vector2(20f, 285f), new Vector2(900f, 120f));

            // Created last so the overlay is drawn above everything else.
            replay = new ReplayView(canvas.transform, repository, target);

            repository.SessionArchived += OnSessionArchived;
            if (resultsService != null) resultsService.StatusChanged += OnDatabaseStatusChanged;
        }

        private void OnDestroy()
        {
            if (repository != null) repository.SessionArchived -= OnSessionArchived;
            if (resultsService != null) resultsService.StatusChanged -= OnDatabaseStatusChanged;
        }

        private void OnSessionArchived(SessionRecord record)
        {
            history.Refresh();
        }

        private void OnDatabaseStatusChanged(SessionRecord record)
        {
            history.Refresh();
        }

        private void Update()
        {
            hud.Refresh();
            controls.Refresh();
            udpPanel?.Refresh();

            bool overlayFree = !dialog.IsOpen && !replay.IsOpen;

            analysisButton.interactable = repository.Sessions.Count > 0
                                          && session.State != SessionState.Running
                                          && overlayFree;

            retryButton.interactable = resultsService != null
                                       && resultsService.HasFailedSessions
                                       && !resultsService.IsSaving
                                       && overlayFree;

            exportButton.interactable = repository.Sessions.Count > 0 && overlayFree;
            openReportButton.interactable = lastReport != null && lastReport.Success && overlayFree;
            openFolderButton.interactable = overlayFree;

            replay.Tick(Time.deltaTime);
        }

        private void OnExportClicked()
        {
            lastReport = ReportExporter.Export(repository.Latest);

            if (lastReport.Success)
            {
                SetReportStatus(
                    $"REPORT SAVED for {lastReport.SessionId} (CSV + HTML)\n" +
                    $"{Path.GetDirectoryName(lastReport.CsvPath)}\n{Path.GetFileName(lastReport.CsvPath)}",
                    new Color(0.4f, 0.95f, 0.5f));
            }
            else
            {
                SetReportStatus(lastReport.Message, new Color(1f, 0.45f, 0.45f));
            }
        }

        private void OpenInShell(string path, bool isFolder)
        {
            try
            {
                if (string.IsNullOrEmpty(path))
                {
                    SetReportStatus("Nothing to open yet. Click EXPORT first.", new Color(1f, 0.9f, 0.3f));
                    return;
                }

                if (isFolder)
                {
                    Directory.CreateDirectory(path);
                    path = path.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                }
                else if (!File.Exists(path))
                {
                    SetReportStatus("The report file was not found. Click EXPORT again.", new Color(1f, 0.45f, 0.45f));
                    return;
                }

                Application.OpenURL(new Uri(path).AbsoluteUri);
            }
            catch (Exception ex)
            {
                SetReportStatus("Could not open it: " + ex.Message, new Color(1f, 0.45f, 0.45f));
            }
        }

        private void SetReportStatus(string message, Color color)
        {
            reportStatusText.text = message;
            reportStatusText.color = color;
        }
    }
}