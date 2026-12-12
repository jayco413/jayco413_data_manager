using ClosedXML.Excel;

namespace JayCo413.DataManager.Excel
{
    internal static class ExcelWorksheetHeaders
    {
        public static Dictionary<string, int> GetHeaderMap(IXLWorksheet worksheet, int headerRowNumber)
        {
            var headerMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var headerRow = worksheet.Row(headerRowNumber);
            var firstCell = headerRow.FirstCellUsed();
            var lastCell = headerRow.LastCellUsed();

            if (firstCell is null || lastCell is null)
            {
                return headerMap;
            }

            for (var columnNumber = firstCell.Address.ColumnNumber; columnNumber <= lastCell.Address.ColumnNumber; columnNumber++)
            {
                var header = worksheet.Cell(headerRowNumber, columnNumber).GetString().Trim();
                if (!string.IsNullOrWhiteSpace(header) && !headerMap.ContainsKey(header))
                {
                    headerMap.Add(header, columnNumber);
                }
            }

            return headerMap;
        }
    }
}
