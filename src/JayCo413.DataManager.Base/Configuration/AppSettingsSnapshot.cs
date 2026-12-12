namespace JayCo413.DataManager.Configuration
{
    /// <summary>
    /// Represents a subset of configuration values needed for database copy operations.
    /// </summary>
    public class AppSettingsSnapshot
    {
        /// <summary>
        /// Gets or sets a value indicating whether prod-to-dev copy should run.
        /// </summary>
        public bool CopyEnvironmentOnLoad { get; set; }

        /// <summary>
        /// Gets or sets the primary database connection settings.
        /// </summary>
        public DatabaseConnectionSettings PrimaryDb { get; set; } = new DatabaseConnectionSettings();

        /// <summary>
        /// Gets or sets the prod-to-dev copy options.
        /// </summary>
        public CopyEnvironmentOnLoadOptions CopyEnvironmentOnLoadOptions { get; set; } = new CopyEnvironmentOnLoadOptions();
    }
}
