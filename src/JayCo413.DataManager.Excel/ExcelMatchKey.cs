using System.Globalization;

namespace JayCo413.DataManager.Excel
{
    internal static class ExcelMatchKey
    {
        public static string Normalize(object? value)
        {
            return value switch
            {
                null => string.Empty,
                DateTime dateTime => dateTime.ToString("O", CultureInfo.InvariantCulture),
                DateTimeOffset dateTimeOffset => dateTimeOffset.ToString("O", CultureInfo.InvariantCulture),
                IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture)?.Trim() ?? string.Empty,
                _ => value.ToString()?.Trim() ?? string.Empty
            };
        }
    }
}
