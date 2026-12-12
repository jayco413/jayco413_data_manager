namespace JayCo413.DataManager.Excel
{
    internal static class ExcelWorksheetName
    {
        public static string Normalize(string worksheetName)
        {
            const string fallbackName = "Export";
            if (string.IsNullOrWhiteSpace(worksheetName))
            {
                return fallbackName;
            }

            var normalized = worksheetName
                .Trim()
                .Replace('[', '(')
                .Replace(']', ')')
                .Replace('*', '-')
                .Replace('?', '-')
                .Replace('/', '-')
                .Replace('\\', '-')
                .Replace(':', '-');

            if (normalized.Length > 31)
            {
                normalized = normalized[..31];
            }

            return string.IsNullOrWhiteSpace(normalized) ? fallbackName : normalized;
        }
    }
}
