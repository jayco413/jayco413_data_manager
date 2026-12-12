using System.Data.Common;
using JayCo413.DataManager.GeneralDatabase;
using Microsoft.Data.Sqlite;

namespace JayCo413.DataManager.Sqlite
{
    /// <summary>
    /// DataManager provider implementation for SQLite.
    /// </summary>
    public sealed class SqliteDbProvider : DbProvider
    {
        /// <summary>
        /// The stable provider name used in configuration.
        /// </summary>
        public const string ProviderName = "Sqlite";

        /// <summary>
        /// The shared SQLite provider instance.
        /// </summary>
        public static readonly SqliteDbProvider Instance = new SqliteDbProvider();

        private SqliteDbProvider()
            : base(ProviderName, "SQLite")
        {
        }

        /// <inheritdoc />
        public override DbConnection CreateConnection(string connectionString)
        {
            return new SqliteConnection(connectionString);
        }

        /// <inheritdoc />
        public override string BuildEnsureMigrationHistoryTableSql(string historyTableName)
        {
            return $@"
CREATE TABLE IF NOT EXISTS {historyTableName} (
    FolderName TEXT NOT NULL,
    PartialName TEXT NOT NULL,
    AppliedOn TEXT NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%fZ','now')),
    PRIMARY KEY (FolderName, PartialName)
);";
        }

        /// <inheritdoc />
        public override string SelectLegacySqlVariant(string firstProviderSql, string secondProviderSql)
        {
            return secondProviderSql;
        }
    }
}
