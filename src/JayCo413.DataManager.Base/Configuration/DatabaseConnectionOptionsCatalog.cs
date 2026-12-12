using System;
using System.Collections.Generic;
using JayCo413.DataManager.GeneralDatabase;

namespace JayCo413.DataManager.Configuration
{
    /// <summary>
    /// Resolves named database connection settings into runtime connection options.
    /// </summary>
    public sealed class DatabaseConnectionOptionsCatalog
    {
        private readonly IReadOnlyDictionary<string, DatabaseConnectionSettings> _settings;
        private readonly DbProviderRegistry _providerRegistry;

        /// <summary>
        /// Initializes a new instance of the <see cref="DatabaseConnectionOptionsCatalog"/> class.
        /// </summary>
        /// <param name="settings">The configured database settings keyed by database name.</param>
        /// <param name="providerRegistry">The registry of available database providers.</param>
        public DatabaseConnectionOptionsCatalog(
            IReadOnlyDictionary<string, DatabaseConnectionSettings> settings,
            DbProviderRegistry providerRegistry)
        {
            if (settings is null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            _settings = new Dictionary<string, DatabaseConnectionSettings>(
                settings,
                StringComparer.OrdinalIgnoreCase);
            _providerRegistry = providerRegistry ?? throw new ArgumentNullException(nameof(providerRegistry));
        }

        /// <summary>
        /// Resolves a required database connection by name.
        /// </summary>
        /// <param name="databaseName">The configured database name.</param>
        /// <returns>The validated runtime connection options.</returns>
        public DatabaseConnectionOptions GetRequired(string databaseName)
        {
            if (string.IsNullOrWhiteSpace(databaseName))
            {
                throw new InvalidOperationException("Database name must be configured.");
            }

            var normalizedName = databaseName.Trim();
            if (!_settings.TryGetValue(normalizedName, out var settings) || settings is null)
            {
                throw new InvalidOperationException($"Database connection '{normalizedName}' is not configured.");
            }

            var provider = _providerRegistry.GetRequiredProvider(settings.Provider, normalizedName);
            if (string.IsNullOrWhiteSpace(settings.ConnectionString))
            {
                throw new InvalidOperationException($"{normalizedName}:ConnectionString must be configured.");
            }

            return new DatabaseConnectionOptions(
                normalizedName,
                provider,
                settings.ConnectionString);
        }

        /// <summary>
        /// Creates a connection factory for a required database connection by name.
        /// </summary>
        /// <param name="databaseName">The configured database name.</param>
        /// <returns>A connection factory configured with the resolved provider and connection string.</returns>
        public DbConnectionFactory CreateFactory(string databaseName)
        {
            var options = GetRequired(databaseName);
            return new DbConnectionFactory(options.Provider, options.ConnectionString);
        }
    }
}
