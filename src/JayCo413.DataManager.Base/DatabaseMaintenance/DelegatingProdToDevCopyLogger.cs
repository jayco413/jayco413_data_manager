using System;

namespace JayCo413.DataManager.DatabaseMaintenance
{
    /// <summary>
    /// Wraps a delegate as a prod-to-dev copy logger.
    /// </summary>
    public class DelegatingProdToDevCopyLogger : IProdToDevCopyLogger
    {
        private readonly Action<ProdToDevCopyLogEntry> _writer;

        /// <summary>
        /// Initializes a new instance of the <see cref="DelegatingProdToDevCopyLogger"/> class.
        /// </summary>
        /// <param name="writer">The delegate to invoke for each log entry.</param>
        public DelegatingProdToDevCopyLogger(Action<ProdToDevCopyLogEntry> writer)
        {
            _writer = writer ?? throw new ArgumentNullException(nameof(writer));
        }

        /// <inheritdoc />
        public void Log(ProdToDevCopyLogEntry entry)
        {
            _writer(entry);
        }
    }
}
