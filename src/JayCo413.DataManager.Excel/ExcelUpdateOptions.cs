namespace JayCo413.DataManager.Excel
{
    /// <summary>
    /// Defines how an existing workbook is updated from typed rows.
    /// </summary>
    /// <typeparam name="T">The row type.</typeparam>
    public sealed class ExcelUpdateOptions<T>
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
        /// Gets the header whose values identify rows to update.
        /// </summary>
        public required string MatchColumnHeader { get; init; }

        /// <summary>
        /// Gets the selector for the row match value.
        /// </summary>
        public required Func<T, object?> MatchValueSelector { get; init; }

        /// <summary>
        /// Gets the columns to update.
        /// </summary>
        public required IReadOnlyList<ExcelColumnDefinition<T>> Columns { get; init; }

        /// <summary>
        /// Gets the source rows to apply.
        /// </summary>
        public required IReadOnlyList<T> Rows { get; init; }

        /// <summary>
        /// Gets a value indicating whether missing rows should be appended.
        /// </summary>
        public bool AppendMissingRows { get; init; }

        /// <summary>
        /// Gets a value indicating whether missing update columns should be added.
        /// </summary>
        public bool AddMissingColumns { get; init; } = true;
    }
}
