using System.Collections.Generic;

namespace JayCo413.DataManager.DatabaseMaintenance
{
    /// <summary>
    /// Represents a log entry for the prod-to-dev copy process.
    /// </summary>
    public class ProdToDevCopyLogEntry
    {
        /// <summary>
        /// Gets or sets the log level.
        /// </summary>
        public string Level { get; set; } = "Information";

        /// <summary>
        /// Gets or sets the event name.
        /// </summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the log message.
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets additional data for the log entry.
        /// </summary>
        public IReadOnlyDictionary<string, object?>? Data { get; set; }
    }
}
