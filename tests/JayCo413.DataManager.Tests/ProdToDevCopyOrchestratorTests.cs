using System;
using System.Collections.Generic;
using System.IO;
using JayCo413.DataManager.Configuration;
using JayCo413.DataManager.DatabaseMaintenance;
using JayCo413.DataManager.IO;
using Xunit;

namespace JayCo413.DataManager.Tests
{
    public sealed class ProdToDevCopyOrchestratorTests
    {
        [Fact]
        public void TryCopy_LocalDevelopment_UsesLocalDevelopmentSettings()
        {
            var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);

            try
            {
                File.WriteAllText(
                    Path.Combine(root, "appsettings.LocalDevelopment.json"),
                    """
                    {
                      "CopyEnvironmentOnLoad": true,
                      "PrimaryDb": {
                        "Provider": "Sqlite",
                        "ConnectionString": "Data Source=dev.db"
                      },
                      "CopyEnvironmentOnLoadOptions": {
                        "EnvironmentToCopy": "Production"
                      }
                    }
                    """);

                File.WriteAllText(
                    Path.Combine(root, "appsettings.Production.json"),
                    """
                    {
                      "PrimaryDb": {
                        "Provider": "SqlServer",
                        "ConnectionString": "Server=prod;Database=ProdDb;Trusted_Connection=True;TrustServerCertificate=True;"
                      }
                    }
                    """);

                var logEntries = new List<ProdToDevCopyLogEntry>();
                var orchestrator = SqlServerProdToDevCopyOrchestratorFactory.CreateDefault(
                    new DelegatingProdToDevCopyLogger(entry => logEntries.Add(entry)));

                var result = orchestrator.TryCopy(root, "LocalDevelopment");

                Assert.False(result);
                Assert.Contains(
                    logEntries,
                    entry => entry.EventName == "CopyEnvironmentOnLoad.Enabled"
                        && string.Equals(
                            entry.Data?["DevelopmentSettingsPath"]?.ToString(),
                            Path.Combine(root, "appsettings.LocalDevelopment.json"),
                            StringComparison.OrdinalIgnoreCase));
                Assert.Contains(
                    logEntries,
                    entry => entry.EventName == "CopyEnvironmentOnLoad.Failed"
                        && string.Equals(entry.Level, "Error", StringComparison.OrdinalIgnoreCase));
                Assert.Contains(
                    logEntries,
                    entry => entry.EventName == "CopyEnvironmentOnLoad.Continuing"
                        && string.Equals(entry.Level, "Warning", StringComparison.OrdinalIgnoreCase));
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, recursive: true);
                }
            }
        }

        [Fact]
        public void TryCopy_CustomPrimaryDatabaseSectionName_UsesConfiguredSection()
        {
            var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);

            try
            {
                File.WriteAllText(
                    Path.Combine(root, "appsettings.LocalDevelopment.json"),
                    """
                    {
                      "CopyEnvironmentOnLoad": true,
                      "PrimaryDb": {
                        "Provider": "SqlServer",
                        "ConnectionString": ""
                      },
                      "ReportingDb": {
                        "Provider": "Sqlite",
                        "ConnectionString": "Data Source=reporting-dev.db"
                      },
                      "CopyEnvironmentOnLoadOptions": {
                        "EnvironmentToCopy": "Production"
                      }
                    }
                    """);

                File.WriteAllText(
                    Path.Combine(root, "appsettings.Production.json"),
                    """
                    {
                      "PrimaryDb": {
                        "Provider": "SqlServer",
                        "ConnectionString": ""
                      },
                      "ReportingDb": {
                        "Provider": "SqlServer",
                        "ConnectionString": "Server=prod;Database=ReportingDb;Trusted_Connection=True;TrustServerCertificate=True;"
                      }
                    }
                    """);

                var logEntries = new List<ProdToDevCopyLogEntry>();
                var orchestrator = SqlServerProdToDevCopyOrchestratorFactory.CreateDefault(
                    new DelegatingProdToDevCopyLogger(entry => logEntries.Add(entry)),
                    "ReportingDb");

                var result = orchestrator.TryCopy(root, "LocalDevelopment");

                Assert.False(result);
                Assert.Contains(
                    logEntries,
                    entry => entry.EventName == "CopyEnvironmentOnLoad.Failed"
                        && string.Equals(entry.Level, "Error", StringComparison.OrdinalIgnoreCase)
                        && entry.Data?["ExceptionMessage"]?.ToString()?.Contains(
                            "development provider 'Sqlite' and source provider 'SqlServer'",
                            StringComparison.Ordinal) == true);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, recursive: true);
                }
            }
        }

        [Fact]
        public void TryCopy_Production_SkipsCopy()
        {
            var orchestrator = SqlServerProdToDevCopyOrchestratorFactory.CreateDefault();

            var result = orchestrator.TryCopy(Path.GetTempPath(), "Production");

            Assert.False(result);
        }
    }
}
