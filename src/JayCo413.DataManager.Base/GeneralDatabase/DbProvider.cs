using System;
using System.Data.Common;

namespace JayCo413.DataManager.GeneralDatabase
{
    /// <summary>
    /// Defines the ADO.NET relational database behavior a concrete provider contributes to the shared data layer.
    /// </summary>
    public abstract class DbProvider : IDataProvider, IEquatable<DbProvider>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DbProvider"/> class.
        /// </summary>
        /// <param name="name">The stable provider name used in configuration and lookup.</param>
        /// <param name="displayName">The provider name used in messages and documentation.</param>
        protected DbProvider(string name, string? displayName = null)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Provider name is required.", nameof(name));
            }

            Name = name.Trim();
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? Name : displayName.Trim();
        }

        /// <summary>
        /// Gets the stable provider name used in configuration and registry lookup.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets the provider name used in messages and documentation.
        /// </summary>
        public string DisplayName { get; }

        /// <summary>
        /// Creates a new unopened database connection for this provider.
        /// </summary>
        /// <param name="connectionString">The provider-specific connection string.</param>
        /// <returns>A new unopened database connection.</returns>
        public abstract DbConnection CreateConnection(string connectionString);

        /// <summary>
        /// Builds provider-specific DDL that creates the migration-history table when it does not exist.
        /// </summary>
        /// <param name="historyTableName">The migration-history table name.</param>
        /// <returns>The provider-specific DDL statement.</returns>
        public abstract string BuildEnsureMigrationHistoryTableSql(string historyTableName);

        /// <summary>
        /// Builds the query that returns the partial names already recorded for one migration folder.
        /// </summary>
        /// <remarks>
        /// The query must bind the folder name from a parameter named <c>FolderName</c> and return one string column.
        /// Providers whose migration-history DDL uses different table or column names override this method.
        /// </remarks>
        /// <param name="historyTableName">The logical migration-history table name.</param>
        /// <returns>The provider-specific query.</returns>
        public virtual string BuildSelectExecutedPartialNamesSql(string historyTableName)
        {
            return $"SELECT PartialName FROM {historyTableName} WHERE FolderName = @FolderName";
        }

        /// <summary>
        /// Builds the statement that records one applied partial in the migration-history table.
        /// </summary>
        /// <remarks>
        /// The statement must bind parameters named <c>FolderName</c> and <c>PartialName</c>.
        /// Providers whose migration-history DDL uses different table or column names override this method.
        /// </remarks>
        /// <param name="historyTableName">The logical migration-history table name.</param>
        /// <returns>The provider-specific insert statement.</returns>
        public virtual string BuildRecordPartialExecutionSql(string historyTableName)
        {
            return $"INSERT INTO {historyTableName} (FolderName, PartialName) VALUES (@FolderName, @PartialName)";
        }

        /// <summary>
        /// Selects between two legacy SQL variants.
        /// </summary>
        /// <param name="firstProviderSql">The first provider SQL variant.</param>
        /// <param name="secondProviderSql">The second provider SQL variant.</param>
        /// <returns>The selected SQL variant.</returns>
        public virtual string SelectLegacySqlVariant(string firstProviderSql, string secondProviderSql)
        {
            throw new NotSupportedException(
                $"Provider '{Name}' does not support legacy two-variant SQL selection. Use provider-keyed SQL selection.");
        }

        /// <summary>
        /// Returns whether this provider has the supplied provider name.
        /// </summary>
        /// <param name="providerName">The provider name to compare.</param>
        /// <returns><c>true</c> when the provider names match.</returns>
        public bool Is(string providerName)
        {
            return string.Equals(Name, providerName, StringComparison.OrdinalIgnoreCase);
        }

        /// <inheritdoc />
        public bool Equals(DbProvider? other)
        {
            return other is not null && Is(other.Name);
        }

        /// <inheritdoc />
        public override bool Equals(object? obj)
        {
            return obj is DbProvider other && Equals(other);
        }

        /// <inheritdoc />
        public override int GetHashCode()
        {
            return StringComparer.OrdinalIgnoreCase.GetHashCode(Name);
        }

        /// <inheritdoc />
        public override string ToString()
        {
            return Name;
        }

        /// <summary>
        /// Compares two provider instances by provider name.
        /// </summary>
        public static bool operator ==(DbProvider? left, DbProvider? right)
        {
            return left is null ? right is null : left.Equals(right);
        }

        /// <summary>
        /// Compares two provider instances by provider name.
        /// </summary>
        public static bool operator !=(DbProvider? left, DbProvider? right)
        {
            return !(left == right);
        }
    }
}
