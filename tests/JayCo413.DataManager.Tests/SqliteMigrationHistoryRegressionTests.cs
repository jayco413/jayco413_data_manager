using System;
using System.IO;
using System.Linq;
using Dapper;
using JayCo413.DataManager.GeneralDatabase;
using JayCo413.DataManager.Migration;
using JayCo413.DataManager.Sqlite;
using Microsoft.Data.Sqlite;
using Xunit;

namespace JayCo413.DataManager.Tests
{
    /// <summary>
    /// Runs the migrator end to end on SQLite after the history store moved its queries behind provider hooks, including
    /// a history table created by the pre-hook DDL, so existing databases keep working unchanged.
    /// </summary>
    public sealed class SqliteMigrationHistoryRegressionTests
    {
        [Fact]
        public void Migrator_UsesExistingPascalCaseHistoryTable_AndSkipsRecordedPartials()
        {
            var connectionString = $"Data Source=file:dm_regression_{Guid.NewGuid():N}?mode=memory&cache=shared";
            var partialsDirectory = Path.Combine(
                Path.GetTempPath(),
                "JayCo413.DataManager.Tests",
                "sqlite-partials-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(partialsDirectory);

            // The shared in-memory database lives only while one connection stays open.
            using var keepAlive = new SqliteConnection(connectionString);
            keepAlive.Open();

            try
            {
                // An existing database: history table created by the provider DDL and one partial already recorded.
                keepAlive.Execute(SqliteDbProvider.Instance.BuildEnsureMigrationHistoryTableSql("DatabasePartialHistory"));
                keepAlive.Execute(
                    "INSERT INTO DatabasePartialHistory (FolderName, PartialName) VALUES ('Main', '001_Init.sql')");

                File.WriteAllText(Path.Combine(partialsDirectory, "001_Init.sql"), "CREATE TABLE ShouldNotRun (Id INTEGER);");
                File.WriteAllText(Path.Combine(partialsDirectory, "002_AddCustomer.sql"), "CREATE TABLE Customer (CustomerId INTEGER);");

                var factory = new DbConnectionFactory(SqliteDbProvider.Instance, connectionString);
                var migrator = new DatabaseMigrator(new DatabaseMigrationHistoryStore(factory));
                migrator.ApplyPendingPartials(new DatabaseMigrationTarget("Main", partialsDirectory, factory));

                var tables = keepAlive.Query<string>("SELECT name FROM sqlite_master WHERE type = 'table'").ToList();
                var applied = keepAlive.Query<string>(
                    "SELECT PartialName FROM DatabasePartialHistory WHERE FolderName = 'Main' ORDER BY PartialName").ToList();

                Assert.Contains("Customer", tables);
                Assert.DoesNotContain("ShouldNotRun", tables);
                Assert.Equal(new[] { "001_Init.sql", "002_AddCustomer.sql" }, applied);
            }
            finally
            {
                Directory.Delete(partialsDirectory, recursive: true);
            }
        }
    }
}
