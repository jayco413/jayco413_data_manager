using System.Collections.Generic;

namespace JayCo413.DataManager.GeneralDatabase
{
    /// <summary>
    /// Represents a paged query result with a primary result set and one related set.
    /// </summary>
    public sealed class PagedQueryResultWithRelated<TItem, TRelated1>
    {
        /// <summary>
        /// Gets the items returned for the current page.
        /// </summary>
        public IReadOnlyList<TItem> Items { get; init; } = new List<TItem>();

        /// <summary>
        /// Gets the total number of records matching the query.
        /// </summary>
        public int TotalCount { get; init; }

        /// <summary>
        /// Gets the related records associated with the current page of items.
        /// </summary>
        public IReadOnlyList<TRelated1> Related1 { get; init; } = new List<TRelated1>();
    }
}
