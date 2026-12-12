using System;

namespace JayCo413.DataManager.GeneralDatabase
{
    /// <summary>
    /// Normalizes paging parameters to enforce defaults and maximums.
    /// </summary>
    public static class PagingOptionsNormalizer
    {
        /// <summary>
        /// Normalizes the provided paging values, applying defaults and caps as needed.
        /// </summary>
        /// <param name="pageNumber">The requested page number.</param>
        /// <param name="pageSize">The requested page size.</param>
        /// <param name="defaultPageSize">The default page size to use when a valid size is not supplied.</param>
        /// <param name="maxPageSize">An optional maximum page size limit.</param>
        /// <returns>A normalized <see cref="PagingOptions"/> instance.</returns>
        public static PagingOptions Normalize(int pageNumber, int pageSize, int defaultPageSize, int? maxPageSize = null)
        {
            var normalizedPageNumber = pageNumber <= 0 ? 1 : pageNumber;

            int normalizedPageSize;
            if (pageSize <= 0)
            {
                normalizedPageSize = defaultPageSize;
            }
            else if (maxPageSize.HasValue)
            {
                normalizedPageSize = Math.Min(pageSize, maxPageSize.Value);
            }
            else
            {
                normalizedPageSize = defaultPageSize;
            }

            return new PagingOptions
            {
                PageNumber = normalizedPageNumber,
                PageSize = normalizedPageSize,
                Offset = (normalizedPageNumber - 1) * normalizedPageSize,
            };
        }
    }
}
