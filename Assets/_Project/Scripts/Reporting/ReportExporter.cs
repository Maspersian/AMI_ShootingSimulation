using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using AMI.Analysis;
using AMI.Recording;
using UnityEngine;

namespace AMI.Reporting
{
    /// <summary>Outcome of an export, for the UI.</summary>
    public sealed class ReportResult
    {
        public bool Success { get; }
        public string SessionId { get; }
        public string CsvPath { get; }
        public string HtmlPath { get; }
        public string Message { get; }

        private ReportResult(bool success, string sessionId, string csvPath, string htmlPath, string message)
        {
            Success = success;
            SessionId = sessionId;
            CsvPath = csvPath;
            HtmlPath = htmlPath;
            Message = message;
        }

        public static ReportResult Ok(string sessionId, string csvPath, string htmlPath)
        {
            return new ReportResult(true, sessionId, csvPath, htmlPath, string.Empty);
        }

        public static ReportResult Fail(string message)
        {
            return new ReportResult(false, string.Empty, string.Empty, string.Empty, message);
        }
    }

    /// <summary>Creates a CSV (editable) and an HTML (printable) report from one archived session.</summary>
    public static class ReportExporter
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private const string Css =
            "body{font-family:Arial,Helvetica,sans-serif;font-size:12px;color:#111;margin:20px;}" +
            "h1{font-size:20px;margin:0 0 10px;}" +
            "h2{font-size:15px;margin:18px 0 6px;border-bottom:2px solid #444;padding-bottom:3px;}" +
            "table{border-collapse:collapse;width:100%;}" +
            "th,td{border:1px solid #999;padding:4px 6px;text-align:left;vertical-align:top;}" +
            "table.kv th{width:240px;background:#eee;}" +
            "table.shots th{background:#ddd;}" +
            "tr.miss td{color:#a00;}" +
            ".note{color:#555;margin:4px 0;}" +
            "button{padding:6px 14px;font-size:13px;margin-bottom:8px;}" +
            "@page{size:A4 landscape;margin:10mm;}" +
            "@media print{.noprint{display:none;}body{margin:0;}}";

        private sealed class ReportData
        {
            public string Title;
            public string ShotNote;
            public string[] ShotHeaders;
            public readonly List<KeyValuePair<string, string>> Details = new List<KeyValuePair<string, string>>();
            public readonly List<string[]> ShotRows = new List<string[]>();
            public readonly List<KeyValuePair<string, string>> Analysis = new List<KeyValuePair<string, string>>();
        }

        /// <summary>Folder that receives the reports: Documents\AMI Shooting Simulation Reports.</summary>
        public static string ReportFolder
        {
            get
            {
                string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                string root = string.IsNullOrEmpty(documents) ? Application.persistentDataPath : documents;
                return Path.Combine(root, "AMI Shooting Simulation Reports");
            }
        }

        public static ReportResult Export(SessionRecord record)
        {
            if (record == null) return ReportResult.Fail("There is no completed session to export yet.");

            try
            {
                string folder = ReportFolder;
                Directory.CreateDirectory(folder);

                ReportData data = BuildData(record);
                string baseName = "AMI_Report_" + record.SessionId + "_" + record.StartedAt.ToString("yyyyMMdd_HHmmss", Inv);
                string csvPath = Path.Combine(folder, baseName + ".csv");
                string htmlPath = Path.Combine(folder, baseName + ".html");

                // UTF-8 with a byte-order mark so Excel reads the CSV correctly.
                File.WriteAllText(csvPath, RenderCsv(data), new UTF8Encoding(true));
                File.WriteAllText(htmlPath, RenderHtml(data), new UTF8Encoding(false));

                Debug.Log($"[Report] Saved {csvPath} (+ .html)");
                return ReportResult.Ok(record.SessionId, csvPath, htmlPath);
            }
            catch (IOException ex)
            {
                return ReportResult.Fail("Could not write the report. If it is open in Excel or a browser, close it and try again. (" + ex.Message + ")");
            }
            catch (Exception ex)
            {
                return ReportResult.Fail("Could not create the report: " + ex.Message);
            }
        }

        // ---------- data ----------

        private static ReportData BuildData(SessionRecord r)
        {
            ReportData d = new ReportData { Title = "AMI Shooting Simulation - Session Report" };

            int pointsSum = 0;
            int hits = 0;
            foreach (ShotRecord s in r.Shots)
            {
                pointsSum += s.Points;
                if (s.IsHit) hits++;
            }

            string scoreCheck = (pointsSum == r.TotalScore && r.Shots.Count == r.ShotCount)
                ? "OK (the shot points add up to the total score)"
                : $"MISMATCH (shots add up to {pointsSum}, total score is {r.TotalScore})";

            string database = r.DatabaseStatus.ToString();
            if (!string.IsNullOrEmpty(r.DatabaseMessage)) database += " - " + r.DatabaseMessage;

            Add(d.Details, "Report generated", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", Inv));
            Add(d.Details, "Application", Application.productName + " " + Application.version);
            Add(d.Details, "Shooter ID", r.ShooterId);
            Add(d.Details, "Shooter name", r.ShooterName);
            Add(d.Details, "Session ID", r.SessionId);
            Add(d.Details, "Scenario", r.ScenarioName);
            Add(d.Details, "Scenario description", r.ScenarioDescription);
            Add(d.Details, "Target (zones and points)", r.TargetDescription);
            Add(d.Details, "Distance to target (m)", F(r.TargetDistanceMeters, 1));
            Add(d.Details, "Session date (local time)", r.StartedAt.ToString("yyyy-MM-dd HH:mm:ss", Inv));
            Add(d.Details, "Session duration (s)", F(r.DurationSeconds, 1));
            Add(d.Details, "Time limit (s)", F(r.ConfiguredDurationSeconds, 0));
            Add(d.Details, "Maximum shots", r.MaxShots.ToString(Inv));
            Add(d.Details, "Completion status", r.CompletionStatus);
            Add(d.Details, "End reason", r.EndReason.ToString());
            Add(d.Details, "Total score", r.TotalScore.ToString(Inv));
            Add(d.Details, "Shot count", r.ShotCount.ToString(Inv));
            Add(d.Details, "Hits", hits.ToString(Inv));
            Add(d.Details, "Misses", (r.Shots.Count - hits).ToString(Inv));
            Add(d.Details, "Score check", scoreCheck);
            Add(d.Details, "Database save status", database);

            d.ShotNote = "Impact position is measured from the target center in meters (X positive = right, Y positive = up). " +
                         "Mouse position is in screen pixels. Time is seconds since the session started.";
            d.ShotHeaders = new[]
            {
                "Shot order", "Shot ID", "Time (s)", "Since previous (s)", "Mouse X (px)", "Mouse Y (px)",
                "Impact X (m)", "Impact Y (m)", "Distance from center (m)", "Zone", "Result", "Points"
            };

            float previous = 0f;
            foreach (ShotRecord s in r.Shots)
            {
                float interval = s.ElapsedSeconds - previous;
                previous = s.ElapsedSeconds;

                d.ShotRows.Add(new[]
                {
                    s.ShotOrder.ToString(Inv),
                    s.ShotId,
                    F(s.ElapsedSeconds, 2),
                    F(interval, 2),
                    F(s.MouseScreenPosition.x, 0),
                    F(s.MouseScreenPosition.y, 0),
                    F(s.ImpactOffsetFromCenter.x, 3),
                    F(s.ImpactOffsetFromCenter.y, 3),
                    F(s.DistanceFromCenter, 3),
                    s.ZoneName,
                    s.IsHit ? "HIT" : "MISS",
                    s.Points.ToString(Inv)
                });
            }

            SessionAnalysis a = SessionAnalyzer.Analyze(r);
            if (!a.HasShots)
            {
                Add(d.Analysis, "Note", "No shots were fired in this session.");
            }
            else
            {
                Add(d.Analysis, "Hit rate (%)", F(a.HitRatePercent, 0));
                Add(d.Analysis, "Average score per shot", F(a.AverageScore, 2));
                Add(d.Analysis, "Best shot (points)", a.BestPoints.ToString(Inv));
                Add(d.Analysis, "Worst shot (points)", a.WorstPoints.ToString(Inv));
                Add(d.Analysis, "First shot at (s)", F(a.FirstShotSeconds, 1));
                Add(d.Analysis, "Last shot at (s)", F(a.LastShotSeconds, 1));
                Add(d.Analysis, "Average interval between shots (s)", F(a.AverageIntervalSeconds, 1));
                Add(d.Analysis, "Average distance from center (m)", F(a.AverageDistanceFromCenter, 2));
                Add(d.Analysis, "Group center X (m)", F(a.GroupCenter.x, 3));
                Add(d.Analysis, "Group center Y (m)", F(a.GroupCenter.y, 3));
                Add(d.Analysis, "Group spread (m)", F(a.GroupSpread, 3));
            }

            return d;
        }

        private static void Add(List<KeyValuePair<string, string>> list, string key, string value)
        {
            list.Add(new KeyValuePair<string, string>(key, value ?? string.Empty));
        }

        private static string F(float value, int decimals)
        {
            return value.ToString("F" + decimals, Inv);
        }

        // ---------- CSV ----------

        private static string RenderCsv(ReportData d)
        {
            StringBuilder sb = new StringBuilder(2048);

            Row(sb, d.Title);
            Row(sb);
            Row(sb, "SESSION DETAILS");
            Row(sb, "Field", "Value");
            foreach (KeyValuePair<string, string> kv in d.Details) Row(sb, kv.Key, Guard(kv.Value));

            Row(sb);
            Row(sb, "SHOTS");
            Row(sb, d.ShotNote);
            Row(sb, d.ShotHeaders);
            foreach (string[] cells in d.ShotRows) Row(sb, cells);
            if (d.ShotRows.Count == 0) Row(sb, "No shots recorded");

            Row(sb);
            Row(sb, "ANALYSIS");
            Row(sb, "Measure", "Value");
            foreach (KeyValuePair<string, string> kv in d.Analysis) Row(sb, kv.Key, kv.Value);

            return sb.ToString();
        }

        private static void Row(StringBuilder sb, params string[] cells)
        {
            for (int i = 0; i < cells.Length; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(CsvEscape(cells[i]));
            }
            sb.Append("\r\n");
        }

        private static string CsvEscape(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) < 0) return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        /// <summary>Stops free text from being run as a formula when the CSV is opened in Excel.</summary>
        private static string Guard(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            char c = value[0];
            return (c == '=' || c == '+' || c == '-' || c == '@' || c == '\t' || c == '\r') ? "'" + value : value;
        }

        // ---------- HTML (printable) ----------

        private static string RenderHtml(ReportData d)
        {
            StringBuilder sb = new StringBuilder(4096);

            sb.Append("<!DOCTYPE html><html lang=\"en\"><head><meta charset=\"utf-8\"><title>")
              .Append(H(d.Title)).Append("</title><style>").Append(Css).Append("</style></head><body>");
            sb.Append("<h1>").Append(H(d.Title)).Append("</h1>");
            sb.Append("<button class=\"noprint\" onclick=\"window.print()\">Print / Save as PDF</button>");

            sb.Append("<h2>Session details</h2><table class=\"kv\">");
            AppendPairs(sb, d.Details);
            sb.Append("</table>");

            sb.Append("<h2>Shots</h2><p class=\"note\">").Append(H(d.ShotNote)).Append("</p>");
            sb.Append("<table class=\"shots\"><thead><tr>");
            foreach (string header in d.ShotHeaders) sb.Append("<th>").Append(H(header)).Append("</th>");
            sb.Append("</tr></thead><tbody>");
            foreach (string[] cells in d.ShotRows)
            {
                bool miss = cells[10] == "MISS";
                sb.Append(miss ? "<tr class=\"miss\">" : "<tr>");
                foreach (string cell in cells) sb.Append("<td>").Append(H(cell)).Append("</td>");
                sb.Append("</tr>");
            }
            if (d.ShotRows.Count == 0)
            {
                sb.Append("<tr><td colspan=\"").Append(d.ShotHeaders.Length).Append("\">No shots recorded</td></tr>");
            }
            sb.Append("</tbody></table>");

            sb.Append("<h2>Analysis</h2><table class=\"kv\">");
            AppendPairs(sb, d.Analysis);
            sb.Append("</table>");

            sb.Append("</body></html>");
            return sb.ToString();
        }

        private static void AppendPairs(StringBuilder sb, List<KeyValuePair<string, string>> pairs)
        {
            foreach (KeyValuePair<string, string> kv in pairs)
            {
                sb.Append("<tr><th>").Append(H(kv.Key)).Append("</th><td>").Append(H(kv.Value)).Append("</td></tr>");
            }
        }

        private static string H(string value)
        {
            return WebUtility.HtmlEncode(value ?? string.Empty);
        }
    }
}