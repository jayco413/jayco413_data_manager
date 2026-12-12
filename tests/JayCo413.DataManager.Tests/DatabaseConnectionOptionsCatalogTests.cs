using System;
using System.Collections.Generic;
using JayCo413.DataManager.Configuration;
using JayCo413.DataManager.GeneralDatabase;
using JayCo413.DataManager.Sqlite;
using JayCo413.DataManager.SqlServer;
using Xunit;

namespace JayCo413.DataManager.Tests
{
    public sealed class DatabaseConnectionOptionsCatalogTests
    {
        [Fact]
        public void GetRequired_ConfiguredDatabase_ResolvesProviderAndConnectionString()
        {
            var catalog = new DatabaseConnectionOptionsCatalog(
                new Dictionary<string, DatabaseConnectionSettings>(StringComparer.OrdinalIgnoreCase)
                {
                    ["PrimaryDb"] = new DatabaseConnectionSettings
                    {
                        Provider = SqliteDbProvider.ProviderName,
                        ConnectionString = "Data Source=:memory:"
                    }
                },
                new DbProviderRegistry(new[] { SqliteDbProvider.Instance }));

            var options = catalog.GetRequired("primarydb");

            Assert.Equal("primarydb", options.Name);
            Assert.Equal(SqliteDbProvider.Instance, options.Provider);
            Assert.Equal("Data Source=:memory:", options.ConnectionString);
        }

        [Fact]
        public void GetRequired_UnsupportedProvider_ThrowsClearError()
        {
            var catalog = new DatabaseConnectionOptionsCatalog(
                new Dictionary<string, DatabaseConnectionSettings>
                {
                    ["ReportingDb"] = new DatabaseConnectionSettings
                    {
                        Provider = "Unsupported",
                        ConnectionString = "Data Source=reporting.db"
                    }
                },
                new DbProviderRegistry(new[] { SqliteDbProvider.Instance }));

            var exception = Assert.Throws<InvalidOperationException>(() => catalog.GetRequired("ReportingDb"));

            Assert.Equal("ReportingDb:Provider 'Unsupported' is not supported.", exception.Message);
        }

        [Fact]
        public void GetRequired_MissingConnectionString_ThrowsClearError()
        {
            var catalog = new DatabaseConnectionOptionsCatalog(
                new Dictionary<string, DatabaseConnectionSettings>
                {
                    ["ArchiveDb"] = new DatabaseConnectionSettings
                    {
                        Provider = SqliteDbProvider.ProviderName,
                        ConnectionString = " "
                    }
                },
                new DbProviderRegistry(new[] { SqliteDbProvider.Instance }));

            var exception = Assert.Throws<InvalidOperationException>(() => catalog.GetRequired("ArchiveDb"));

            Assert.Equal("ArchiveDb:ConnectionString must be configured.", exception.Message);
        }

        [Fact]
        public void GetRequired_RegisteredSqlServerAndSqliteProviders_ResolveByName()
        {
            var catalog = new DatabaseConnectionOptionsCatalog(
                new Dictionary<string, DatabaseConnectionSettings>
                {
                    ["PrimaryDb"] = new DatabaseConnectionSettings
                    {
                        Provider = SqlServerDbProvider.ProviderName,
                        ConnectionString = "Server=localhost;Database=PrimaryDb;Trusted_Connection=True;TrustServerCertificate=True;"
                    },
                    ["ReportingDb"] = new DatabaseConnectionSettings
                    {
                        Provider = SqliteDbProvider.ProviderName,
                        ConnectionString = "Data Source=reporting.db"
                    }
                },
                new DbProviderRegistry(new DbProvider[]
                {
                    SqlServerDbProvider.Instance,
                    SqliteDbProvider.Instance
                }));

            var primary = catalog.GetRequired("PrimaryDb");
            var reporting = catalog.GetRequired("ReportingDb");

            Assert.Equal(SqlServerDbProvider.Instance, primary.Provider);
            Assert.Equal(SqliteDbProvider.Instance, reporting.Provider);
        }

        [Fact]
        public void CreateFactory_ConfiguredDatabase_CreatesFactoryWithResolvedProvider()
        {
            var catalog = new DatabaseConnectionOptionsCatalog(
                new Dictionary<string, DatabaseConnectionSettings>
                {
                    ["PrimaryDb"] = new DatabaseConnectionSettings
                    {
                        Provider = SqliteDbProvider.ProviderName,
                        ConnectionString = "Data Source=:memory:"
                    }
                },
                new DbProviderRegistry(new[] { SqliteDbProvider.Instance }));

            var factory = catalog.CreateFactory("PrimaryDb");

            Assert.Equal(SqliteDbProvider.Instance, factory.Provider);
            using var connection = factory.CreateConnection();
            Assert.Equal("Data Source=:memory:", connection.ConnectionString);
        }
    }
}
