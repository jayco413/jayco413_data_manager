namespace JayCo413.DataManager.Excel
{
    /// <summary>
    /// Reads Excel worksheet rows into typed models.
    /// </summary>
    public interface IExcelWorkbookReader
    {
        /// <summary>
        /// Reads worksheet rows according to the supplied options.
        /// </summary>
        IReadOnlyList<T> ReadRows<T>(Stream workbook, ExcelReadOptions<T> options);

        /// <summary>
        /// Reads and filters worksheet rows according to the supplied options and predicate.
        /// </summary>
        IReadOnlyList<T> QueryRows<T>(Stream workbook, ExcelReadOptions<T> options, Func<T, bool> predicate);
    }
}
