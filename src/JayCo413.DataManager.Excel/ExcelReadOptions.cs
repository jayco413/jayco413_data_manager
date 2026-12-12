namespace JayCo413.DataManager.Excel
{
    /// <summary>
    /// Defines how worksheet rows are imported into typed rows.
    /// </summary>
    /// <typeparam name="T">The row type.</typeparam>
    public sealed class ExcelReadOptions<T>
    {
        /// <summary>
        /// Gets the worksheet name. When omitted, the first worksheet is used.
        /// </summary>
        public string? WorksheetName { get; init; }

        /// <summary>
        /// Gets the one-based row number containing headers.
        /// </summary>
        public int HeaderRowNumber { get; init; } = 1;

        /// <summary>
        /// Gets the one-based row number where data starts.
        /// </summary>
        public int FirstDataRowNumber { get; init; } = 2;

        /// <summary>
        /// Gets the factory used to create each row instance.
        /// </summary>
        public required Func<T> RowFactory { get; init; }

        /// <summary>
        /// Gets the header-based column mappings.
        /// </summary>
        public required IReadOnlyList<ExcelColumnMapping<T>> Columns { get; init; }

        /// <summary>
        /// Gets an optional row filter applied after mappings are assigned.
        /// </summary>
        public Func<T, bool>? RowFilter { get; init; }

        /// <summary>
        /// Gets a value indicating whether import stops at the first blank mapped row.
        /// </summary>
        public bool StopAtFirstBlankRow { get; init; } = true;
    }
}
