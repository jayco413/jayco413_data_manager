using ClosedXML.Excel;

namespace JayCo413.DataManager.Excel
{
    internal static class ExcelCellReader
    {
        public static object? ReadCellValue(IXLCell cell)
        {
            var value = cell.Value;

            if (value.IsBlank)
            {
                return null;
            }

            if (value.IsBoolean)
            {
                return value.GetBoolean();
            }

            if (value.IsDateTime)
            {
                return value.GetDateTime();
            }

            if (value.IsTimeSpan)
            {
                return value.GetTimeSpan();
            }

            if (value.IsNumber)
            {
                return value.GetNumber();
            }

            if (value.IsText)
            {
                return value.GetText();
            }

            return cell.GetString();
        }
    }
}
