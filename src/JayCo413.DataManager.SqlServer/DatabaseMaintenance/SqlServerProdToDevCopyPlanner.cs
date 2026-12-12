using System;
using System.IO;
using JayCo413.DataManager.Configuration;
using JayCo413.DataManager.SqlServer;
using Microsoft.Data.SqlClient;

namespace JayCo413.DataManager.DatabaseMaintenance
{
    /// <summary>
    /// Builds a copy plan from development and production configuration settings.
    /// </summary>
    public class SqlServerProdToDevCopyPlanner
    {
        /// <summary>
        /// Builds a copy plan using development and production settings.
        /// </summary>
        /// <param name="developmentSettings">The development settings snapshot.</param>
        /// <param name="productionSettings">The production settings snapshot.</param>
        /// <param name="bacpacPath">The bacpac file path to use.</param>
        /// <returns>The copy plan.</returns>
        public SqlServerProdToDevCopyPlan Build(
            AppSettingsSnapshot developmentSettings,
            AppSettingsSnapshot productionSettings,
            string bacpacPath)
        {
            if (developmentSettings == null)
            {
                throw new ArgumentNullException(nameof(developmentSettings));
            }

            if (productionSettings == null)
            {
                throw new ArgumentNullException(nameof(productionSettings));
            }

            var devProvider = NormalizeProvider(developmentSettings.PrimaryDb.Provider);
            var prodProvider = NormalizeProvider(productionSettings.PrimaryDb.Provider);

            if (!string.Equals(devProvider, SqlServerDbProvider.ProviderName, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(prodProvider, SqlServerDbProvider.ProviderName, StringComparison.OrdinalIgnoreCase))
            {
                throw new NotSupportedException("Prod-to-dev copy is only supported for SqlServer providers.");
            }

            var devConnectionString = developmentSettings.PrimaryDb.ConnectionString ?? string.Empty;
            var prodConnectionString = productionSettings.PrimaryDb.ConnectionString ?? string.Empty;

            var devBuilder = new SqlConnectionStringBuilder(devConnectionString);
            if (string.IsNullOrWhiteSpace(devBuilder.InitialCatalog))
            {
                throw new InvalidOperationException("Development PrimaryDb connection string must specify a database name.");
            }

            var devDatabaseName = devBuilder.InitialCatalog;

            var devServerBuilder = new SqlConnectionStringBuilder(devConnectionString)
            {
                InitialCatalog = "master"
            };

            var prodBuilder = new SqlConnectionStringBuilder(prodConnectionString)
            {
                ApplicationIntent = ApplicationIntent.ReadOnly
            };

            if (string.IsNullOrWhiteSpace(prodBuilder.InitialCatalog))
            {
                throw new InvalidOperationException("Production PrimaryDb connection string must specify a database name.");
            }

            var prodDatabaseName = prodBuilder.InitialCatalog;

            if (string.IsNullOrWhiteSpace(bacpacPath))
            {
                throw new InvalidOperationException("BACPAC path is required.");
            }

            var prodBackupFile = string.Empty;
            var devBackupFile = string.Empty;
            var backupCopySourcePath = string.Empty;
            var copyOptions = SqlServerProdToDevCopyOptions.From(developmentSettings.CopyEnvironmentOnLoadOptions);
            if (!string.IsNullOrWhiteSpace(copyOptions.ProdBackupDirectory)
                && !string.IsNullOrWhiteSpace(copyOptions.DevBackupDirectory))
            {
                var backupFileName = $"{prodDatabaseName}_Clone.bak";
                prodBackupFile = Path.Combine(copyOptions.ProdBackupDirectory, backupFileName);
                if (IsLocalDevelopmentServer(devBuilder.DataSource))
                {
                    backupCopySourcePath = Path.Combine(copyOptions.DevBackupDirectory, backupFileName);
                    devBackupFile = Path.Combine(Path.GetTempPath(), backupFileName);
                }
                else
                {
                    devBackupFile = Path.Combine(copyOptions.DevBackupDirectory, backupFileName);
                }
            }

            return new SqlServerProdToDevCopyPlan
            {
                ProductionConnectionString = prodBuilder.ConnectionString,
                DevelopmentServerConnectionString = devServerBuilder.ConnectionString,
                DevelopmentDatabaseConnectionString = devBuilder.ConnectionString,
                DevelopmentDatabaseName = devDatabaseName,
                ProductionDatabaseName = prodDatabaseName,
                BacpacPath = bacpacPath,
                ProdBackupFilePath = prodBackupFile,
                DevBackupFilePath = devBackupFile,
                BackupCopySourcePath = backupCopySourcePath,
                RecentBackupMaxAgeMinutes = copyOptions.RecentBackupMaxAgeMinutes
            };
        }

        private static string NormalizeProvider(string provider)
        {
            return provider?.Trim() ?? string.Empty;
        }

        private static bool IsLocalDevelopmentServer(string? dataSource)
        {
            if (string.IsNullOrWhiteSpace(dataSource))
            {
                return false;
            }

            var normalized = dataSource.Trim();
            var serverName = normalized.Split(',')[0].Split('\\')[0].Trim();

            return serverName.Equals(".", StringComparison.OrdinalIgnoreCase)
                || serverName.Equals("(local)", StringComparison.OrdinalIgnoreCase)
                || serverName.Equals("(localdb)", StringComparison.OrdinalIgnoreCase)
                || serverName.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                || serverName.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)
                || serverName.Equals("::1", StringComparison.OrdinalIgnoreCase);
        }
    }
}
