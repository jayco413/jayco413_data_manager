using System;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;

namespace JayCo413.DataManager.GeneralDatabase
{
    /// <summary>
    /// Base class for repositories that support paged, searchable, sortable queries.
    /// Encapsulates the template for:
    ///   - normalizing paging + search
    ///   - building a provider-appropriate SQL statement
    ///   - executing a paged query
    /// Concrete repositories provide:
    ///   - how to read query options (page/search/sort)
    ///   - ORDER BY clause
    ///   - full search SQL (can internally use SelectSql for providers)
    ///   - mapping from raw rows to DTOs
    /// </summary>
    public abstract class PagedSearchRepositoryBase<TQueryOptions, TSortField, TDto> : BaseRepository
    {
        /// <summary>
        /// Holds normalized paging, sorting, and search settings for a query execution.
        /// </summary>
        protected sealed class SearchContext
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="SearchContext"/> class.
            /// </summary>
            /// <param name="pageNumber">The normalized page number (1-based).</param>
            /// <param name="pageSize">The normalized page size.</param>
            /// <param name="offset">The calculated row offset.</param>
            /// <param name="hasSearch">Whether a search term was provided.</param>
            /// <param name="searchPattern">The normalized search pattern for LIKE clauses.</param>
            /// <param name="searchStatus">Optional search status filter (for active/inactive searches).</param>
            /// <param name="orderByClause">The resolved ORDER BY clause (without the ORDER BY keyword).</param>
            public SearchContext(
                int pageNumber,
                int pageSize,
                int offset,
                bool hasSearch,
                string? searchPattern,
                string? searchStatus,
                string orderByClause)
            {
                PageNumber = pageNumber;
                PageSize = pageSize;
                Offset = offset;
                HasSearch = hasSearch;
                SearchPattern = searchPattern;
                SearchStatus = searchStatus;
                OrderByClause = orderByClause;
            }

            /// <summary>
            /// Gets the normalized page number (1-based).
            /// </summary>
            public int PageNumber { get; }

            /// <summary>
            /// Gets the normalized page size.
            /// </summary>
            public int PageSize { get; }

            /// <summary>
            /// Gets the calculated row offset.
            /// </summary>
            public int Offset { get; }

            /// <summary>
            /// Gets a value indicating whether a search term was provided.
            /// </summary>
            public bool HasSearch { get; }

            /// <summary>
            /// Gets the normalized search pattern for LIKE clauses.
            /// </summary>
            public string? SearchPattern { get; }

            /// <summary>
            /// Gets the optional search status filter (for active/inactive searches).
            /// </summary>
            public string? SearchStatus { get; }

            /// <summary>
            /// Gets the resolved ORDER BY clause (without the ORDER BY keyword).
            /// </summary>
            public string OrderByClause { get; }
        }

        private readonly int _defaultPageSize;
        private readonly int _maxPageSize;

        /// <summary>
        /// Initializes a new instance of the <see cref="PagedSearchRepositoryBase{TQueryOptions, TSortField, TDto}"/> class.
        /// </summary>
        /// <param name="connectionFactory">The factory used to create database connections.</param>
        /// <param name="defaultPageSize">The default page size when none is provided.</param>
        /// <param name="maxPageSize">The maximum page size that can be requested.</param>
        protected PagedSearchRepositoryBase(
            DbConnectionFactory connectionFactory,
            int defaultPageSize,
            int maxPageSize)
            : base(connectionFactory)
        {
            if (defaultPageSize <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(defaultPageSize));
            }

            if (maxPageSize < defaultPageSize)
            {
                throw new ArgumentOutOfRangeException(nameof(maxPageSize));
            }

            _defaultPageSize = defaultPageSize;
            _maxPageSize = maxPageSize;
        }

        /// <summary>
        /// Public search entry point. This method is defined here so that
        /// all concrete repositories share the exact same public shape.
        /// </summary>
        public async Task<PagedResult<TDto>> SearchAsync(
            TQueryOptions options,
            CancellationToken cancellationToken)
        {
            if (options is null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            return await SearchInternalAsync(options, cancellationToken)
                .ConfigureAwait(false);
        }

        /// <summary>
        /// Template method that drives a paged search. Concrete repositories
        /// customize behavior via the protected abstract/virtual methods.
        /// </summary>
        protected async Task<PagedResult<TDto>> SearchInternalAsync(
            TQueryOptions options,
            CancellationToken cancellationToken)
        {
            var rawPageNumber = GetPageNumber(options);
            var rawPageSize = GetPageSize(options);
            var rawSearchTerm = GetSearchTerm(options);

            var paging = PagingOptionsNormalizer.Normalize(
                rawPageNumber,
                rawPageSize,
                _defaultPageSize,
                _maxPageSize);

            var search = SearchTermNormalizer.Normalize(rawSearchTerm);

            var sortField = GetSortField(options);
            var sortDescending = GetSortDescending(options);
            var searchStatus = GetSearchStatus(options);

            var orderByClause = BuildOrderByClause(sortField, sortDescending);

            var ctx = new SearchContext(
                paging.PageNumber,
                paging.PageSize,
                paging.Offset,
                search.HasSearch,
                search.Pattern,
                searchStatus,
                orderByClause);

            var sql = BuildSearchQuery(ctx, options);
            var parameters = BuildParameters(ctx, options);

            using var connection = await OpenConnectionAsync(cancellationToken)
                .ConfigureAwait(false);

            return await ExecutePagedQueryAsync(connection, sql, ctx, parameters, cancellationToken)
                .ConfigureAwait(false);
        }

        /// <summary>
        /// Optional search "status" (e.g. "active"/"inactive"). Default is null.
        /// Override in repositories that support a status filter.
        /// </summary>
        protected virtual string? GetSearchStatus(TQueryOptions options) => null;

        /// <summary>
        /// Builds the ORDER BY clause (excluding the "ORDER BY" keyword) for the given sort field.
        /// </summary>
        protected abstract string BuildOrderByClause(TSortField sortField, bool sortDescending);

        /// <summary>
        /// Builds the full search SQL string, including paging and total-count queries.
        /// Implementation can internally call SelectSql(...) to pick provider-specific SQL.
        /// </summary>
        protected abstract string BuildSearchQuery(SearchContext context, TQueryOptions options);

        /// <summary>
        /// Builds an object with parameters to be passed into Dapper.
        /// Default implementation covers the common case: HasSearch, SearchPattern, Offset, PageSize,
        /// with optional SearchStatus (for "active"/"inactive" repos).
        /// Override if you need more parameters derived from options.
        /// </summary>
        protected virtual object BuildParameters(SearchContext ctx, TQueryOptions options)
        {
            return new
            {
                HasSearch = ctx.HasSearch ? 1 : 0,
                SearchPattern = ctx.SearchPattern,
                SearchStatus = ctx.SearchStatus,
                Offset = ctx.Offset,
                PageSize = ctx.PageSize,
            };
        }

        /// <summary>
        /// Executes the actual paged query and maps results to the final DTOs.
        /// Implementations typically call an appropriate PagedQueryExecutor.QueryWithRelatedAsync(...)
        /// and then project to PagedResult&lt;TDto&gt;.
        /// </summary>
        protected abstract Task<PagedResult<TDto>> ExecutePagedQueryAsync(
            DbConnection connection,
            string sql,
            SearchContext ctx,
            object parameters,
            CancellationToken cancellationToken);

        /// <summary>
        /// Reads the requested page number from the supplied query options.
        /// </summary>
        /// <param name="options">The raw query options provided by the caller.</param>
        /// <returns>The requested page number.</returns>
        protected abstract int GetPageNumber(TQueryOptions options);

        /// <summary>
        /// Reads the requested page size from the supplied query options.
        /// </summary>
        /// <param name="options">The raw query options provided by the caller.</param>
        /// <returns>The requested page size.</returns>
        protected abstract int GetPageSize(TQueryOptions options);

        /// <summary>
        /// Extracts the raw search term from the supplied query options.
        /// </summary>
        /// <param name="options">The raw query options provided by the caller.</param>
        /// <returns>The search term to normalize.</returns>
        protected abstract string? GetSearchTerm(TQueryOptions options);

        /// <summary>
        /// Resolves the sort field requested by the caller.
        /// </summary>
        /// <param name="options">The raw query options provided by the caller.</param>
        /// <returns>The requested sort field.</returns>
        protected abstract TSortField GetSortField(TQueryOptions options);

        /// <summary>
        /// Determines whether the sort order should be descending.
        /// </summary>
        /// <param name="options">The raw query options provided by the caller.</param>
        /// <returns><see langword="true"/> when the sort should be descending; otherwise <see langword="false"/>.</returns>
        protected abstract bool GetSortDescending(TQueryOptions options);
    }
}
