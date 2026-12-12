namespace JayCo413.DataManager.DatabaseMaintenance
{
    /// <summary>
    /// Represents a SQL Server database file mapping.
    /// </summary>
    public class SqlServerDatabaseFile
    {
        /// <summary>
        /// Gets or sets the logical file name.
        /// </summary>
        public string LogicalName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the physical file path.
        /// </summary>
        public string PhysicalName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the SQL Server file type.
        /// </summary>
        public string FileType { get; set; } = string.Empty;
    }
}
