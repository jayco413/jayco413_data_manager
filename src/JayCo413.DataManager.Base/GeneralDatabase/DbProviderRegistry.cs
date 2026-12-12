using System;
using System.Collections.Generic;
using System.Linq;

namespace JayCo413.DataManager.GeneralDatabase
{
    /// <summary>
    /// Resolves configured provider names to concrete database provider implementations.
    /// </summary>
    public sealed class DbProviderRegistry
    {
        private readonly Dictionary<string, DbProvider> _providers;

        /// <summary>
        /// Initializes a new instance of the <see cref="DbProviderRegistry"/> class.
        /// </summary>
        /// <param name="providers">The provider implementations available for lookup.</param>
        public DbProviderRegistry(IEnumerable<DbProvider> providers)
        {
            if (providers is null)
            {
                throw new ArgumentNullException(nameof(providers));
            }

            _providers = new Dictionary<string, DbProvider>(StringComparer.OrdinalIgnoreCase);
            foreach (var provider in providers)
            {
                Register(provider);
            }
        }

        /// <summary>
        /// Gets all registered providers.
        /// </summary>
        public IReadOnlyCollection<DbProvider> Providers => _providers.Values.ToList();

        /// <summary>
        /// Registers a provider implementation.
        /// </summary>
        /// <param name="provider">The provider implementation.</param>
        public void Register(DbProvider provider)
        {
            if (provider is null)
            {
                throw new ArgumentNullException(nameof(provider));
            }

            _providers[provider.Name] = provider;
        }

        /// <summary>
        /// Resolves a provider name or throws an exception with the supplied configuration section context.
        /// </summary>
        /// <param name="providerName">The configured provider name.</param>
        /// <param name="sectionName">The configuration section being resolved.</param>
        /// <returns>The matching provider implementation.</returns>
        public DbProvider GetRequiredProvider(string? providerName, string sectionName)
        {
            if (string.IsNullOrWhiteSpace(providerName))
            {
                throw new InvalidOperationException($"{sectionName}:Provider must be configured.");
            }

            var normalized = providerName.Trim();
            if (_providers.TryGetValue(normalized, out var provider))
            {
                return provider;
            }

            throw new InvalidOperationException($"{sectionName}:Provider '{normalized}' is not supported.");
        }
    }
}
