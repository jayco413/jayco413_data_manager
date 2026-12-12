using System;
using System.Collections.Generic;
using System.Data.Common;

namespace JayCo413.DataManager.GeneralDatabase
{
    /// <summary>
    /// Provides common connection management helpers for repository implementations.
    /// </summary>
    public abstract class BaseRepository
    {
        private readonly DbConnectionFactory _connectionFactory;

        /// <summary>
        /// Initializes a new instance of the <see cref="BaseRepository"/> class.
        /// </summary>
        /// <param name="connectionFactory">The factory used to create database connections.</param>
        protected BaseRepository(DbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory
                ?? throw new ArgumentNullException(nameof(connectionFactory));
        }

        /// <summary>
        /// Gets the database provider associated with the current connection factory.
        /// </summary>
        protected DbProvider Provider => _connectionFactory.Provider;

        /// <summary>
        /// Selects the appropriate SQL command text based on the database provider.
        /// </summary>
        /// <param name="sqlByProvider">A map of provider to SQL text.</param>
        /// <returns>The selected SQL command text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="sqlByProvider"/> is <c>null</c>.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the provider is not present in the map.</exception>
        protected string SelectSql(IReadOnlyDictionary<DbProvider, string> sqlByProvider)
        {
            if (sqlByProvider is null)
            {
                throw new ArgumentNullException(nameof(sqlByProvider));
            }

            if (!sqlByProvider.TryGetValue(Provider, out var sql))
            {
                throw new InvalidOperationException($"No SQL provided for provider: {Provider}");
            }

            return sql;
        }

        /// <summary>
        /// Selects the appropriate SQL command text based on the database provider.
        /// </summary>
        /// <param name="firstProviderSql">The SQL command text for the first legacy provider variant.</param>
        /// <param name="secondProviderSql">The SQL command text for the second legacy provider variant.</param>
        /// <returns>The selected SQL command text.</returns>
        /// <exception cref="NotSupportedException">Thrown when the provider does not support legacy two-variant selection.</exception>
        protected string SelectSql(string firstProviderSql, string secondProviderSql)
        {
            return Provider.SelectLegacySqlVariant(firstProviderSql, secondProviderSql);
        }

        /// <summary>
        /// Creates and opens a database connection for use by repository operations.
        /// </summary>
        /// <returns>An open <see cref="DbConnection"/> that the caller must dispose.</returns>
        protected Task<DbConnection> OpenConnectionAsync()
        {
            return OpenConnectionAsync(CancellationToken.None);
        }

        /// <summary>
        /// Creates and opens a database connection for use by repository operations.
        /// </summary>
        /// <param name="cancellationToken">A token to observe while opening the connection.</param>
        /// <returns>An open <see cref="DbConnection"/> that the caller must dispose.</returns>
        protected async Task<DbConnection> OpenConnectionAsync(CancellationToken cancellationToken)
        {
            var conn = _connectionFactory.CreateConnection();
            await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
            return conn;
        }

        /// <summary>
        /// Creates and opens a synchronous database connection for use by repository operations.
        /// </summary>
        /// <returns>An open <see cref="DbConnection"/> that the caller must dispose.</returns>
        protected DbConnection OpenConnection()
        {
            var conn = _connectionFactory.CreateConnection();
            conn.Open();
            return conn;
        }

        /// <summary>
        /// Executes the specified work within a transaction, which is committed if the work
        /// completes successfully, or rolled back if an exception occurs.
        /// </summary>
        /// <typeparam name="T">The return type of the work.</typeparam>
        /// <param name="connection">The database connection to use.</param>
        /// <param name="work">The work to execute.</param>
        /// <param name="cancellationToken">A token to observe while waiting for the task to complete.</param>
        /// <returns>A task that represents the asynchronous operation. The value of the TResult
        /// parameter contains the return value of the work.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="connection"/> or <paramref name="work"/> is <c>null</c>.
        /// </exception>
        protected async Task<T> ExecuteInTransactionAsync<T>(
            DbConnection connection,
            Func<DbConnection, DbTransaction, CancellationToken, Task<T>> work,
            CancellationToken cancellationToken)
        {
            if (connection is null)
            {
                throw new ArgumentNullException(nameof(connection));
            }

            if (work is null)
            {
                throw new ArgumentNullException(nameof(work));
            }

            using var tx = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                var result = await work(connection, tx, cancellationToken).ConfigureAwait(false);
                await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
                return result;
            }
            catch
            {
                await tx.RollbackAsync(cancellationToken).ConfigureAwait(false);
                throw;
            }
        }

        /// <summary>
        /// Executes the specified work within a transaction, which is committed if the work
        /// completes successfully, or rolled back if an exception occurs.
        /// </summary>
        /// <param name="connection">The database connection to use.</param>
        /// <param name="work">The work to execute.</param>
        /// <param name="cancellationToken">A token to observe while waiting for the task to complete.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="connection"/> or <paramref name="work"/> is <c>null</c>.
        /// </exception>
        protected async Task ExecuteInTransactionAsync(
            DbConnection connection,
            Func<DbConnection, DbTransaction, CancellationToken, Task> work,
            CancellationToken cancellationToken)
        {
            await ExecuteInTransactionAsync<int>(
                    connection,
                    async (c, tx, ct) =>
                    {
                        await work(c, tx, ct).ConfigureAwait(false);
                        return 0;
                    },
                    cancellationToken)
                .ConfigureAwait(false);
        }
    }

}
