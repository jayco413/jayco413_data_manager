namespace JayCo413.DataManager.GeneralDatabase
{
    /// <summary>
    /// Represents normalized paging options for a query.
    /// </summary>
    public sealed class PagingOptions
    {
        /// <summary>
        /// Gets the 1-based page number to retrieve.
        /// </summary>
        public int PageNumber { get; init; }

        /// <summary>
        /// Gets the number of items per page.
        /// </summary>
        public int PageSize { get; init; }

        /// <summary>
        /// Gets the calculated row offset for the query.
        /// </summary>
        public int Offset { get; init; }
    }
}
