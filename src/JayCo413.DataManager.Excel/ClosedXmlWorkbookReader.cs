using ClosedXML.Excel;

namespace JayCo413.DataManager.Excel
{
    /// <summary>
    /// Reads Excel workbooks with ClosedXML.
    /// </summary>
    public sealed class ClosedXmlWorkbookReader : IExcelWorkbookReader
    {
        /// <inheritdoc />
        public IReadOnlyList<T> ReadRows<T>(Stream workbook, ExcelReadOptions<T> options)
        {
            ArgumentNullException.ThrowIfNull(workbook);
            ValidateOptions(options);

            using var xlsWorkbook = new XLWorkbook(workbook);
            var worksheet = ExcelWorksheetResolver.Resolve(xlsWorkbook, options.WorksheetName);
            var headerMap = ExcelWorksheetHeaders.GetHeaderMap(worksheet, options.HeaderRowNumber);
            var resolvedColumns = ResolveColumns(options, headerMap);
            var lastRowNumber = worksheet.LastRowUsed()?.RowNumber() ?? options.HeaderRowNumber;
            var rows = new List<T>();

            for (var rowNumber = options.FirstDataRowNumber; rowNumber <= lastRowNumber; rowNumber++)
            {
                var row = worksheet.Row(rowNumber);
                if (IsBlankMappedRow(row, resolvedColumns))
                {
                    if (options.StopAtFirstBlankRow)
                    {
                        break;
                    }

                    continue;
                }

                var item = options.RowFactory();
                foreach (var resolvedColumn in resolvedColumns)
                {
                    if (resolvedColumn.ColumnNumber is null)
                    {
                        continue;
                    }

                    var rawValue = ExcelCellReader.ReadCellValue(row.Cell(resolvedColumn.ColumnNumber.Value));
                    var convertedValue = resolvedColumn.Mapping.Converter is null
                        ? rawValue
                        : resolvedColumn.Mapping.Converter(rawValue);
                    resolvedColumn.Mapping.ValueSetter(item, convertedValue);
                }

                if (options.RowFilter is null || options.RowFilter(item))
                {
                    rows.Add(item);
                }
            }

            return rows;
        }

        /// <inheritdoc />
        public IReadOnlyList<T> QueryRows<T>(Stream workbook, ExcelReadOptions<T> options, Func<T, bool> predicate)
        {
            ArgumentNullException.ThrowIfNull(options);
            ArgumentNullException.ThrowIfNull(predicate);

            var readOptions = new ExcelReadOptions<T>
            {
                WorksheetName = options.WorksheetName,
                HeaderRowNumber = options.HeaderRowNumber,
                FirstDataRowNumber = options.FirstDataRowNumber,
                RowFactory = options.RowFactory,
                Columns = options.Columns,
                StopAtFirstBlankRow = options.StopAtFirstBlankRow,
                RowFilter = options.RowFilter is null
                    ? predicate
                    : row => options.RowFilter(row) && predicate(row)
            };

            return ReadRows(workbook, readOptions);
        }

        private static void ValidateOptions<T>(ExcelReadOptions<T> options)
        {
            ArgumentNullException.ThrowIfNull(options);
            ArgumentNullException.ThrowIfNull(options.RowFactory);
            ArgumentNullException.ThrowIfNull(options.Columns);

            if (options.HeaderRowNumber < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "Header row number must be one or greater.");
            }

            if (options.FirstDataRowNumber <= options.HeaderRowNumber)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "First data row number must be after the header row.");
            }

            if (options.Columns.Count == 0)
            {
                throw new ArgumentException("At least one column mapping must be provided.", nameof(options));
            }
        }

        private static IReadOnlyList<ResolvedColumn<T>> ResolveColumns<T>(
            ExcelReadOptions<T> options,
            IReadOnlyDictionary<string, int> headerMap)
        {
            var resolvedColumns = new List<ResolvedColumn<T>>(options.Columns.Count);
            foreach (var mapping in options.Columns)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(mapping.Header);

                if (headerMap.TryGetValue(mapping.Header.Trim(), out var columnNumber))
                {
                    resolvedColumns.Add(new ResolvedColumn<T>(mapping, columnNumber));
                    continue;
                }

                if (mapping.Required)
                {
                    throw new InvalidOperationException($"Required Excel column '{mapping.Header}' was not found.");
                }

                resolvedColumns.Add(new ResolvedColumn<T>(mapping, null));
            }

            return resolvedColumns;
        }

        private static bool IsBlankMappedRow<T>(IXLRow row, IReadOnlyList<ResolvedColumn<T>> resolvedColumns)
        {
            foreach (var resolvedColumn in resolvedColumns)
            {
                if (resolvedColumn.ColumnNumber is null)
                {
                    continue;
                }

                var cellValue = ExcelCellReader.ReadCellValue(row.Cell(resolvedColumn.ColumnNumber.Value));
                if (cellValue is not null && !string.IsNullOrWhiteSpace(cellValue.ToString()))
                {
                    return false;
                }
            }

            return true;
        }

        private sealed record ResolvedColumn<T>(ExcelColumnMapping<T> Mapping, int? ColumnNumber);
    }
}
