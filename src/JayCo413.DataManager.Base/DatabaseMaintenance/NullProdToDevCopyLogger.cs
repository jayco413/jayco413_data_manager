namespace JayCo413.DataManager.DatabaseMaintenance
{
    /// <summary>
    /// Provides a no-op implementation of the prod-to-dev copy logger.
    /// </summary>
    public class NullProdToDevCopyLogger : IProdToDevCopyLogger
    {
        /// <summary>
        /// A shared instance of the null logger.
        /// </summary>
        public static readonly NullProdToDevCopyLogger Instance = new NullProdToDevCopyLogger();

        /// <inheritdoc />
        public void Log(ProdToDevCopyLogEntry entry)
        {
        }
    }
}
