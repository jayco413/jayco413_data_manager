namespace JayCo413.DataManager.Configuration
{
    /// <summary>
    /// Represents a database provider and connection string pair from app settings.
    /// </summary>
    public class DatabaseConnectionSettings
    {
        /// <summary>
        /// Gets or sets the database provider name.
        /// </summary>
        public string Provider { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the database connection string.
        /// </summary>
        public string ConnectionString { get; set; } = string.Empty;
    }
}
