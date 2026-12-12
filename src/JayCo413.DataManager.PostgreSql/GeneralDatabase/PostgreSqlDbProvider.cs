using System.Data.Common;
using JayCo413.DataManager.GeneralDatabase;
using Npgsql;

namespace JayCo413.DataManager.PostgreSql
{
    /// <summary>
    /// DataManager provider implementation for PostgreSQL, using Npgsql.
    /// </summary>
    /// <remarks>
    /// Migration-history objects use lowercase <c>snake_case</c>: the base library's logical
    /// <c>DatabasePartialHistory</c> table becomes <c>database_partial_history</c> with columns
    /// <c>folder_name</c>, <c>partial_name</c> and <c>applied_date_time</c>. Unqualified names resolve through the
    /// connection's <c>search_path</c>, so the history table is created in the first schema on that path.
    /// </remarks>
    public sealed class PostgreSqlDbProvider : DbProvider
    {
        /// <summary>
        /// The stable provider name used in configuration.
        /// </summary>
        public const string ProviderName = "PostgreSql";

        /// <summary>
        /// The shared PostgreSQL provider instance.
        /// </summary>
        public static readonly PostgreSqlDbProvider Instance = new PostgreSqlDbProvider();

        private PostgreSqlDbProvider()
            : base(ProviderName, "PostgreSQL")
        {
        }

        /// <inheritdoc />
        public override DbConnection CreateConnection(string connectionString)
        {
            return new NpgsqlConnection(connectionString);
        }

        /// <inheritdoc />
        public override string BuildEnsureMigrationHistoryTableSql(string historyTableName)
        {
            var tableName = PostgreSqlIdentifier.ToSnakeCase(historyTableName);
            var primaryKeyName = PostgreSqlIdentifier.ToSnakeCase("pk_" + UnqualifiedName(tableName));

            return $@"
CREATE TABLE IF NOT EXISTS {tableName} (
    folder_name varchar(200) NOT NULL,
    partial_name varchar(260) NOT NULL,
    applied_date_time timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT {primaryKeyName} PRIMARY KEY (folder_name, partial_name)
);";
        }

        /// <inheritdoc />
        public override string BuildSelectExecutedPartialNamesSql(string historyTableName)
        {
            var tableName = PostgreSqlIdentifier.ToSnakeCase(historyTableName);
            return $"SELECT partial_name FROM {tableName} WHERE folder_name = @FolderName";
        }

        /// <inheritdoc />
        public override string BuildRecordPartialExecutionSql(string historyTableName)
        {
            var tableName = PostgreSqlIdentifier.ToSnakeCase(historyTableName);
            return $"INSERT INTO {tableName} (folder_name, partial_name) VALUES (@FolderName, @PartialName)";
        }

        private static string UnqualifiedName(string identifier)
        {
            var dotIndex = identifier.LastIndexOf('.');
            return dotIndex < 0 ? identifier : identifier.Substring(dotIndex + 1);
        }
    }
}
