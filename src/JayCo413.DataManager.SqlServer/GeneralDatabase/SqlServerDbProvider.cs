using System.Data.Common;
using JayCo413.DataManager.GeneralDatabase;
using Microsoft.Data.SqlClient;

namespace JayCo413.DataManager.SqlServer
{
    /// <summary>
    /// DataManager provider implementation for Microsoft SQL Server.
    /// </summary>
    public sealed class SqlServerDbProvider : DbProvider
    {
        /// <summary>
        /// The stable provider name used in configuration.
        /// </summary>
        public const string ProviderName = "SqlServer";

        /// <summary>
        /// The shared SQL Server provider instance.
        /// </summary>
        public static readonly SqlServerDbProvider Instance = new SqlServerDbProvider();

        private SqlServerDbProvider()
            : base(ProviderName, "SQL Server")
        {
        }

        /// <inheritdoc />
        public override DbConnection CreateConnection(string connectionString)
        {
            return new SqlConnection(connectionString);
        }

        /// <inheritdoc />
        public override string BuildEnsureMigrationHistoryTableSql(string historyTableName)
        {
            return $@"
IF OBJECT_ID('{historyTableName}', 'U') IS NULL
BEGIN
    CREATE TABLE {historyTableName} (
        FolderName NVARCHAR(200) NOT NULL,
        PartialName NVARCHAR(260) NOT NULL,
        AppliedOn DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_{historyTableName} PRIMARY KEY (FolderName, PartialName)
    );
END";
        }

        /// <inheritdoc />
        public override string SelectLegacySqlVariant(string firstProviderSql, string secondProviderSql)
        {
            return firstProviderSql;
        }
    }
}
