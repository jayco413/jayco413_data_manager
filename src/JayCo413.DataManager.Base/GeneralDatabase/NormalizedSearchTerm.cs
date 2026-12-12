namespace JayCo413.DataManager.GeneralDatabase
{
    /// <summary>
    /// Represents a normalized search term with precomputed values for querying.
    /// </summary>
    public sealed class NormalizedSearchTerm
    {
        /// <summary>
        /// Gets the normalized search value (lowercase and trimmed).
        /// </summary>
        public string Value { get; init; } = string.Empty;

        /// <summary>
        /// Gets a value indicating whether a search term was provided.
        /// </summary>
        public bool HasSearch { get; init; }

        /// <summary>
        /// Gets the wildcard pattern suitable for LIKE clauses.
        /// </summary>
        public string Pattern { get; init; } = string.Empty;
    }
}
