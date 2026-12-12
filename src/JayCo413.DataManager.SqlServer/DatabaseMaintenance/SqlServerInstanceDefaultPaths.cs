namespace JayCo413.DataManager.DatabaseMaintenance
{
    /// <summary>
    /// Represents the default SQL Server instance directories for restored database files.
    /// </summary>
    public class SqlServerInstanceDefaultPaths
    {
        /// <summary>
        /// Gets or sets the default data file directory.
        /// </summary>
        public string DataPath { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the default log file directory.
        /// </summary>
        public string LogPath { get; set; } = string.Empty;
    }
}
