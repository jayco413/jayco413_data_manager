namespace JayCo413.DataManager.GeneralDatabase
{
    /// <summary>
    /// Provides helpers for cleaning and patternizing search terms.
    /// </summary>
    public static class SearchTermNormalizer
    {
        /// <summary>
        /// Normalizes the supplied search term into a <see cref="NormalizedSearchTerm"/> instance.
        /// </summary>
        /// <param name="searchTerm">The raw search term from the caller.</param>
        /// <returns>The normalized search term information.</returns>
        public static NormalizedSearchTerm Normalize(string? searchTerm)
        {
            var normalized = searchTerm?.Trim().ToLowerInvariant() ?? string.Empty;
            var hasSearch = !string.IsNullOrWhiteSpace(normalized);

            return new NormalizedSearchTerm
            {
                Value = normalized,
                HasSearch = hasSearch,
                Pattern = $"%{normalized}%",
            };
        }
    }
}
