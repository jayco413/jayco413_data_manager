namespace JayCo413.DataManager.Excel
{
    /// <summary>
    /// Updates existing Excel workbooks from typed rows.
    /// </summary>
    public interface IExcelWorkbookUpdater
    {
        /// <summary>
        /// Updates a workbook and returns the resulting workbook bytes.
        /// </summary>
        byte[] UpdateWorkbook<T>(Stream workbook, ExcelUpdateOptions<T> options);
    }
}
