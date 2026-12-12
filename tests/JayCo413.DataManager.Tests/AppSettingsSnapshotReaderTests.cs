using JayCo413.DataManager.Configuration;
using Xunit;

namespace JayCo413.DataManager.Tests
{
    public class AppSettingsSnapshotReaderTests
    {
        [Fact]
        public void Read_ShouldDefaultCopyEnvironmentOnLoadToFalseWhenMissing()
        {
            var fileSystem = new InMemoryFileSystem();
            fileSystem.WriteAllText("appsettings.Development.json", "{ \"PrimaryDb\": { \"Provider\": \"SqlServer\" } }");

            var reader = new AppSettingsSnapshotReader(fileSystem);
            var snapshot = reader.Read("appsettings.Development.json");

            Assert.False(snapshot.CopyEnvironmentOnLoad);
        }

        [Fact]
        public void Read_ShouldReadCopyEnvironmentOnLoadWhenPresent()
        {
            var fileSystem = new InMemoryFileSystem();
            fileSystem.WriteAllText("appsettings.Development.json", "{ \"CopyEnvironmentOnLoad\": true }");

            var reader = new AppSettingsSnapshotReader(fileSystem);
            var snapshot = reader.Read("appsettings.Development.json");

            Assert.True(snapshot.CopyEnvironmentOnLoad);
        }

        [Fact]
        public void Read_CustomPrimaryDatabaseSectionName_ReadsConnectionSettings()
        {
            var fileSystem = new InMemoryFileSystem();
            fileSystem.WriteAllText(
                "appsettings.Development.json",
                "{ \"ReportingDb\": { \"Provider\": \"Sqlite\", \"ConnectionString\": \"Data Source=reporting.db\" } }");

            var reader = new AppSettingsSnapshotReader(fileSystem, "ReportingDb");
            var snapshot = reader.Read("appsettings.Development.json");

            Assert.Equal("Sqlite", snapshot.PrimaryDb.Provider);
            Assert.Equal("Data Source=reporting.db", snapshot.PrimaryDb.ConnectionString);
        }
    }
}
