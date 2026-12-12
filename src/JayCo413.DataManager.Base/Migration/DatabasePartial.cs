using System;
using System.Collections.Generic;
using System.Data.Common;
using System.IO;
using System.Linq;

namespace JayCo413.DataManager.Migration
{
    /// <summary>
    /// Represents a single SQL partial script that can be executed against a database.
    /// </summary>
    public sealed class DatabasePartial
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DatabasePartial"/> class.
        /// </summary>
        /// <param name="sequenceNumber">Numeric ordering prefix parsed from the filename.</param>
        /// <param name="name">Logical partial name, typically the filename.</param>
        /// <param name="filePath">Absolute path to the SQL script file.</param>
        public DatabasePartial(int sequenceNumber, string name, string filePath)
        {
            if (sequenceNumber < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(sequenceNumber), "Sequence number must be non-negative.");
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A partial name is required.", nameof(name));
            }

            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("A file path is required.", nameof(filePath));
            }

            SequenceNumber = sequenceNumber;
            Name = name;
            FilePath = filePath;
        }

        /// <summary>
        /// Gets the execution order of the partial.
        /// </summary>
        public int SequenceNumber { get; }

        /// <summary>
        /// Gets the logical name of the partial (typically the file name).
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets the absolute path to the SQL file.
        /// </summary>
        public string FilePath { get; }
    }
}
