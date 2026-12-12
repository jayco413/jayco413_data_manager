using System;
using JayCo413.DataManager.GeneralDatabase;
using JayCo413.DataManager.PostgreSql;
using Npgsql;
using Xunit;

namespace JayCo413.DataManager.Tests
{
    public sealed class PostgreSqlDbProviderTests
    {
        [Fact]
        public void Identity_UsesEstablishedProviderNamingPattern()
        {
            Assert.Equal("PostgreSql", PostgreSqlDbProvider.ProviderName);
            Assert.Equal("PostgreSql", PostgreSqlDbProvider.Instance.Name);
            Assert.Equal("PostgreSQL", PostgreSqlDbProvider.Instance.DisplayName);
            Assert.True(PostgreSqlDbProvider.Instance.Is("postgresql"));
        }

        [Fact]
        public void Registry_ResolvesProviderNameCaseInsensitively()
        {
            var registry = new DbProviderRegistry(new DbProvider[] { PostgreSqlDbProvider.Instance });

            var provider = registry.GetRequiredProvider(" POSTGRESQL ", "Databases:ArtDb");

            Assert.Same(PostgreSqlDbProvider.Instance, provider);
        }

        [Fact]
        public void CreateConnection_ReturnsUnopenedNpgsqlConnectionWithSuppliedConnectionString()
        {
            const string connectionString = "Host=db.example.test;Database=sample;Username=sample_user";

            using var connection = new DbConnectionFactory(PostgreSqlDbProvider.Instance, connectionString).CreateConnection();

            var npgsqlConnection = Assert.IsType<NpgsqlConnection>(connection);
            Assert.Equal(System.Data.ConnectionState.Closed, npgsqlConnection.State);
            var parsed = new NpgsqlConnectionStringBuilder(npgsqlConnection.ConnectionString);
            Assert.Equal("db.example.test", parsed.Host);
            Assert.Equal("sample", parsed.Database);
            Assert.Equal("sample_user", parsed.Username);
        }

        [Fact]
        public void BuildEnsureMigrationHistoryTableSql_UsesLowercaseSnakeCaseAndIsIdempotent()
        {
            var sql = PostgreSqlDbProvider.Instance.BuildEnsureMigrationHistoryTableSql("DatabasePartialHistory");

            Assert.Contains("CREATE TABLE IF NOT EXISTS database_partial_history (", sql, StringComparison.Ordinal);
            Assert.Contains("folder_name varchar(200) NOT NULL", sql, StringComparison.Ordinal);
            Assert.Contains("partial_name varchar(260) NOT NULL", sql, StringComparison.Ordinal);
            Assert.Contains("applied_date_time timestamptz NOT NULL DEFAULT now()", sql, StringComparison.Ordinal);
            Assert.Contains(
                "CONSTRAINT pk_database_partial_history PRIMARY KEY (folder_name, partial_name)",
                sql,
                StringComparison.Ordinal);
            Assert.DoesNotContain("\"", sql, StringComparison.Ordinal);
        }

        [Fact]
        public void BuildEnsureMigrationHistoryTableSql_SchemaQualifiedNameKeepsUnqualifiedConstraintName()
        {
            var sql = PostgreSqlDbProvider.Instance.BuildEnsureMigrationHistoryTableSql("Migrations.DatabasePartialHistory");

            Assert.Contains(
                "CREATE TABLE IF NOT EXISTS migrations.database_partial_history (",
                sql,
                StringComparison.Ordinal);
            Assert.Contains("CONSTRAINT pk_database_partial_history PRIMARY KEY", sql, StringComparison.Ordinal);
        }

        [Fact]
        public void HistoryQueries_UseSnakeCaseColumnsAndBaseParameterNames()
        {
            var select = PostgreSqlDbProvider.Instance.BuildSelectExecutedPartialNamesSql("DatabasePartialHistory");
            var insert = PostgreSqlDbProvider.Instance.BuildRecordPartialExecutionSql("DatabasePartialHistory");

            Assert.Equal(
                "SELECT partial_name FROM database_partial_history WHERE folder_name = @FolderName",
                select);
            Assert.Equal(
                "INSERT INTO database_partial_history (folder_name, partial_name) VALUES (@FolderName, @PartialName)",
                insert);
        }

        [Theory]
        [InlineData("DatabasePartialHistory; DROP TABLE x")]
        [InlineData("Database\"PartialHistory")]
        [InlineData("")]
        public void HistorySql_RefusesNamesOutsideTheIdentifierAlphabet(string historyTableName)
        {
            Assert.Throws<ArgumentException>(
                () => PostgreSqlDbProvider.Instance.BuildEnsureMigrationHistoryTableSql(historyTableName));
            Assert.Throws<ArgumentException>(
                () => PostgreSqlDbProvider.Instance.BuildSelectExecutedPartialNamesSql(historyTableName));
            Assert.Throws<ArgumentException>(
                () => PostgreSqlDbProvider.Instance.BuildRecordPartialExecutionSql(historyTableName));
        }

        [Fact]
        public void SelectLegacySqlVariant_IsNotSupported()
        {
            Assert.Throws<NotSupportedException>(
                () => PostgreSqlDbProvider.Instance.SelectLegacySqlVariant("first", "second"));
        }
    }
}
