namespace JayCo413.DataManager.Excel
{
    /// <summary>
    /// Describes a generated workbook column for a typed row.
    /// </summary>
    /// <typeparam name="T">The row type.</typeparam>
    public sealed class ExcelColumnDefinition<T>
    {
        /// <summary>
        /// Gets the column header text.
        /// </summary>
        public required string Header { get; init; }

        /// <summary>
        /// Gets the value selector for the row.
        /// </summary>
        public required Func<T, object?> ValueSelector { get; init; }

        /// <summary>
        /// Gets the requested Excel cell type.
        /// </summary>
        public ExcelCellType CellType { get; init; } = ExcelCellType.Auto;
    }
}
