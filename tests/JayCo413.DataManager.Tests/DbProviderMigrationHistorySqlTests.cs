using JayCo413.DataManager.Sqlite;
using JayCo413.DataManager.SqlServer;
using Xunit;

namespace JayCo413.DataManager.Tests
{
    /// <summary>
    /// The history-query hooks were added to <c>DbProvider</c> for PostgreSQL; these tests pin the existing providers
    /// to the exact SQL the history store used before the hooks existed.
    /// </summary>
    public sealed class DbProviderMigrationHistorySqlTests
    {
        private const string LegacySelect =
            "SELECT PartialName FROM DatabasePartialHistory WHERE FolderName = @FolderName";

        private const string LegacyInsert =
            "INSERT INTO DatabasePartialHistory (FolderName, PartialName) VALUES (@FolderName, @PartialName)";

        [Fact]
        public void SqlServer_KeepsPascalCaseHistoryQueries()
        {
            Assert.Equal(
                LegacySelect,
                SqlServerDbProvider.Instance.BuildSelectExecutedPartialNamesSql("DatabasePartialHistory"));
            Assert.Equal(
                LegacyInsert,
                SqlServerDbProvider.Instance.BuildRecordPartialExecutionSql("DatabasePartialHistory"));
        }

        [Fact]
        public void Sqlite_KeepsPascalCaseHistoryQueries()
        {
            Assert.Equal(
                LegacySelect,
                SqliteDbProvider.Instance.BuildSelectExecutedPartialNamesSql("DatabasePartialHistory"));
            Assert.Equal(
                LegacyInsert,
                SqliteDbProvider.Instance.BuildRecordPartialExecutionSql("DatabasePartialHistory"));
        }
    }
}
