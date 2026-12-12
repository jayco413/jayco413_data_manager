using System.Collections.Generic;

namespace JayCo413.DataManager.GeneralDatabase
{
    /// <summary>
    /// Represents a paged query result with a primary result set and two related sets.
    /// </summary>
    public sealed class PagedQueryResultWithRelated2<TItem, TRelated1, TRelated2>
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
        /// Gets the first related records associated with the current page of items.
        /// </summary>
        public IReadOnlyList<TRelated1> Related1 { get; init; } = new List<TRelated1>();

        /// <summary>
        /// Gets the second related records associated with the current page of items.
        /// </summary>
        public IReadOnlyList<TRelated2> Related2 { get; init; } = new List<TRelated2>();
    }
}
