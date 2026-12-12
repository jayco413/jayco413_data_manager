using ClosedXML.Excel;

namespace JayCo413.DataManager.Excel
{
    internal static class ExcelWorksheetResolver
    {
        public static IXLWorksheet Resolve(XLWorkbook workbook, string? worksheetName)
        {
            if (string.IsNullOrWhiteSpace(worksheetName))
            {
                return workbook.Worksheets.First();
            }

            return workbook.Worksheet(worksheetName);
        }
    }
}
