using JayCo413.DataManager.GeneralDatabase;

namespace JayCo413.DataManager.Migration
{
    /// <summary>
    /// Describes a database that should receive SQL partial updates.
    /// </summary>
    public sealed class DatabaseMigrationTarget
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DatabaseMigrationTarget"/> class.
        /// </summary>
        /// <param name="name">Unique logical name used as the migration history key.</param>
        /// <param name="partialsDirectory">Directory containing provider-specific SQL partial files.</param>
        /// <param name="connectionFactory">Connection factory for the target database.</param>
        public DatabaseMigrationTarget(string name, string partialsDirectory, DbConnectionFactory connectionFactory)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A migration target name is required.", nameof(name));
            }

            if (string.IsNullOrWhiteSpace(partialsDirectory))
            {
                throw new ArgumentException("A partials directory is required.", nameof(partialsDirectory));
            }

            Name = name;
            PartialsDirectory = partialsDirectory;
            ConnectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        }

        /// <summary>
        /// Unique logical name for this migration target (used as the history folder key).
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Directory containing SQL partial files for this target.
        /// </summary>
        public string PartialsDirectory { get; }

        /// <summary>
        /// Connection factory for the target database.
        /// </summary>
        public DbConnectionFactory ConnectionFactory { get; }
    }
}
