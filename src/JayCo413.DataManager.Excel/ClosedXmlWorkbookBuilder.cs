using ClosedXML.Excel;

namespace JayCo413.DataManager.Excel
{
    /// <summary>
    /// Builds Excel workbooks with ClosedXML.
    /// </summary>
    public sealed class ClosedXmlWorkbookBuilder : IExcelWorkbookBuilder
    {
        /// <inheritdoc />
        public byte[] BuildWorkbook<T>(string worksheetName, IReadOnlyList<ExcelColumnDefinition<T>> columns, IReadOnlyList<T> rows)
        {
            ArgumentNullException.ThrowIfNull(columns);
            ArgumentNullException.ThrowIfNull(rows);

            if (columns.Count == 0)
            {
                throw new ArgumentException("At least one column must be provided.", nameof(columns));
            }

            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add(ExcelWorksheetName.Normalize(worksheetName));

            WriteHeader(sheet, columns);
            WriteRows(sheet, columns, rows);
            ApplySheetFormatting(sheet, columns.Count);

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        private static void WriteHeader<T>(IXLWorksheet sheet, IReadOnlyList<ExcelColumnDefinition<T>> columns)
        {
            for (var index = 0; index < columns.Count; index++)
            {
                var headerCell = sheet.Cell(1, index + 1);
                headerCell.Value = columns[index].Header;
            }
        }

        private static void WriteRows<T>(IXLWorksheet sheet, IReadOnlyList<ExcelColumnDefinition<T>> columns, IReadOnlyList<T> rows)
        {
            for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
            {
                var row = rows[rowIndex];
                var excelRow = rowIndex + 2;

                for (var columnIndex = 0; columnIndex < columns.Count; columnIndex++)
                {
                    var cell = sheet.Cell(excelRow, columnIndex + 1);
                    var rawValue = columns[columnIndex].ValueSelector(row);
                    ExcelCellWriter.WriteCellValue(cell, rawValue, columns[columnIndex].CellType);
                }
            }
        }

        private static void ApplySheetFormatting(IXLWorksheet sheet, int columnCount)
        {
            var headerRange = sheet.Range(1, 1, 1, columnCount);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#E7F2EC");

            sheet.SheetView.FreezeRows(1);
            sheet.Columns(1, columnCount).AdjustToContents();
            sheet.Range(1, 1, Math.Max(sheet.LastRowUsed()?.RowNumber() ?? 1, 1), columnCount).SetAutoFilter();
        }
    }
}
