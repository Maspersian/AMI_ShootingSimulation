using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;

namespace AMI.Networking
{
    /// <summary>Snapshot of one port's counters, for the UI.</summary>
    public readonly struct UdpPortStatus
    {
        public readonly int Port;
        public readonly string Status;
        public readonly long Valid;
        public readonly long Malformed;
        public readonly long Errors;

        public UdpPortStatus(int port, string status, long valid, long malformed, long errors)
        {
            Port = port;
            Status = status;
            Valid = valid;
            Malformed = malformed;
            Errors = errors;
        }
    }

    /// <summary>
    /// Listens on several UDP ports. One background thread per port blocks on the socket,
    /// parses the datagram and enqueues it. The main thread only drains the queue in Update().
    /// </summary>
    public class UdpListenerService : MonoBehaviour
    {
        private const int MaxQueuedMessages = 2000;
        private const int RecentCapacity = 4;
        private const string ConfigFileName = "udp_config.json";

        [Header("Listener")]
        [Tooltip("127.0.0.1 = this PC only. Use 0.0.0.0 to accept messages from other computers.")]
        [SerializeField] private string bindAddress = "127.0.0.1";
        [SerializeField] private int[] ports = { 5001, 5002, 5003 };
        [SerializeField] private bool startOnPlay = true;

        [Header("Behaviour")]
        [Tooltip("Keep receiving and updating when the window is not focused (needed while you run the demo script).")]
        [SerializeField] private bool runInBackground = true;
        [SerializeField] private int maxMessagesPerFrame = 200;
        [SerializeField] private bool logEveryMessage;

        [Serializable]
        private class UdpSettings
        {
            public string bindAddress;
            public int[] ports;
        }

        private sealed class PortListener
        {
            public int Port;
            public UdpClient Client;
            public Thread Thread;
            public volatile bool StopRequested;
            public long Valid;
            public long Malformed;
            public long Errors;
            public string Status = "Starting";
        }

        private readonly List<PortListener> listeners = new List<PortListener>();
        private readonly ConcurrentQueue<UdpMessage> queue = new ConcurrentQueue<UdpMessage>();
        private readonly List<UdpMessage> recent = new List<UdpMessage>();
        private long queuedCount;
        private long droppedCount;

        public bool IsRunning { get; private set; }
        public string BindAddress => bindAddress;
        public IReadOnlyList<UdpMessage> Recent => recent;
        public int QueuedMessages => (int)Interlocked.Read(ref queuedCount);
        public long DroppedMessages => Interlocked.Read(ref droppedCount);

        /// <summary>Raised on the main thread for every message taken from the queue.</summary>
        public event Action<UdpMessage> MessageReceived;
        public event Action<bool> RunningChanged;

        private void Awake()
        {
            if (runInBackground) Application.runInBackground = true;
            LoadConfigOverrides();
        }

        private void Start()
        {
            if (startOnPlay) StartListening();
        }

        private void OnDisable()
        {
            StopListening();
        }

        private void Update()
        {
            int processed = 0;
            while (processed < maxMessagesPerFrame && queue.TryDequeue(out UdpMessage message))
            {
                Interlocked.Decrement(ref queuedCount);
                processed++;

                recent.Insert(0, message);
                if (recent.Count > RecentCapacity) recent.RemoveAt(recent.Count - 1);

                if (logEveryMessage)
                {
                    Debug.Log(message.IsValid
                        ? $"[UDP:{message.Port}] {message.Command}: {message.Payload}"
                        : $"[UDP:{message.Port}] BAD: {message.Error} | {message.Raw}");
                }

                MessageReceived?.Invoke(message);
            }
        }

        /// <summary>Opens every configured port and starts one receive thread per port.</summary>
        public bool StartListening()
        {
            if (IsRunning) return false;

            if (!IPAddress.TryParse(bindAddress, out IPAddress address))
            {
                Debug.LogWarning($"[UDP] Invalid bind address '{bindAddress}', using 127.0.0.1");
                bindAddress = "127.0.0.1";
                address = IPAddress.Loopback;
            }

            listeners.Clear();
            recent.Clear();
            while (queue.TryDequeue(out _)) { }
            Interlocked.Exchange(ref queuedCount, 0);
            Interlocked.Exchange(ref droppedCount, 0);

            HashSet<int> seen = new HashSet<int>();
            List<int> bound = new List<int>();

            foreach (int port in ports ?? Array.Empty<int>())
            {
                if (port < 1 || port > 65535)
                {
                    Debug.LogWarning($"[UDP] Ignoring invalid port {port}");
                    continue;
                }
                if (!seen.Add(port)) continue;

                PortListener listener = new PortListener { Port = port };
                try
                {
                    UdpClient client = new UdpClient(new IPEndPoint(address, port));
                    listener.Client = client;
                    listener.Thread = new Thread(() => ReceiveLoop(listener, client))
                    {
                        IsBackground = true,
                        Name = "UDP-" + port
                    };
                    listener.Status = "Listening";
                    listener.Thread.Start();
                    bound.Add(port);
                }
                catch (Exception ex)
                {
                    listener.Client?.Close();
                    listener.Client = null;
                    listener.Thread = null;
                    listener.Status = "Bind failed: " + ex.Message;
                    Debug.LogWarning($"[UDP] Could not open port {port}: {ex.Message}");
                }
                listeners.Add(listener);
            }

            IsRunning = bound.Count > 0;
            if (IsRunning)
                Debug.Log($"[UDP] Listening on {bindAddress}, ports: {string.Join(", ", bound)}");
            else
                Debug.LogWarning("[UDP] No port could be opened.");

            RunningChanged?.Invoke(IsRunning);
            return IsRunning;
        }

        /// <summary>Closes all sockets. Receive threads end by themselves; the main thread never waits for them.</summary>
        public void StopListening()
        {
            if (listeners.Count == 0 && !IsRunning) return;

            foreach (PortListener listener in listeners)
            {
                listener.StopRequested = true;
                try { listener.Client?.Close(); } catch (Exception) { /* already closed */ }
                if (listener.Thread != null) listener.Status = "Stopped";
            }

            bool wasRunning = IsRunning;
            IsRunning = false;
            if (wasRunning)
            {
                Debug.Log("[UDP] Listener stopped.");
                RunningChanged?.Invoke(false);
            }
        }

        /// <summary>Fills the list with the current per-port counters.</summary>
        public void GetPortStatuses(List<UdpPortStatus> result)
        {
            result.Clear();
            foreach (PortListener l in listeners)
            {
                result.Add(new UdpPortStatus(l.Port, l.Status,
                    Interlocked.Read(ref l.Valid), Interlocked.Read(ref l.Malformed), Interlocked.Read(ref l.Errors)));
            }
        }

        // ----- background thread code below: no Unity APIs are called here -----

        private void ReceiveLoop(PortListener listener, UdpClient client)
        {
            IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);

            while (!listener.StopRequested)
            {
                try
                {
                    byte[] data = client.Receive(ref remote);
                    UdpMessage message = UdpMessageParser.Parse(data, listener.Port, remote.ToString());

                    if (message.IsValid) Interlocked.Increment(ref listener.Valid);
                    else Interlocked.Increment(ref listener.Malformed);

                    Enqueue(message);
                }
                catch (ObjectDisposedException)
                {
                    break; // socket closed by StopListening
                }
                catch (SocketException ex)
                {
                    if (listener.StopRequested) break;
                    ReportError(listener, ex.Message);
                }
                catch (Exception ex)
                {
                    if (listener.StopRequested) break;
                    ReportError(listener, ex.GetType().Name + ": " + ex.Message);
                }
            }
        }

        private void ReportError(PortListener listener, string error)
        {
            long count = Interlocked.Increment(ref listener.Errors);
            if (count <= 5)
            {
                Enqueue(UdpMessageParser.Failure(listener.Port, "receive error: " + error));
            }
            Thread.Sleep(100); // avoid a tight loop if the error repeats
        }

        private void Enqueue(UdpMessage message)
        {
            if (Interlocked.Increment(ref queuedCount) > MaxQueuedMessages)
            {
                Interlocked.Decrement(ref queuedCount);
                Interlocked.Increment(ref droppedCount);
                return;
            }
            queue.Enqueue(message);
        }

        // ----- main thread helpers -----

        private void LoadConfigOverrides()
        {
            string path = Path.Combine(Application.streamingAssetsPath, ConfigFileName);
            try
            {
                if (!File.Exists(path)) return;

                UdpSettings settings = JsonUtility.FromJson<UdpSettings>(File.ReadAllText(path));
                if (settings == null) return;

                if (!string.IsNullOrWhiteSpace(settings.bindAddress)) bindAddress = settings.bindAddress;
                if (settings.ports != null && settings.ports.Length > 0) ports = settings.ports;
                Debug.Log($"[UDP] Settings loaded from {ConfigFileName}: {bindAddress}, ports {string.Join(", ", ports)}");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[UDP] Could not read {ConfigFileName}: {ex.Message}. Using the Inspector values.");
            }
        }
    }
}