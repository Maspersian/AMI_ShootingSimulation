using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AMI.Analysis;
using AMI.Recording;
using AMI.Replay;
using AMI.Targets;
using AMI.Utilities;
using UnityEngine;
using UnityEngine.UI;

namespace AMI.UI
{
    /// <summary>Full-screen analysis and replay overlay. Reads archived sessions only.</summary>
    public class ReplayView
    {
        private const float AreaSize = 760f;
        private const float DisplayRadiusMeters = 1.3f;
        private const float ClampRadiusMeters = 1.25f;
        private const float PixelsPerMeter = (AreaSize * 0.5f) / DisplayRadiusMeters;
        private const float FlightSeconds = 0.4f;
        private const float MarkDiameter = 38f;

        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Color[] RingColors =
        {
            new Color(1f, 0.9f, 0.1f),     // innermost
            new Color(0.85f, 0.1f, 0.1f),
            new Color(0.15f, 0.25f, 0.9f),
            new Color(0.1f, 0.1f, 0.1f),
            new Color(0.95f, 0.95f, 0.95f) // outermost
        };
        private static readonly Color MarkColor = new Color(1f, 0f, 1f);
        private static readonly Color LatestColor = new Color(0f, 0.9f, 1f);
        private static readonly Color OffChartColor = new Color(0.6f, 0.6f, 0.6f);
        private static readonly Color LineColor = new Color(1f, 0.55f, 0f, 0.9f);

        private readonly SessionRepository repository;
        private readonly CircleTarget target;
        private readonly ReplayController controller = new ReplayController();
        private readonly GameObject root;
        private readonly RectTransform lineLayer;
        private readonly RectTransform markLayer;
        private readonly List<RectTransform> lines = new List<RectTransform>();
        private readonly List<Image> marks = new List<Image>();

        private Text headerText;
        private Text statsText;
        private Text shotsText;
        private Text statusText;
        private Text speedLabel;
        private Button prevButton;
        private Button nextButton;
        private Button replayButton;
        private Button stopButton;
        private Button showAllButton;

        private int sessionIndex = -1;
        private (int, int, bool, float, int) lastStatusKey = (-1, -1, false, -1f, -1);

        public bool IsOpen => root.activeSelf;

        public ReplayView(Transform canvasRoot, SessionRepository repository, CircleTarget target)
        {
            this.repository = repository;
            this.target = target;

            RectTransform background = UiFactory.CreatePanel(canvasRoot, "ReplayOverlay", new Color(0.05f, 0.06f, 0.1f, 1f), true);
            UiFactory.Stretch(background);
            root = background.gameObject;

            Text title = UiFactory.CreateText(background, "Title", "SHOT ANALYSIS & REPLAY", 44, TextAnchor.UpperLeft, Color.white);
            title.fontStyle = FontStyle.Bold;
            UiFactory.SetRect(title.rectTransform, TopLeft, TopLeft, new Vector2(40f, -25f), new Vector2(900f, 60f));

            // Target chart
            RectTransform area = UiFactory.CreatePanel(background, "TargetArea", new Color(0.18f, 0.2f, 0.26f, 1f), false);
            UiFactory.SetRect(area, TopLeft, Center, new Vector2(420f, -480f), new Vector2(AreaSize, AreaSize));

            if (target != null)
            {
                var zones = target.Zones;
                for (int i = zones.Count - 1; i >= 0; i--)
                {
                    float diameter = zones[i].outerRadius * 2f * PixelsPerMeter;
                    CreateCircle(area, "Ring_" + zones[i].name, diameter, RingColors[Mathf.Min(i, RingColors.Length - 1)]);
                }
            }

            lineLayer = CreateLayer(area, "Trajectories");
            markLayer = CreateLayer(area, "ImpactMarks");

            // Text panels
            headerText = CreateInfoText(background, "Header", 22, new Vector2(880f, -100f), new Vector2(1000f, 90f));
            statsText = CreateInfoText(background, "Stats", 24, new Vector2(880f, -200f), new Vector2(1000f, 200f));
            shotsText = CreateInfoText(background, "ShotLog", 22, new Vector2(880f, -420f), new Vector2(1000f, 440f));

            statusText = UiFactory.CreateText(background, "Status", string.Empty, 26, TextAnchor.MiddleCenter, Color.white);
            UiFactory.SetRect(statusText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                              new Vector2(0f, 125f), new Vector2(1800f, 80f));

            BuildButtonBar(background);
            root.SetActive(false);
        }

        public void Open()
        {
            var sessions = repository.Sessions;
            if (sessions.Count == 0) return;

            root.SetActive(true);
            root.transform.SetAsLastSibling();
            LoadSession(sessions.Count - 1);
        }

        public void Close()
        {
            controller.Stop();
            root.SetActive(false);
        }

        public void Tick(float deltaTime)
        {
            if (!IsOpen) return;
            controller.Tick(deltaTime);
            UpdateTarget();
            UpdateStatus();
            UpdateButtons();
        }

        private void BuildButtonBar(Transform parent)
        {
            GameObject bar = new GameObject("ReplayControlBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            bar.transform.SetParent(parent, false);
            UiFactory.SetRect(bar.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                              new Vector2(0f, 30f), new Vector2(1500f, 90f));

            HorizontalLayoutGroup layout = bar.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 15f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            prevButton = UiFactory.CreateButton(bar.transform, "PrevButton", "PREV SESSION", new Vector2(230f, 70f),
                () => ShowSession(sessionIndex - 1));
            nextButton = UiFactory.CreateButton(bar.transform, "NextButton", "NEXT SESSION", new Vector2(230f, 70f),
                () => ShowSession(sessionIndex + 1));
            replayButton = UiFactory.CreateButton(bar.transform, "ReplayButton", "REPLAY", new Vector2(180f, 70f),
                () => controller.Play());
            stopButton = UiFactory.CreateButton(bar.transform, "StopButton", "STOP", new Vector2(180f, 70f),
                () => controller.Stop());
            Button speedButton = UiFactory.CreateButton(bar.transform, "SpeedButton", "SPEED 1x", new Vector2(180f, 70f),
                OnSpeedClicked);
            speedLabel = speedButton.GetComponentInChildren<Text>();
            showAllButton = UiFactory.CreateButton(bar.transform, "ShowAllButton", "SHOW ALL", new Vector2(180f, 70f),
                () => controller.ShowAll());
            UiFactory.CreateButton(bar.transform, "CloseButton", "CLOSE", new Vector2(180f, 70f), Close);
        }

        private void OnSpeedClicked()
        {
            controller.CycleSpeed();
            speedLabel.text = $"SPEED {controller.Speed:0}x";
        }

        private void ShowSession(int index)
        {
            if (index < 0 || index >= repository.Sessions.Count) return;
            LoadSession(index);
        }

        private void LoadSession(int index)
        {
            sessionIndex = index;
            SessionRecord r = repository.Sessions[index];
            controller.Load(r);

            string started = r.StartedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            headerText.text =
                $"{r.SessionId}    {r.ShooterName} ({r.ShooterId})\n" +
                $"{r.ScenarioName}  |  {started}  |  {r.CompletionStatus} ({r.EndReason})  |  duration {r.DurationSeconds:F1} s";
            statsText.text = SessionAnalyzer.Analyze(r).ToText();
            shotsText.text = BuildShotTable(r);
            lastStatusKey = (-1, -1, false, -1f, -1);
        }

        private static string BuildShotTable(SessionRecord r)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("SHOT LOG   (order | time | since previous | zone | points | impact x, y in m)");
            if (r.Shots.Count == 0)
            {
                sb.Append("No shots recorded");
                return sb.ToString();
            }

            float previous = 0f;
            for (int i = 0; i < r.Shots.Count; i++)
            {
                ShotRecord s = r.Shots[i];
                float interval = s.ElapsedSeconds - previous;
                previous = s.ElapsedSeconds;
                string offChart = s.ImpactOffsetFromCenter.magnitude > ClampRadiusMeters ? "  (off chart)" : string.Empty;
                sb.AppendLine(
                    $"#{s.ShotOrder:00} | {s.ElapsedSeconds:F1} s | +{interval:F1} s | {s.ZoneName} | {s.Points} pts | " +
                    $"({s.ImpactOffsetFromCenter.x:+0.00;-0.00;0.00}, {s.ImpactOffsetFromCenter.y:+0.00;-0.00;0.00}){offChart}");
            }
            return sb.ToString();
        }

        private void UpdateTarget()
        {
            SessionRecord session = controller.Session;
            int total = session != null ? session.Shots.Count : 0;
            EnsurePool(total);

            int latest = controller.IsPlaying ? controller.VisibleShotCount - 1 : -1;

            for (int i = 0; i < lines.Count; i++)
            {
                bool visible = session != null && i < total && i < controller.VisibleShotCount;
                if (!visible)
                {
                    lines[i].gameObject.SetActive(false);
                    marks[i].gameObject.SetActive(false);
                    continue;
                }

                ShotRecord shot = session.Shots[i];
                float progress = 1f;
                if (controller.IsPlaying)
                {
                    progress = Mathf.Clamp01((controller.PlaybackTime - shot.ElapsedSeconds) / FlightSeconds);
                }

                Vector2 start = ToPanel(StartOffset(shot), out _);
                Vector2 end = ToPanel(shot.ImpactOffsetFromCenter, out bool clamped);
                Vector2 tip = Vector2.Lerp(start, end, progress);

                PlaceLine(lines[i], start, tip, 4f);
                lines[i].gameObject.SetActive(true);

                bool landed = progress >= 1f;
                Image mark = marks[i];
                mark.gameObject.SetActive(landed);
                if (!landed) continue;

                bool isLatest = i == latest;
                mark.rectTransform.anchoredPosition = end;
                mark.rectTransform.localScale = isLatest ? new Vector3(1.4f, 1.4f, 1f) : Vector3.one;
                mark.color = clamped ? OffChartColor : (isLatest ? LatestColor : MarkColor);
            }
        }

        private void UpdateStatus()
        {
            SessionRecord r = controller.Session;
            int tenths = Mathf.RoundToInt(controller.PlaybackTime * 10f);
            var key = (tenths, controller.VisibleShotCount, controller.IsPlaying, controller.Speed, sessionIndex);
            if (key.Equals(lastStatusKey)) return;
            lastStatusKey = key;

            if (r == null)
            {
                statusText.text = "No completed session to show.";
                return;
            }

            string mode = controller.IsPlaying
                ? "REPLAYING"
                : (controller.VisibleShotCount >= r.Shots.Count ? "ALL SHOTS SHOWN" : "STOPPED");

            string latest = "Latest shot: none yet";
            if (controller.VisibleShotCount > 0)
            {
                ShotRecord s = r.Shots[controller.VisibleShotCount - 1];
                latest = $"Latest shot: #{s.ShotOrder:00} at {s.ElapsedSeconds:F1} s - {s.ZoneName}, {s.Points} pts";
            }

            float shownTime = Mathf.Min(controller.PlaybackTime, r.DurationSeconds);
            statusText.text =
                $"Session {sessionIndex + 1} of {repository.Sessions.Count}  |  {mode}  |  " +
                $"t = {shownTime:F1} / {r.DurationSeconds:F1} s  |  speed {controller.Speed:0}x\n{latest}";
        }

        private void UpdateButtons()
        {
            bool hasShots = controller.Session != null && controller.Session.Shots.Count > 0;
            prevButton.interactable = sessionIndex > 0;
            nextButton.interactable = sessionIndex < repository.Sessions.Count - 1;
            replayButton.interactable = hasShots;
            stopButton.interactable = controller.IsPlaying;
            showAllButton.interactable = hasShots;
        }

        private Vector2 StartOffset(ShotRecord shot)
        {
            if (target == null) return Vector2.zero;
            Vector3 local = target.transform.InverseTransformPoint(shot.TrajectoryStart);
            return new Vector2(local.x, local.y);
        }

        private static Vector2 ToPanel(Vector2 offsetMeters, out bool clamped)
        {
            float length = offsetMeters.magnitude;
            clamped = length > ClampRadiusMeters;
            if (clamped) offsetMeters = offsetMeters / length * ClampRadiusMeters;
            return offsetMeters * PixelsPerMeter;
        }

        private static void PlaceLine(RectTransform line, Vector2 a, Vector2 b, float thickness)
        {
            Vector2 d = b - a;
            line.anchoredPosition = (a + b) * 0.5f;
            line.sizeDelta = new Vector2(Mathf.Max(d.magnitude, 0.01f), thickness);
            line.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        private void EnsurePool(int count)
        {
            while (lines.Count < count)
            {
                int n = lines.Count + 1;

                GameObject lineObject = new GameObject($"Line_{n:00}", typeof(RectTransform), typeof(Image));
                lineObject.transform.SetParent(lineLayer, false);
                Image lineImage = lineObject.GetComponent<Image>();
                lineImage.color = LineColor;
                lineImage.raycastTarget = false;
                RectTransform lineRect = lineObject.GetComponent<RectTransform>();
                UiFactory.SetRect(lineRect, Center, Center, Vector2.zero, new Vector2(10f, 4f));
                lineObject.SetActive(false);
                lines.Add(lineRect);

                Image mark = CreateCircle(markLayer, $"Mark_{n:00}", MarkDiameter, MarkColor);
                Text number = UiFactory.CreateText(mark.transform, "Number", n.ToString(), 22, TextAnchor.MiddleCenter, Color.black);
                number.fontStyle = FontStyle.Bold;
                UiFactory.Stretch(number.rectTransform);
                mark.gameObject.SetActive(false);
                marks.Add(mark);
            }
        }

        private static Text CreateInfoText(Transform parent, string name, int fontSize, Vector2 position, Vector2 size)
        {
            Text text = UiFactory.CreateText(parent, name, string.Empty, fontSize, TextAnchor.UpperLeft, Color.white);
            UiFactory.SetRect(text.rectTransform, TopLeft, TopLeft, position, size);
            return text;
        }

        private static Image CreateCircle(Transform parent, string name, float diameter, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image image = go.GetComponent<Image>();
            image.sprite = ShapeSprites.Circle;
            image.color = color;
            image.raycastTarget = false;
            UiFactory.SetRect(go.GetComponent<RectTransform>(), Center, Center, Vector2.zero, new Vector2(diameter, diameter));
            return image;
        }

        private static RectTransform CreateLayer(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            UiFactory.Stretch(rect);
            return rect;
        }
    }
}