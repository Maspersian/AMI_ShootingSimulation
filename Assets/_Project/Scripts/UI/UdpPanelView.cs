using System.Collections.Generic;
using System.Text;
using AMI.Networking;
using UnityEngine;
using UnityEngine.UI;

namespace AMI.UI
{
    /// <summary>Right-side panel: listener status, per-port counters, latest messages and a main-thread heartbeat.</summary>
    public class UdpPanelView
    {
        private static readonly char[] SpinnerChars = { '|', '/', '-', '\\' };

        private readonly UdpListenerService service;
        private readonly Text statusText;
        private readonly Text countersText;
        private readonly Text heartbeatText;
        private readonly Text messagesText;
        private readonly Button startButton;
        private readonly Button stopButton;
        private readonly StringBuilder builder = new StringBuilder();
        private readonly List<UdpPortStatus> portStatuses = new List<UdpPortStatus>();

        private float nextTextRefresh;
        private float windowStart;
        private float windowMaxFrame;
        private int windowFrames;
        private float shownMaxFrame;
        private float shownFps;
        private int spinnerIndex;

        public UdpPanelView(Transform canvasRoot, UdpListenerService service)
        {
            this.service = service;

            Vector2 topRight = new Vector2(1f, 1f);
            Vector2 topLeft = new Vector2(0f, 1f);
            Vector2 bottomLeft = new Vector2(0f, 0f);

            RectTransform panel = UiFactory.CreatePanel(canvasRoot, "UdpPanel", new Color(0f, 0f, 0f, 0.45f), false);
            UiFactory.SetRect(panel, topRight, topRight, new Vector2(-20f, -570f), new Vector2(640f, 304f));

            statusText = UiFactory.CreateText(panel, "UdpStatus", string.Empty, 20, TextAnchor.UpperLeft, Color.white);
            statusText.fontStyle = FontStyle.Bold;
            UiFactory.SetRect(statusText.rectTransform, topLeft, topLeft, new Vector2(20f, -8f), new Vector2(600f, 28f));

            countersText = UiFactory.CreateText(panel, "UdpCounters", string.Empty, 18, TextAnchor.UpperLeft, Color.white);
            UiFactory.SetRect(countersText.rectTransform, topLeft, topLeft, new Vector2(20f, -36f), new Vector2(600f, 66f));

            heartbeatText = UiFactory.CreateText(panel, "UdpHeartbeat", string.Empty, 18, TextAnchor.UpperLeft,
                                                 new Color(0.5f, 0.9f, 1f));
            UiFactory.SetRect(heartbeatText.rectTransform, topLeft, topLeft, new Vector2(20f, -102f), new Vector2(600f, 24f));

            messagesText = UiFactory.CreateText(panel, "UdpMessages", string.Empty, 18, TextAnchor.UpperLeft, Color.white);
            UiFactory.SetRect(messagesText.rectTransform, topLeft, topLeft, new Vector2(20f, -128f), new Vector2(600f, 110f));

            startButton = UiFactory.CreateButton(panel, "UdpStartButton", "START UDP", new Vector2(200f, 48f),
                () => service.StartListening());
            UiFactory.SetRect(startButton.GetComponent<RectTransform>(), bottomLeft, bottomLeft,
                new Vector2(20f, 8f), new Vector2(200f, 48f));

            stopButton = UiFactory.CreateButton(panel, "UdpStopButton", "STOP UDP", new Vector2(200f, 48f),
                () => service.StopListening());
            UiFactory.SetRect(stopButton.GetComponent<RectTransform>(), bottomLeft, bottomLeft,
                new Vector2(240f, 8f), new Vector2(200f, 48f));
        }

        public void Refresh()
        {
            float now = Time.unscaledTime;
            float frame = Time.unscaledDeltaTime;

            windowFrames++;
            if (frame > windowMaxFrame) windowMaxFrame = frame;
            if (now - windowStart >= 1f)
            {
                shownMaxFrame = windowMaxFrame;
                shownFps = windowFrames / Mathf.Max(0.001f, now - windowStart);
                windowMaxFrame = 0f;
                windowFrames = 0;
                windowStart = now;
            }

            startButton.interactable = !service.IsRunning;
            stopButton.interactable = service.IsRunning;

            if (now < nextTextRefresh) return;
            nextTextRefresh = now + 0.1f;

            UpdateStatus();
            UpdateCounters();
            UpdateHeartbeat();
            UpdateMessages();
        }

        private void UpdateStatus()
        {
            if (service.IsRunning)
            {
                statusText.color = new Color(0.4f, 0.95f, 0.5f);
                string text = $"UDP LISTENER: RUNNING on {service.BindAddress}   queue {service.QueuedMessages}";
                if (service.DroppedMessages > 0) text += $"   dropped {service.DroppedMessages}";
                statusText.text = text;
            }
            else
            {
                statusText.color = new Color(0.75f, 0.75f, 0.75f);
                statusText.text = "UDP LISTENER: STOPPED";
            }
        }

        private void UpdateCounters()
        {
            service.GetPortStatuses(portStatuses);

            builder.Clear();
            if (portStatuses.Count == 0)
            {
                builder.Append("No ports open");
            }

            int shown = portStatuses.Count > 3 ? 2 : portStatuses.Count;
            for (int i = 0; i < shown; i++)
            {
                UdpPortStatus p = portStatuses[i];
                builder.AppendLine($"port {p.Port}:  ok {p.Valid}   bad {p.Malformed}   err {p.Errors}   {Shorten(p.Status)}");
            }
            if (portStatuses.Count > 3)
            {
                builder.Append($"... and {portStatuses.Count - 2} more ports");
            }

            countersText.text = builder.ToString();
        }

        private void UpdateHeartbeat()
        {
            spinnerIndex = (spinnerIndex + 1) % SpinnerChars.Length;
            heartbeatText.text =
                $"MAIN THREAD {SpinnerChars[spinnerIndex]}  frame {Time.frameCount}   {shownFps:F0} fps   " +
                $"slowest frame {shownMaxFrame * 1000f:F0} ms (last 1 s)";
        }

        private void UpdateMessages()
        {
            builder.Clear();
            builder.AppendLine("LATEST MESSAGES (newest first)");

            IReadOnlyList<UdpMessage> recent = service.Recent;
            if (recent.Count == 0)
            {
                builder.Append("none yet");
            }

            for (int i = 0; i < recent.Count; i++)
            {
                UdpMessage m = recent[i];
                if (m.IsValid)
                {
                    builder.AppendLine($"[{m.Port}] {m.Command}: {UdpMessageParser.Printable(m.Payload, 40)}");
                }
                else
                {
                    builder.AppendLine($"<color=#FF7070>[{m.Port}] BAD ({m.Error}) {UdpMessageParser.Printable(m.Raw, 24)}</color>");
                }
            }

            messagesText.text = builder.ToString();
        }

        private static string Shorten(string text)
        {
            return text.Length > 28 ? text.Substring(0, 28) + "..." : text;
        }
    }
}