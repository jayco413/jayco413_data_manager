using JayCo413.DataManager.Configuration;
using JayCo413.DataManager.IO;

namespace JayCo413.DataManager.DatabaseMaintenance
{
    /// <summary>
    /// Creates prod-to-dev copy orchestrators with system-backed dependencies.
    /// </summary>
    public static class SqlServerProdToDevCopyOrchestratorFactory
    {
        /// <summary>
        /// Creates an orchestrator using system-backed dependencies.
        /// </summary>
        /// <param name="logger">The prod-to-dev copy logger.</param>
        /// <param name="primaryDatabaseSectionName">The appsettings section that contains the primary database connection settings.</param>
        /// <returns>The configured orchestrator.</returns>
        public static ProdToDevCopyOrchestrator CreateDefault(
            IProdToDevCopyLogger? logger = null,
            string primaryDatabaseSectionName = "PrimaryDb")
        {
            var resolvedLogger = logger ?? NullProdToDevCopyLogger.Instance;
            var fileSystem = new SystemFileSystem();
            var pathProvider = new SystemPathProvider();
            var settingsReader = new AppSettingsSnapshotReader(fileSystem, primaryDatabaseSectionName);
            var locator = new SqlPackageLocator(fileSystem, pathProvider);
            var runner = new SqlServerProdToDevCopyRunner(
                fileSystem,
                new SystemProcessRunner(),
                locator,
                new SqlServerNonQueryExecutor(),
                new SqlServerDatabaseFileLookup(),
                resolvedLogger);
            var provider = new SqlServerProdToDevCopyProvider(new SqlServerProdToDevCopyPlanner(), runner);

            return new ProdToDevCopyOrchestrator(settingsReader, new[] { provider }, resolvedLogger);
        }
    }
}
