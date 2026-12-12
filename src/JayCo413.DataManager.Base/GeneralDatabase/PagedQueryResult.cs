using System.Collections.Generic;

namespace JayCo413.DataManager.GeneralDatabase
{
    /// <summary>
    /// Represents the outcome of a paged query with a single result set.
    /// </summary>
    public sealed class PagedQueryResult<TItem>
    {
        /// <summary>
        /// Gets the items returned for the current page.
        /// </summary>
        public IReadOnlyList<TItem> Items { get; init; } = new List<TItem>();

        /// <summary>
        /// Gets the total number of records matching the query.
        /// </summary>
        public int TotalCount { get; init; }
    }
}
