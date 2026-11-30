using System;
using System.Text;

namespace AMI.Networking
{
    /// <summary>One received datagram after parsing. Created on a background thread, read on the main thread.</summary>
    public sealed class UdpMessage
    {
        public int Port { get; }
        public string Sender { get; }
        public DateTime ReceivedAtUtc { get; }
        public bool IsValid { get; }
        public string Command { get; }
        public string Payload { get; }
        public string Raw { get; }
        public string Error { get; }

        public UdpMessage(int port, string sender, DateTime receivedAtUtc, bool isValid,
                          string command, string payload, string raw, string error)
        {
            Port = port;
            Sender = sender;
            ReceivedAtUtc = receivedAtUtc;
            IsValid = isValid;
            Command = command;
            Payload = payload;
            Raw = raw;
            Error = error;
        }
    }

    /// <summary>Pure parsing logic (no Unity APIs), safe to call from any thread.</summary>
    public static class UdpMessageParser
    {
        public const int MaxBytes = 1024;
        public const int MaxCommandLength = 32;

        private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(false, true);

        public static UdpMessage Parse(byte[] data, int port, string sender)
        {
            DateTime now = DateTime.UtcNow;

            if (data == null || data.Length == 0)
                return Bad(port, sender, now, string.Empty, "empty datagram");

            if (data.Length > MaxBytes)
                return Bad(port, sender, now, $"({data.Length} bytes)", $"too large ({data.Length} bytes)");

            string text;
            try
            {
                text = StrictUtf8.GetString(data);
            }
            catch (ArgumentException)
            {
                return Bad(port, sender, now, $"({data.Length} bytes)", "not valid UTF-8");
            }

            text = text.TrimEnd('\r', '\n', ' ', '\t');
            if (text.Length == 0)
                return Bad(port, sender, now, string.Empty, "empty message");

            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] < ' ' && text[i] != '\t')
                    return Bad(port, sender, now, Printable(text, 80), "control characters");
            }

            int bar = text.IndexOf('|');
            string command = bar >= 0 ? text.Substring(0, bar) : text;
            string payload = bar >= 0 ? text.Substring(bar + 1) : string.Empty;

            if (!IsValidCommand(command))
                return Bad(port, sender, now, Printable(text, 80), "invalid command name");

            return new UdpMessage(port, sender, now, true, command.ToUpperInvariant(), payload,
                                  Printable(text, 80), string.Empty);
        }

        /// <summary>Creates a message that represents a receive error (not a bad datagram).</summary>
        public static UdpMessage Failure(int port, string error)
        {
            return Bad(port, string.Empty, DateTime.UtcNow, string.Empty, error);
        }

        /// <summary>Text that is safe to show in the UI: control characters and angle brackets removed, length limited.</summary>
        public static string Printable(string text, int maxLength)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            StringBuilder sb = new StringBuilder(Math.Min(text.Length, maxLength + 3));
            for (int i = 0; i < text.Length && sb.Length < maxLength; i++)
            {
                char c = text[i];
                if (c < ' ') c = '?';
                else if (c == '<') c = '(';
                else if (c == '>') c = ')';
                sb.Append(c);
            }
            if (text.Length > maxLength) sb.Append("...");
            return sb.ToString();
        }

        private static UdpMessage Bad(int port, string sender, DateTime when, string raw, string error)
        {
            return new UdpMessage(port, sender, when, false, string.Empty, string.Empty, raw, error);
        }

        private static bool IsValidCommand(string command)
        {
            if (command.Length == 0 || command.Length > MaxCommandLength) return false;
            if (!IsAsciiLetter(command[0])) return false;

            for (int i = 1; i < command.Length; i++)
            {
                char c = command[i];
                if (!IsAsciiLetter(c) && !(c >= '0' && c <= '9') && c != '_') return false;
            }
            return true;
        }

        private static bool IsAsciiLetter(char c)
        {
            return (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
        }
    }
}