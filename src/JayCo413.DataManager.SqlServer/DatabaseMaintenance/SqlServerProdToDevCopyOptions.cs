using System;
using JayCo413.DataManager.Configuration;

namespace JayCo413.DataManager.DatabaseMaintenance
{
    /// <summary>
    /// Represents SQL Server-specific prod-to-dev copy options.
    /// </summary>
    public sealed class SqlServerProdToDevCopyOptions
    {
        /// <summary>
        /// Gets or sets the backup directory on the source SQL Server host.
        /// </summary>
        public string ProdBackupDirectory { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the path that the development SQL Server host can use to access the backup.
        /// </summary>
        public string DevBackupDirectory { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the number of minutes a local copied backup may be reused.
        /// </summary>
        public int RecentBackupMaxAgeMinutes { get; set; }

        /// <summary>
        /// Creates SQL Server copy options from provider-agnostic copy configuration.
        /// </summary>
        /// <param name="options">The provider-agnostic copy options.</param>
        /// <returns>The SQL Server-specific copy options.</returns>
        public static SqlServerProdToDevCopyOptions From(CopyEnvironmentOnLoadOptions? options)
        {
            var providerOptions = options?.ProviderOptions
                ?? new System.Collections.Generic.Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            return new SqlServerProdToDevCopyOptions
            {
                ProdBackupDirectory = GetValue(providerOptions, "ProdBackupDirectory"),
                DevBackupDirectory = GetValue(providerOptions, "DevBackupDirectory"),
                RecentBackupMaxAgeMinutes = Math.Max(0, GetInt32(providerOptions, "RecentBackupMaxAgeMinutes"))
            };
        }

        private static string GetValue(System.Collections.Generic.IReadOnlyDictionary<string, string> options, string key)
        {
            return options.TryGetValue(key, out var value) ? value : string.Empty;
        }

        private static int GetInt32(System.Collections.Generic.IReadOnlyDictionary<string, string> options, string key)
        {
            return options.TryGetValue(key, out var value) && int.TryParse(value, out var parsed)
                ? parsed
                : 0;
        }
    }
}
