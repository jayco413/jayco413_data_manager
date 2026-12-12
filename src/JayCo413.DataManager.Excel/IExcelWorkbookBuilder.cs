namespace JayCo413.DataManager.Excel
{
    /// <summary>
    /// Builds new Excel workbooks from typed rows.
    /// </summary>
    public interface IExcelWorkbookBuilder
    {
        /// <summary>
        /// Builds a workbook containing a single worksheet.
        /// </summary>
        byte[] BuildWorkbook<T>(string worksheetName, IReadOnlyList<ExcelColumnDefinition<T>> columns, IReadOnlyList<T> rows);
    }
}
