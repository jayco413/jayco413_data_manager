namespace JayCo413.DataManager.GeneralDatabase
{
    /// <summary>
    /// Identifies a DataManager provider capability.
    /// </summary>
    public interface IDataProvider
    {
        /// <summary>
        /// Gets the stable provider name used in configuration and registry lookup.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Gets the provider name used in messages and documentation.
        /// </summary>
        string DisplayName { get; }
    }
}
