using System;
using System.Data.Common;

namespace JayCo413.DataManager.GeneralDatabase
{
    /// <summary>
    /// Provides a factory abstraction for creating provider-specific <see cref="DbConnection"/> instances.
    /// </summary>
    public class DbConnectionFactory
    {
        private readonly string _connectionString;

        /// <summary>
        /// Initializes a new instance of the <see cref="DbConnectionFactory"/> class.
        /// </summary>
        /// <param name="provider">The database provider to use when creating connections.</param>
        /// <param name="connectionString">The provider-specific connection string used for all connections.</param>
        public DbConnectionFactory(DbProvider provider, string connectionString)
        {
            Provider = provider ?? throw new ArgumentNullException(nameof(provider));
            _connectionString = connectionString;
        }

        /// <summary>
        /// Gets the configured database provider for connections created by this factory.
        /// </summary>
        public DbProvider Provider { get; }

        /// <summary>
        /// Creates a new unopened database connection for the configured provider.
        /// </summary>
        /// <returns>A provider-specific <see cref="DbConnection"/> instance.</returns>
        public DbConnection CreateConnection()
        {
            return Provider.CreateConnection(_connectionString);
        }
    }
}
