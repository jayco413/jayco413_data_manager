using System;
using System.IO;
using System.Text.Json;
using Npgsql;

namespace JayCo413.DataManager.Tests
{
    /// <summary>
    /// Connection settings for the live PostgreSQL integration tests.
    /// </summary>
    /// <remarks>
    /// Nothing is hard-coded: the repository must not name any consumer's database. Each value comes from an
    /// environment variable or, failing that, from <c>postgresql-test.local.json</c> at the repository root, a
    /// git-ignored file each developer writes for their own development database. The password is read only from
    /// Windows Credential Manager. When any setting or the credential is missing, the integration tests report
    /// themselves skipped.
    /// </remarks>
    internal sealed class PostgreSqlIntegrationSettings
    {
        public const string HostVariable = "DATAMANAGER_POSTGRESQL_TEST_HOST";
        public const string PortVariable = "DATAMANAGER_POSTGRESQL_TEST_PORT";
        public const string DatabaseVariable = "DATAMANAGER_POSTGRESQL_TEST_DATABASE";
        public const string UsernameVariable = "DATAMANAGER_POSTGRESQL_TEST_USERNAME";
        public const string CredentialTargetVariable = "DATAMANAGER_POSTGRESQL_TEST_CREDENTIAL_TARGET";

        public const string LocalSettingsFileName = "postgresql-test.local.json";

        private const int DefaultPort = 5432;

        private readonly string _password;

        private PostgreSqlIntegrationSettings(string host, int port, string database, string username, string password)
        {
            Host = host;
            Port = port;
            Database = database;
            Username = username;
            _password = password;
        }

        public string Host { get; }

        public int Port { get; }

        public string Database { get; }

        public string Username { get; }

        /// <summary>
        /// Loads the settings, or returns <c>null</c> with a skip reason when no credential is available.
        /// </summary>
        public static PostgreSqlIntegrationSettings? TryLoad(out string skipReason)
        {
            JsonElement? local = ReadLocalSettings();
            string? host = Read(HostVariable, local, "host");
            string? database = Read(DatabaseVariable, local, "database");
            string? username = Read(UsernameVariable, local, "username");
            string? credentialTarget = Read(CredentialTargetVariable, local, "credentialTarget");
            if (host is null || database is null || username is null || credentialTarget is null)
            {
                skipReason =
                    "PostgreSQL integration test skipped: set host, database, username and credentialTarget in "
                    + $"{LocalSettingsFileName} at the repository root, or through the {HostVariable}, "
                    + $"{DatabaseVariable}, {UsernameVariable} and {CredentialTargetVariable} environment variables.";
                return null;
            }

            var password = WindowsCredentialReader.ReadGenericSecret(credentialTarget);
            if (string.IsNullOrEmpty(password))
            {
                skipReason =
                    $"PostgreSQL integration test skipped: Windows Credential Manager generic credential '{credentialTarget}' "
                    + "was not found.";
                return null;
            }

            var portText = Read(PortVariable, local, "port")
                ?? DefaultPort.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (!int.TryParse(portText, out var port))
            {
                throw new InvalidOperationException($"{PortVariable} must be an integer port number.");
            }

            skipReason = string.Empty;
            return new PostgreSqlIntegrationSettings(host, port, database, username, password);
        }

        /// <summary>
        /// Builds a connection string, optionally pinned to one schema through <c>search_path</c>.
        /// </summary>
        public string BuildConnectionString(string? searchPath = null)
        {
            var builder = new NpgsqlConnectionStringBuilder
            {
                Host = Host,
                Port = Port,
                Database = Database,
                Username = Username,
                Password = _password,
                SslMode = SslMode.Require,
                Timeout = 15,
                CommandTimeout = 60,
                Pooling = false,
                ApplicationName = "JayCo413.DataManager.Tests",
            };

            if (!string.IsNullOrEmpty(searchPath))
            {
                builder.SearchPath = searchPath;
            }

            return builder.ConnectionString;
        }

        private static string? Read(string variable, JsonElement? local, string property)
        {
            var value = Environment.GetEnvironmentVariable(variable);
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }

            if (local is { } settings
                && settings.TryGetProperty(property, out JsonElement element)
                && element.ValueKind is JsonValueKind.String or JsonValueKind.Number)
            {
                var text = element.ToString().Trim();
                return text.Length == 0 ? null : text;
            }

            return null;
        }

        private static JsonElement? ReadLocalSettings()
        {
            for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            {
                if (!File.Exists(Path.Combine(directory.FullName, "JayCo413.DataManager.slnx")))
                {
                    continue;
                }

                var path = Path.Combine(directory.FullName, LocalSettingsFileName);
                if (!File.Exists(path))
                {
                    return null;
                }

                using var document = JsonDocument.Parse(File.ReadAllText(path));
                return document.RootElement.Clone();
            }

            return null;
        }
    }
}
