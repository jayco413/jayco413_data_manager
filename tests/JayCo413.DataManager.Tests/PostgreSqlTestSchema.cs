using System;
using System.Text.RegularExpressions;
using Npgsql;

namespace JayCo413.DataManager.Tests
{
    /// <summary>
    /// A throwaway schema named <c>dm_test_&lt;guid&gt;</c>, created for one test and dropped with everything in it
    /// when disposed. Connections from <see cref="ConnectionString"/> resolve unqualified names inside it only.
    /// </summary>
    internal sealed class PostgreSqlTestSchema : IDisposable
    {
        private static readonly Regex OwnedSchemaName = new Regex("^dm_test_[0-9a-f]{32}$", RegexOptions.CultureInvariant);

        private readonly PostgreSqlIntegrationSettings _settings;
        private bool _disposed;

        private PostgreSqlTestSchema(PostgreSqlIntegrationSettings settings, string schemaName)
        {
            _settings = settings;
            SchemaName = schemaName;
            ConnectionString = settings.BuildConnectionString(schemaName);
        }

        public string SchemaName { get; }

        public string ConnectionString { get; }

        public static PostgreSqlTestSchema Create(PostgreSqlIntegrationSettings settings)
        {
            var schemaName = "dm_test_" + Guid.NewGuid().ToString("N");
            using (var connection = new NpgsqlConnection(settings.BuildConnectionString()))
            {
                connection.Open();
                using var command = connection.CreateCommand();
                command.CommandText = $"CREATE SCHEMA {schemaName}";
                command.ExecuteNonQuery();
            }

            return new PostgreSqlTestSchema(settings, schemaName);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            // Guard the only destructive statement the tests issue: it may drop nothing but a schema this class made.
            if (!OwnedSchemaName.IsMatch(SchemaName))
            {
                throw new InvalidOperationException($"Refusing to drop schema '{SchemaName}': not a test-owned schema.");
            }

            using var connection = new NpgsqlConnection(_settings.BuildConnectionString());
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = $"DROP SCHEMA IF EXISTS {SchemaName} CASCADE";
            command.ExecuteNonQuery();
        }
    }
}
