using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using JayCo413.DataManager.Configuration;

namespace JayCo413.DataManager.DatabaseMaintenance
{
    /// <summary>
    /// Orchestrates production-to-development data copy based on appsettings values.
    /// </summary>
    public class ProdToDevCopyOrchestrator
    {
        private readonly AppSettingsSnapshotReader _settingsReader;
        private readonly IReadOnlyList<IProdToDevCopyProvider> _copyProviders;
        private readonly IProdToDevCopyLogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="ProdToDevCopyOrchestrator"/> class.
        /// </summary>
        /// <param name="settingsReader">The appsettings reader.</param>
        /// <param name="copyProviders">The provider-specific copy implementations.</param>
        /// <param name="logger">The prod-to-dev copy logger.</param>
        public ProdToDevCopyOrchestrator(
            AppSettingsSnapshotReader settingsReader,
            IEnumerable<IProdToDevCopyProvider> copyProviders,
            IProdToDevCopyLogger logger)
        {
            _settingsReader = settingsReader ?? throw new ArgumentNullException(nameof(settingsReader));
            _copyProviders = copyProviders?.ToList()
                ?? throw new ArgumentNullException(nameof(copyProviders));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Runs the copy process when enabled in development settings.
        /// </summary>
        /// <param name="contentRootPath">The directory containing appsettings files.</param>
        /// <param name="environmentName">The current environment name.</param>
        /// <returns><c>true</c> when the copy ran; otherwise <c>false</c>.</returns>
        public bool TryCopy(string contentRootPath, string environmentName)
        {
            LogInfo("CopyEnvironmentOnLoad.Start", "Evaluating prod-to-dev copy.", new Dictionary<string, object?>
            {
                ["Environment"] = environmentName,
                ["ContentRootPath"] = contentRootPath
            });

            if (!IsDevelopmentEnvironment(environmentName))
            {
                LogInfo("CopyEnvironmentOnLoad.SkipEnvironment", "Skipping prod-to-dev copy because environment is not a development environment.");
                return false;
            }

            var developmentPath = Path.Combine(contentRootPath, $"appsettings.{environmentName}.json");
            var developmentSettings = _settingsReader.Read(developmentPath);
            if (!developmentSettings.CopyEnvironmentOnLoad)
            {
                LogInfo("CopyEnvironmentOnLoad.Disabled", "CopyEnvironmentOnLoad is disabled in development settings.", new Dictionary<string, object?>
                {
                    ["DevelopmentSettingsPath"] = developmentPath
                });
                return false;
            }

            var sourceEnvironment = ResolveEnvironmentToCopy(developmentSettings);
            var sourceSettingsPath = Path.Combine(contentRootPath, $"appsettings.{sourceEnvironment}.json");

            LogInfo("CopyEnvironmentOnLoad.Enabled", "CopyEnvironmentOnLoad is enabled. Starting plan creation.", new Dictionary<string, object?>
            {
                ["DevelopmentSettingsPath"] = developmentPath,
                ["SourceSettingsPath"] = sourceSettingsPath,
                ["EnvironmentToCopy"] = sourceEnvironment
            });

            try
            {
                var sourceSettings = _settingsReader.Read(sourceSettingsPath);
                var copyProvider = ResolveCopyProvider(developmentSettings, sourceSettings);
                var plan = copyProvider.BuildPlan(developmentSettings, sourceSettings);

                LogInfo("CopyEnvironmentOnLoad.PlanReady", "Prod-to-dev copy plan created.", BuildPlanLogData(plan));

                copyProvider.Execute(plan);

                LogInfo("CopyEnvironmentOnLoad.Complete", "Prod-to-dev copy completed.");
                return true;
            }
            catch (Exception exception)
            {
                LogError("CopyEnvironmentOnLoad.Failed", "Prod-to-dev copy failed.", new Dictionary<string, object?>
                {
                    ["ExceptionMessage"] = exception.Message
                });
                LogWarning("CopyEnvironmentOnLoad.Continuing", "Continuing startup without prod-to-dev copy.", new Dictionary<string, object?>
                {
                    ["Environment"] = environmentName,
                    ["ContentRootPath"] = contentRootPath
                });
                return false;
            }
        }

        private IProdToDevCopyProvider ResolveCopyProvider(
            AppSettingsSnapshot developmentSettings,
            AppSettingsSnapshot sourceSettings)
        {
            var provider = _copyProviders.FirstOrDefault(p => p.CanCopy(developmentSettings, sourceSettings));
            if (provider is not null)
            {
                return provider;
            }

            throw new NotSupportedException(
                $"No prod-to-dev copy provider is registered for development provider '{developmentSettings.PrimaryDb.Provider}' and source provider '{sourceSettings.PrimaryDb.Provider}'.");
        }

        private static IReadOnlyDictionary<string, object?> BuildPlanLogData(IProdToDevCopyPlan plan)
        {
            var data = new Dictionary<string, object?>
            {
                ["Provider"] = plan.ProviderName
            };

            foreach (var item in plan.GetLogData())
            {
                data[item.Key] = item.Value;
            }

            return data;
        }

        private static string ResolveEnvironmentToCopy(AppSettingsSnapshot developmentSettings)
        {
            var configuredEnvironment = developmentSettings.CopyEnvironmentOnLoadOptions?.EnvironmentToCopy;
            return string.IsNullOrWhiteSpace(configuredEnvironment)
                ? "Production"
                : configuredEnvironment.Trim();
        }

        private static bool IsDevelopmentEnvironment(string environmentName)
        {
            return !string.IsNullOrWhiteSpace(environmentName)
                && environmentName.EndsWith("Development", StringComparison.OrdinalIgnoreCase);
        }

        private void LogInfo(string eventName, string message, IReadOnlyDictionary<string, object?>? data = null)
        {
            _logger.Log(new ProdToDevCopyLogEntry
            {
                EventName = eventName,
                Message = message,
                Level = "Information",
                Data = data
            });
        }

        private void LogError(string eventName, string message, IReadOnlyDictionary<string, object?>? data = null)
        {
            _logger.Log(new ProdToDevCopyLogEntry
            {
                EventName = eventName,
                Message = message,
                Level = "Error",
                Data = data
            });
        }

        private void LogWarning(string eventName, string message, IReadOnlyDictionary<string, object?>? data = null)
        {
            _logger.Log(new ProdToDevCopyLogEntry
            {
                EventName = eventName,
                Message = message,
                Level = "Warning",
                Data = data
            });
        }
    }
}
