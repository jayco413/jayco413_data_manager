using System;
using System.Collections.Generic;

namespace JayCo413.DataManager.GeneralDatabase
{
    /// <summary>
    /// Represents a single page of results along with paging metadata.
    /// </summary>
    /// <typeparam name="T">The type of items contained in the page.</typeparam>
    public sealed class PagedResult<T>
    {
        /// <summary>
        /// Gets the items contained in the current page.
        /// </summary>
        public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();

        /// <summary>
        /// Gets the total number of items across all pages.
        /// </summary>
        public int TotalCount { get; init; }

        /// <summary>
        /// Gets the current page number (1-based).
        /// </summary>
        public int PageNumber { get; init; }

        /// <summary>
        /// Gets the size of each page.
        /// </summary>
        public int PageSize { get; init; }
    }
}
