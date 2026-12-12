namespace JayCo413.DataManager.Excel
{
    /// <summary>
    /// Defines how generated Excel cell values should be typed.
    /// </summary>
    public enum ExcelCellType
    {
        /// <summary>
        /// Infer the Excel cell type from the .NET value.
        /// </summary>
        Auto = 0,

        /// <summary>
        /// Write the value as Excel text.
        /// </summary>
        Text = 1
    }
}
