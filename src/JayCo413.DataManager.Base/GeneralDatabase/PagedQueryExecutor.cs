using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using Dapper;

namespace JayCo413.DataManager.GeneralDatabase
{
    /// <summary>
    /// Helper methods for executing paged queries using Dapper and mapping the results.
    /// </summary>
    public static class PagedQueryExecutor
    {
        /// <summary>
        /// Executes a paged query and returns items with the total count.
        /// </summary>
        /// <typeparam name="TItem">The record type to materialize.</typeparam>
        /// <param name="connection">The open database connection.</param>
        /// <param name="sql">The SQL statement that returns rows followed by the total count.</param>
        /// <param name="parameters">The parameters to pass to the query.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The paged query result.</returns>
        public static async Task<PagedQueryResult<TItem>> QueryAsync<TItem>(
            DbConnection connection,
            string sql,
            object? parameters,
            CancellationToken cancellationToken)
        {
            if (connection is null)
            {
                throw new ArgumentNullException(nameof(connection));
            }

            using var grid = await connection.QueryMultipleAsync(
                    new CommandDefinition(sql, parameters, cancellationToken: cancellationToken))
                .ConfigureAwait(false);

            var items = (await grid.ReadAsync<TItem>().ConfigureAwait(false)).AsList();
            var total = await grid.ReadSingleAsync<int>().ConfigureAwait(false);

            return new PagedQueryResult<TItem>
            {
                Items = items,
                TotalCount = total,
            };
        }

        /// <summary>
        /// Executes a paged query that also returns a related collection for each item.
        /// </summary>
        /// <typeparam name="TItem">The primary record type.</typeparam>
        /// <typeparam name="TRelated1">The related record type.</typeparam>
        /// <param name="connection">The open database connection.</param>
        /// <param name="sql">The SQL statement that returns rows, total count, and related records.</param>
        /// <param name="parameters">The parameters to pass to the query.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The paged query result with related records.</returns>
        public static async Task<PagedQueryResultWithRelated<TItem, TRelated1>> QueryWithRelatedAsync<TItem, TRelated1>(
            DbConnection connection,
            string sql,
            object? parameters,
            CancellationToken cancellationToken)
        {
            if (connection is null)
            {
                throw new ArgumentNullException(nameof(connection));
            }

            using var grid = await connection.QueryMultipleAsync(
                    new CommandDefinition(sql, parameters, cancellationToken: cancellationToken))
                .ConfigureAwait(false);

            var items = (await grid.ReadAsync<TItem>().ConfigureAwait(false)).AsList();
            var total = await grid.ReadSingleAsync<int>().ConfigureAwait(false);
            var related1 = (await grid.ReadAsync<TRelated1>().ConfigureAwait(false)).AsList();

            return new PagedQueryResultWithRelated<TItem, TRelated1>
            {
                Items = items,
                TotalCount = total,
                Related1 = related1,
            };
        }

        /// <summary>
        /// Executes a paged query that also returns two related collections for each item.
        /// </summary>
        /// <typeparam name="TItem">The primary record type.</typeparam>
        /// <typeparam name="TRelated1">The first related record type.</typeparam>
        /// <typeparam name="TRelated2">The second related record type.</typeparam>
        /// <param name="connection">The open database connection.</param>
        /// <param name="sql">The SQL statement that returns rows, total count, and related records.</param>
        /// <param name="parameters">The parameters to pass to the query.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The paged query result with related collections.</returns>
        public static async Task<PagedQueryResultWithRelated2<TItem, TRelated1, TRelated2>> QueryWithRelatedAsync<TItem, TRelated1, TRelated2>(
            DbConnection connection,
            string sql,
            object? parameters,
            CancellationToken cancellationToken)
        {
            if (connection is null)
            {
                throw new ArgumentNullException(nameof(connection));
            }

            using var grid = await connection.QueryMultipleAsync(
                    new CommandDefinition(sql, parameters, cancellationToken: cancellationToken))
                .ConfigureAwait(false);

            var items = (await grid.ReadAsync<TItem>().ConfigureAwait(false)).AsList();
            var total = await grid.ReadSingleAsync<int>().ConfigureAwait(false);
            var related1 = (await grid.ReadAsync<TRelated1>().ConfigureAwait(false)).AsList();
            var related2 = (await grid.ReadAsync<TRelated2>().ConfigureAwait(false)).AsList();

            return new PagedQueryResultWithRelated2<TItem, TRelated1, TRelated2>
            {
                Items = items,
                TotalCount = total,
                Related1 = related1,
                Related2 = related2,
            };
        }
    }
}
