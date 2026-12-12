using System.Globalization;

namespace JayCo413.DataManager.Excel
{
    internal static class ExcelValueConverter
    {
        public static TValue? ConvertValue<TValue>(object? value)
        {
            if (value is null)
            {
                return default;
            }

            if (value is string text && string.IsNullOrWhiteSpace(text))
            {
                return default;
            }

            var targetType = Nullable.GetUnderlyingType(typeof(TValue)) ?? typeof(TValue);
            var convertedValue = ConvertValue(value, targetType);
            return (TValue?)convertedValue;
        }

        private static object? ConvertValue(object value, Type targetType)
        {
            if (targetType == typeof(string))
            {
                return value.ToString();
            }

            if (targetType == typeof(DateTime))
            {
                return ConvertToDateTime(value);
            }

            if (targetType == typeof(DateTimeOffset))
            {
                return ConvertToDateTimeOffset(value);
            }

            if (targetType == typeof(bool))
            {
                return ConvertToBoolean(value);
            }

            if (targetType == typeof(Guid))
            {
                return Guid.Parse(value.ToString() ?? string.Empty);
            }

            if (targetType.IsEnum)
            {
                return Enum.Parse(targetType, value.ToString() ?? string.Empty, ignoreCase: true);
            }

            return System.Convert.ChangeType(value, targetType, CultureInfo.InvariantCulture);
        }

        private static DateTime ConvertToDateTime(object value)
        {
            return value switch
            {
                DateTime dateTime => dateTime,
                DateTimeOffset dateTimeOffset => dateTimeOffset.DateTime,
                double numericValue => DateTime.FromOADate(numericValue),
                float numericValue => DateTime.FromOADate(numericValue),
                decimal numericValue => DateTime.FromOADate((double)numericValue),
                _ => DateTime.Parse(value.ToString() ?? string.Empty, CultureInfo.InvariantCulture)
            };
        }

        private static DateTimeOffset ConvertToDateTimeOffset(object value)
        {
            return value switch
            {
                DateTimeOffset dateTimeOffset => dateTimeOffset,
                DateTime dateTime => ToUtcDateTimeOffset(dateTime),
                double numericValue => ToUtcDateTimeOffset(DateTime.FromOADate(numericValue)),
                float numericValue => ToUtcDateTimeOffset(DateTime.FromOADate(numericValue)),
                decimal numericValue => ToUtcDateTimeOffset(DateTime.FromOADate((double)numericValue)),
                _ => DateTimeOffset.Parse(value.ToString() ?? string.Empty, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal)
            };
        }

        private static DateTimeOffset ToUtcDateTimeOffset(DateTime dateTime)
        {
            return new DateTimeOffset(DateTime.SpecifyKind(dateTime, DateTimeKind.Unspecified), TimeSpan.Zero);
        }

        private static bool ConvertToBoolean(object value)
        {
            if (value is bool boolValue)
            {
                return boolValue;
            }

            var text = value.ToString()?.Trim().ToLowerInvariant();
            return text switch
            {
                "1" => true,
                "0" => false,
                "yes" => true,
                "no" => false,
                _ => bool.Parse(text ?? string.Empty)
            };
        }
    }
}
