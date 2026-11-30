using System;
using System.Collections.Generic;
using System.IO;
using MySqlConnector;
using UnityEngine;

namespace AMI.Database
{
    [Serializable]
    public class DatabaseSettings
    {
        public string host = "127.0.0.1";
        public int port = 3306;
        public string database = "ami_shooting";
        public string user = "ami_app";
        public string password = string.Empty;

        // false = no TLS (fine for 127.0.0.1, traffic never leaves this PC).
        // Set to true for a remote database server.
        public bool useTls = false;
    }

    /// <summary>Loads database settings from StreamingAssets/db_config.json, then environment variables.</summary>
    public static class DatabaseConfig
    {
        public const string FileName = "db_config.json";
        private const string PlaceholderPassword = "PUT_YOUR_PASSWORD_HERE";

        public static string ConfigFilePath => Path.Combine(Application.streamingAssetsPath, FileName);

        public static DatabaseSettings Load(out string sourceDescription)
        {
            DatabaseSettings settings = new DatabaseSettings();
            List<string> sources = new List<string>();

            try
            {
                if (File.Exists(ConfigFilePath))
                {
                    JsonUtility.FromJsonOverwrite(File.ReadAllText(ConfigFilePath), settings);
                    sources.Add(FileName);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[DB] Could not read {FileName}: {ex.Message}");
            }

            bool fromEnvironment = false;
            fromEnvironment |= TryEnv("AMI_DB_HOST", v => settings.host = v);
            fromEnvironment |= TryEnv("AMI_DB_PORT", v => { if (int.TryParse(v, out int p)) settings.port = p; });
            fromEnvironment |= TryEnv("AMI_DB_NAME", v => settings.database = v);
            fromEnvironment |= TryEnv("AMI_DB_USER", v => settings.user = v);
            fromEnvironment |= TryEnv("AMI_DB_PASSWORD", v => settings.password = v);
            fromEnvironment |= TryEnv("AMI_DB_TLS", v => { if (bool.TryParse(v, out bool t)) settings.useTls = t; });
            if (fromEnvironment) sources.Add("environment variables");

            sourceDescription = sources.Count > 0 ? string.Join(" + ", sources) : "defaults only";
            return settings;
        }

        public static bool IsConfigured(DatabaseSettings s, out string problem)
        {
            if (string.IsNullOrWhiteSpace(s.host)) { problem = "host is empty"; return false; }
            if (s.port < 1 || s.port > 65535) { problem = "port must be between 1 and 65535"; return false; }
            if (string.IsNullOrWhiteSpace(s.database)) { problem = "database name is empty"; return false; }
            if (string.IsNullOrWhiteSpace(s.user)) { problem = "user is empty"; return false; }
            if (string.IsNullOrEmpty(s.password) || s.password == PlaceholderPassword)
            {
                problem = $"password is not set (edit {FileName} or set AMI_DB_PASSWORD)";
                return false;
            }

            problem = string.Empty;
            return true;
        }

        public static string BuildConnectionString(DatabaseSettings s)
        {
            MySqlConnectionStringBuilder builder = new MySqlConnectionStringBuilder
            {
                Server = s.host,
                Port = (uint)s.port,
                Database = s.database,
                UserID = s.user,
                Password = s.password,
                ConnectionTimeout = 5,
                DefaultCommandTimeout = 10,
                Pooling = false
            };

            string connectionString = builder.ConnectionString;

            // Unity's Mono runtime often fails the TLS handshake with MySQL's self-signed certificate.
            // For a local server, plain connections are fine. The RSA key retrieval option lets MySQL 8's
            // default login method (caching_sha2_password) work without TLS.
            if (!s.useTls)
            {
                connectionString += ";SSL Mode=None;AllowPublicKeyRetrieval=True";
            }

            return connectionString;
        }

        /// <summary>Safe text for logs. Never includes the password.</summary>
        public static string Describe(DatabaseSettings s)
        {
            return $"{s.host}:{s.port} / {s.database} as {s.user} (TLS {(s.useTls ? "on" : "off")})";
        }

        private static bool TryEnv(string name, Action<string> apply)
        {
            string value = Environment.GetEnvironmentVariable(name);
            if (string.IsNullOrWhiteSpace(value)) return false;
            apply(value);
            return true;
        }
    }
}