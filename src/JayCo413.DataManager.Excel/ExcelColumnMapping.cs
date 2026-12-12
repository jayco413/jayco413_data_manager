namespace JayCo413.DataManager.Excel
{
    /// <summary>
    /// Maps a worksheet header to a typed row property.
    /// </summary>
    /// <typeparam name="T">The row type.</typeparam>
    public sealed class ExcelColumnMapping<T>
    {
        /// <summary>
        /// Gets the worksheet header text to match.
        /// </summary>
        public required string Header { get; init; }

        /// <summary>
        /// Gets the action that assigns the converted cell value to the row.
        /// </summary>
        public required Action<T, object?> ValueSetter { get; init; }

        /// <summary>
        /// Gets a value indicating whether the header must exist in the worksheet.
        /// </summary>
        public bool Required { get; init; } = true;

        /// <summary>
        /// Gets an optional value converter that runs before assignment.
        /// </summary>
        public Func<object?, object?>? Converter { get; init; }

        /// <summary>
        /// Creates a typed column mapping.
        /// </summary>
        public static ExcelColumnMapping<T> For<TValue>(
            string header,
            Action<T, TValue?> valueSetter,
            Func<object?, TValue?>? converter = null,
            bool required = true)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(header);
            ArgumentNullException.ThrowIfNull(valueSetter);

            return new ExcelColumnMapping<T>
            {
                Header = header,
                Required = required,
                Converter = value => converter is null
                    ? ExcelValueConverter.ConvertValue<TValue>(value)
                    : converter(value),
                ValueSetter = (row, value) => valueSetter(row, (TValue?)value)
            };
        }
    }
}
