using JayCo413.DataManager.Configuration;
using JayCo413.DataManager.DatabaseMaintenance;
using System;
using System.IO;
using Microsoft.Data.SqlClient;
using Xunit;

namespace JayCo413.DataManager.Tests
{
    public class ProdToDevCopyPlannerTests
    {
        [Fact]
        public void Build_ShouldSetProductionConnectionToReadOnlyAndUseMasterForDevServer()
        {
            var planner = new SqlServerProdToDevCopyPlanner();
            var developmentSettings = new AppSettingsSnapshot
            {
                PrimaryDb = new DatabaseConnectionSettings
                {
                    Provider = "SqlServer",
                    ConnectionString = "Server=DEV_SERVER;Database=DevDb;User Id=dev;Password=pass;TrustServerCertificate=True;"
                },
                CopyEnvironmentOnLoadOptions = new CopyEnvironmentOnLoadOptions
                {
                    ProviderOptions =
                    {
                        ["ProdBackupDirectory"] = "D:\\Backups",
                        ["DevBackupDirectory"] = "\\\\app-db-dev\\d$\\Backups"
                    }
                }
            };
            var productionSettings = new AppSettingsSnapshot
            {
                PrimaryDb = new DatabaseConnectionSettings
                {
                    Provider = "SqlServer",
                    ConnectionString = "Server=PROD_SERVER;Database=ProdDb;User Id=prod;Password=pass;TrustServerCertificate=True;"
                }
            };

            var plan = planner.Build(developmentSettings, productionSettings, "C:\\temp\\ProdDb_Clone.bacpac");

            var prodBuilder = new SqlConnectionStringBuilder(plan.ProductionConnectionString);
            Assert.Equal(ApplicationIntent.ReadOnly, prodBuilder.ApplicationIntent);

            var devServerBuilder = new SqlConnectionStringBuilder(plan.DevelopmentServerConnectionString);
            Assert.Equal("master", devServerBuilder.InitialCatalog);

            var devDbBuilder = new SqlConnectionStringBuilder(plan.DevelopmentDatabaseConnectionString);
            Assert.Equal("DevDb", devDbBuilder.InitialCatalog);
            Assert.Equal("DevDb", plan.DevelopmentDatabaseName);
            Assert.Equal("ProdDb", plan.ProductionDatabaseName);
            Assert.EndsWith("ProdDb_Clone.bak", plan.ProdBackupFilePath, StringComparison.OrdinalIgnoreCase);
            Assert.EndsWith("ProdDb_Clone.bak", plan.DevBackupFilePath, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Build_ShouldRejectNonSqlServerProviders()
        {
            var planner = new SqlServerProdToDevCopyPlanner();
            var developmentSettings = new AppSettingsSnapshot
            {
                PrimaryDb = new DatabaseConnectionSettings
                {
                    Provider = "Sqlite",
                    ConnectionString = "Data Source=test.db"
                }
            };
            var productionSettings = new AppSettingsSnapshot
            {
                PrimaryDb = new DatabaseConnectionSettings
                {
                    Provider = "SqlServer",
                    ConnectionString = "Server=PROD_SERVER;Database=ProdDb;User Id=prod;Password=pass;"
                }
            };

            Assert.Throws<NotSupportedException>(() =>
                planner.Build(developmentSettings, productionSettings, "C:\\temp\\ProdDb_Clone.bacpac"));
        }

        [Fact]
        public void Build_LocalhostDevelopmentServer_ShouldUseBackupCopyRestoreAndCarryRecentBackupSetting()
        {
            var planner = new SqlServerProdToDevCopyPlanner();
            var developmentSettings = new AppSettingsSnapshot
            {
                PrimaryDb = new DatabaseConnectionSettings
                {
                    Provider = "SqlServer",
                    ConnectionString = "Server=localhost;Database=DevDb;Trusted_Connection=True;TrustServerCertificate=True;"
                },
                CopyEnvironmentOnLoadOptions = new CopyEnvironmentOnLoadOptions
                {
                    ProviderOptions =
                    {
                        ["ProdBackupDirectory"] = "D:\\Backups",
                        ["DevBackupDirectory"] = "\\\\backup-server\\d$\\Backups",
                        ["RecentBackupMaxAgeMinutes"] = "60"
                    }
                }
            };
            var productionSettings = new AppSettingsSnapshot
            {
                PrimaryDb = new DatabaseConnectionSettings
                {
                    Provider = "SqlServer",
                    ConnectionString = "Server=PROD_SERVER;Database=ProdDb;Trusted_Connection=True;TrustServerCertificate=True;"
                }
            };

            var plan = planner.Build(developmentSettings, productionSettings, "C:\\temp\\ProdDb_Clone.bacpac");

            Assert.True(plan.UseBackupRestore);
            Assert.EndsWith("ProdDb_Clone.bak", plan.ProdBackupFilePath, StringComparison.OrdinalIgnoreCase);
            Assert.EndsWith("ProdDb_Clone.bak", plan.BackupCopySourcePath, StringComparison.OrdinalIgnoreCase);
            Assert.EndsWith("ProdDb_Clone.bak", plan.DevBackupFilePath, StringComparison.OrdinalIgnoreCase);
            Assert.StartsWith(Path.GetTempPath(), plan.DevBackupFilePath, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(60, plan.RecentBackupMaxAgeMinutes);
        }
    }
}
