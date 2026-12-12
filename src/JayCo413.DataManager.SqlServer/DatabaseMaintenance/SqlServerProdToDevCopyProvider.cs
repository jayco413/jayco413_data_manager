using System;
using System.IO;
using JayCo413.DataManager.Configuration;
using JayCo413.DataManager.SqlServer;
using Microsoft.Data.SqlClient;

namespace JayCo413.DataManager.DatabaseMaintenance
{
    /// <summary>
    /// Provides SQL Server production-to-development copy planning and execution.
    /// </summary>
    public sealed class SqlServerProdToDevCopyProvider : IProdToDevCopyProvider
    {
        private readonly SqlServerProdToDevCopyPlanner _planner;
        private readonly SqlServerProdToDevCopyRunner _runner;

        /// <summary>
        /// Initializes a new instance of the <see cref="SqlServerProdToDevCopyProvider"/> class.
        /// </summary>
        /// <param name="planner">The SQL Server copy planner.</param>
        /// <param name="runner">The SQL Server copy runner.</param>
        public SqlServerProdToDevCopyProvider(
            SqlServerProdToDevCopyPlanner planner,
            SqlServerProdToDevCopyRunner runner)
        {
            _planner = planner ?? throw new ArgumentNullException(nameof(planner));
            _runner = runner ?? throw new ArgumentNullException(nameof(runner));
        }

        /// <inheritdoc />
        public string ProviderName => SqlServerDbProvider.ProviderName;

        /// <inheritdoc />
        public bool CanCopy(AppSettingsSnapshot developmentSettings, AppSettingsSnapshot sourceSettings)
        {
            return IsSqlServer(developmentSettings?.PrimaryDb.Provider)
                && IsSqlServer(sourceSettings?.PrimaryDb.Provider);
        }

        /// <inheritdoc />
        public IProdToDevCopyPlan BuildPlan(
            AppSettingsSnapshot developmentSettings,
            AppSettingsSnapshot sourceSettings)
        {
            var bacpacPath = BuildBacpacPath(developmentSettings);
            return _planner.Build(developmentSettings, sourceSettings, bacpacPath);
        }

        /// <inheritdoc />
        public void Execute(IProdToDevCopyPlan plan)
        {
            if (plan is not SqlServerProdToDevCopyPlan sqlServerPlan)
            {
                throw new ArgumentException("SQL Server copy provider requires a SQL Server copy plan.", nameof(plan));
            }

            _runner.Execute(sqlServerPlan);
        }

        private static string BuildBacpacPath(AppSettingsSnapshot developmentSettings)
        {
            var connectionString = developmentSettings.PrimaryDb.ConnectionString ?? string.Empty;
            var builder = new SqlConnectionStringBuilder(connectionString);
            var databaseName = string.IsNullOrWhiteSpace(builder.InitialCatalog)
                ? "Database"
                : builder.InitialCatalog;

            var fileName = $"{databaseName}_Clone.bacpac";
            return Path.Combine(Path.GetTempPath(), fileName);
        }

        private static bool IsSqlServer(string? provider)
        {
            return string.Equals(provider?.Trim(), SqlServerDbProvider.ProviderName, StringComparison.OrdinalIgnoreCase);
        }
    }
}
