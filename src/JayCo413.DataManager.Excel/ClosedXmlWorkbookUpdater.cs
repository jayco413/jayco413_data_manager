using ClosedXML.Excel;

namespace JayCo413.DataManager.Excel
{
    /// <summary>
    /// Updates Excel workbooks with ClosedXML.
    /// </summary>
    public sealed class ClosedXmlWorkbookUpdater : IExcelWorkbookUpdater
    {
        /// <inheritdoc />
        public byte[] UpdateWorkbook<T>(Stream workbook, ExcelUpdateOptions<T> options)
        {
            ArgumentNullException.ThrowIfNull(workbook);
            ValidateOptions(options);

            using var xlsWorkbook = new XLWorkbook(workbook);
            var worksheet = ExcelWorksheetResolver.Resolve(xlsWorkbook, options.WorksheetName);
            var headerMap = ExcelWorksheetHeaders.GetHeaderMap(worksheet, options.HeaderRowNumber);
            var matchColumnNumber = ResolveRequiredColumn(headerMap, options.MatchColumnHeader);
            var updateColumns = ResolveUpdateColumns(worksheet, headerMap, options);
            var rowMap = BuildRowMap(worksheet, options.HeaderRowNumber + 1, matchColumnNumber);
            var lastRowNumber = Math.Max(worksheet.LastRowUsed()?.RowNumber() ?? options.HeaderRowNumber, options.HeaderRowNumber);

            foreach (var item in options.Rows)
            {
                var matchKey = ExcelMatchKey.Normalize(options.MatchValueSelector(item));
                if (string.IsNullOrWhiteSpace(matchKey))
                {
                    throw new InvalidOperationException("Excel update rows must provide a non-empty match value.");
                }

                if (!rowMap.TryGetValue(matchKey, out var rowNumber))
                {
                    if (!options.AppendMissingRows)
                    {
                        throw new InvalidOperationException($"Excel row with match value '{matchKey}' was not found.");
                    }

                    rowNumber = ++lastRowNumber;
                    rowMap[matchKey] = rowNumber;
                    ExcelCellWriter.WriteCellValue(worksheet.Cell(rowNumber, matchColumnNumber), options.MatchValueSelector(item), ExcelCellType.Auto);
                }

                foreach (var updateColumn in updateColumns)
                {
                    var value = updateColumn.Column.ValueSelector(item);
                    ExcelCellWriter.WriteCellValue(worksheet.Cell(rowNumber, updateColumn.ColumnNumber), value, updateColumn.Column.CellType);
                }
            }

            using var output = new MemoryStream();
            xlsWorkbook.SaveAs(output);
            return output.ToArray();
        }

        private static void ValidateOptions<T>(ExcelUpdateOptions<T> options)
        {
            ArgumentNullException.ThrowIfNull(options);
            ArgumentException.ThrowIfNullOrWhiteSpace(options.MatchColumnHeader);
            ArgumentNullException.ThrowIfNull(options.MatchValueSelector);
            ArgumentNullException.ThrowIfNull(options.Columns);
            ArgumentNullException.ThrowIfNull(options.Rows);

            if (options.HeaderRowNumber < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "Header row number must be one or greater.");
            }

            if (options.Columns.Count == 0)
            {
                throw new ArgumentException("At least one update column must be provided.", nameof(options));
            }
        }

        private static int ResolveRequiredColumn(IReadOnlyDictionary<string, int> headerMap, string header)
        {
            if (headerMap.TryGetValue(header.Trim(), out var columnNumber))
            {
                return columnNumber;
            }

            throw new InvalidOperationException($"Required Excel column '{header}' was not found.");
        }

        private static IReadOnlyList<ResolvedUpdateColumn<T>> ResolveUpdateColumns<T>(
            IXLWorksheet worksheet,
            Dictionary<string, int> headerMap,
            ExcelUpdateOptions<T> options)
        {
            var columns = new List<ResolvedUpdateColumn<T>>(options.Columns.Count);
            var nextColumnNumber = headerMap.Count == 0 ? 1 : headerMap.Values.Max() + 1;

            foreach (var column in options.Columns)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(column.Header);

                if (!headerMap.TryGetValue(column.Header.Trim(), out var columnNumber))
                {
                    if (!options.AddMissingColumns)
                    {
                        throw new InvalidOperationException($"Required Excel column '{column.Header}' was not found.");
                    }

                    columnNumber = nextColumnNumber++;
                    worksheet.Cell(options.HeaderRowNumber, columnNumber).Value = column.Header;
                    headerMap[column.Header.Trim()] = columnNumber;
                }

                columns.Add(new ResolvedUpdateColumn<T>(column, columnNumber));
            }

            return columns;
        }

        private static Dictionary<string, int> BuildRowMap(IXLWorksheet worksheet, int firstDataRowNumber, int matchColumnNumber)
        {
            var rowMap = new Dictionary<string, int>(StringComparer.Ordinal);
            var lastRowNumber = worksheet.LastRowUsed()?.RowNumber() ?? firstDataRowNumber - 1;

            for (var rowNumber = firstDataRowNumber; rowNumber <= lastRowNumber; rowNumber++)
            {
                var matchValue = ExcelCellReader.ReadCellValue(worksheet.Cell(rowNumber, matchColumnNumber));
                var matchKey = ExcelMatchKey.Normalize(matchValue);
                if (string.IsNullOrWhiteSpace(matchKey))
                {
                    continue;
                }

                if (!rowMap.TryAdd(matchKey, rowNumber))
                {
                    throw new InvalidOperationException($"Duplicate Excel row match value '{matchKey}' was found.");
                }
            }

            return rowMap;
        }

        private sealed record ResolvedUpdateColumn<T>(ExcelColumnDefinition<T> Column, int ColumnNumber);
    }
}
