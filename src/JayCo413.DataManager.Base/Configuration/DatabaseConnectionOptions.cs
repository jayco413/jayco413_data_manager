using JayCo413.DataManager.GeneralDatabase;

namespace JayCo413.DataManager.Configuration
{
    /// <summary>
    /// Represents validated runtime database connection options.
    /// </summary>
    public sealed class DatabaseConnectionOptions
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DatabaseConnectionOptions"/> class.
        /// </summary>
        /// <param name="name">The configured database name.</param>
        /// <param name="provider">The resolved database provider.</param>
        /// <param name="connectionString">The configured connection string.</param>
        public DatabaseConnectionOptions(string name, DbProvider provider, string connectionString)
        {
            Name = name;
            Provider = provider;
            ConnectionString = connectionString;
        }

        /// <summary>
        /// Gets the configured database name.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets the resolved database provider.
        /// </summary>
        public DbProvider Provider { get; }

        /// <summary>
        /// Gets the configured connection string.
        /// </summary>
        public string ConnectionString { get; }
    }
}
