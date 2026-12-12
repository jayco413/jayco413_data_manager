namespace JayCo413.DataManager.DatabaseMaintenance
{
    /// <summary>
    /// Provides logging for prod-to-dev copy operations.
    /// </summary>
    public interface IProdToDevCopyLogger
    {
        /// <summary>
        /// Logs the specified entry.
        /// </summary>
        /// <param name="entry">The log entry.</param>
        void Log(ProdToDevCopyLogEntry entry);
    }
}
