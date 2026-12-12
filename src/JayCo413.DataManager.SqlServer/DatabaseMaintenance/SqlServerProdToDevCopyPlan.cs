using System.Collections.Generic;
using JayCo413.DataManager.SqlServer;

namespace JayCo413.DataManager.DatabaseMaintenance
{
    /// <summary>
    /// Represents the SQL Server inputs required to copy production data to a development database.
    /// </summary>
    public class SqlServerProdToDevCopyPlan : IProdToDevCopyPlan
    {
        /// <summary>
        /// Gets the provider name that owns this plan.
        /// </summary>
        public string ProviderName => SqlServerDbProvider.ProviderName;

        /// <summary>
        /// Gets or sets the source database connection string.
        /// </summary>
        public string ProductionConnectionString { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the development server connection string.
        /// </summary>
        public string DevelopmentServerConnectionString { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the development database connection string.
        /// </summary>
        public string DevelopmentDatabaseConnectionString { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the development database name.
        /// </summary>
        public string DevelopmentDatabaseName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the production database name.
        /// </summary>
        public string ProductionDatabaseName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the BACPAC file path.
        /// </summary>
        public string BacpacPath { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the source SQL Server backup file path.
        /// </summary>
        public string ProdBackupFilePath { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the development SQL Server backup file path.
        /// </summary>
        public string DevBackupFilePath { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the backup file path accessible to the application host for copying.
        /// </summary>
        public string BackupCopySourcePath { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the number of minutes a local copied backup may be reused.
        /// </summary>
        public int RecentBackupMaxAgeMinutes { get; set; }

        /// <summary>
        /// Gets a value indicating whether backup/restore should be used instead of BACPAC.
        /// </summary>
        public bool UseBackupRestore =>
            !string.IsNullOrWhiteSpace(ProdBackupFilePath)
            && !string.IsNullOrWhiteSpace(DevBackupFilePath);

        /// <inheritdoc />
        public IReadOnlyDictionary<string, object?> GetLogData()
        {
            return new Dictionary<string, object?>
            {
                ["UseBackupRestore"] = UseBackupRestore,
                ["BacpacPath"] = BacpacPath,
                ["ProdBackupFilePath"] = ProdBackupFilePath,
                ["DevBackupFilePath"] = DevBackupFilePath,
                ["DevelopmentDatabaseName"] = DevelopmentDatabaseName,
                ["ProductionDatabaseName"] = ProductionDatabaseName
            };
        }
    }
}
