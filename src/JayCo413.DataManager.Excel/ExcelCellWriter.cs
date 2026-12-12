using System.Globalization;
using ClosedXML.Excel;

namespace JayCo413.DataManager.Excel
{
    internal static class ExcelCellWriter
    {
        private const string DefaultDateFormat = "dd MMM yyyy";
        private const string DefaultDateTimeFormat = "dd MMM yyyy HH:mm:ss";

        public static void WriteCellValue(IXLCell cell, object? value, ExcelCellType cellType)
        {
            if (value is null)
            {
                cell.Clear(XLClearOptions.Contents);

                if (cellType == ExcelCellType.Text)
                {
                    cell.Style.NumberFormat.Format = "@";
                }

                return;
            }

            if (cellType == ExcelCellType.Text)
            {
                cell.Value = value.ToString() ?? string.Empty;
                cell.Style.NumberFormat.Format = "@";
                return;
            }

            switch (value)
            {
                case sbyte numericValue:
                    cell.Value = numericValue;
                    return;
                case byte numericValue:
                    cell.Value = numericValue;
                    return;
                case short numericValue:
                    cell.Value = numericValue;
                    return;
                case ushort numericValue:
                    cell.Value = numericValue;
                    return;
                case int numericValue:
                    cell.Value = numericValue;
                    return;
                case uint numericValue:
                    cell.Value = numericValue;
                    return;
                case long numericValue:
                    cell.Value = numericValue;
                    return;
                case ulong numericValue:
                    cell.Value = numericValue.ToString();
                    return;
                case float numericValue:
                    cell.Value = numericValue;
                    return;
                case double numericValue:
                    cell.Value = numericValue;
                    return;
                case decimal numericValue:
                    cell.Value = numericValue;
                    return;
                case bool boolValue:
                    cell.Value = boolValue;
                    return;
                case DateTime dateTime:
                    cell.Value = dateTime;
                    cell.Style.DateFormat.Format = dateTime.TimeOfDay == TimeSpan.Zero
                        ? DefaultDateFormat
                        : DefaultDateTimeFormat;
                    return;
                case DateTimeOffset dateTimeOffset:
                    cell.Value = dateTimeOffset.ToString("O", CultureInfo.InvariantCulture);
                    cell.Style.NumberFormat.Format = "@";
                    return;
                default:
                    cell.Value = value.ToString() ?? string.Empty;
                    return;
            }
        }
    }
}
