using System.Data;
using System.Data.Common;
using System.Text.RegularExpressions;
using JayCo413.DataManager.GeneralDatabase;

namespace JayCo413.DataManager.Migration
{
    /// <summary>
    /// Executes SQL scripts against a database using a <see cref="DbConnectionFactory"/>.
    /// Handles GO batch separators in SQL Server-style scripts.
    /// </summary>
    public sealed class SqlScriptExecutor
    {
        private static readonly Regex BatchSeparator = new Regex(
            @"^\s*GO\s*$(?:\r?\n)?",
            RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private readonly DbConnectionFactory _connectionFactory;

        /// <summary>
        /// Initializes a new instance of the <see cref="SqlScriptExecutor"/> class.
        /// </summary>
        /// <param name="connectionFactory">The connection factory used to create database connections.</param>
        public SqlScriptExecutor(DbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        }

        /// <summary>
        /// Executes the supplied SQL content against the configured database.
        /// Empty or whitespace-only scripts are ignored.
        /// </summary>
        /// <param name="sqlContent">The SQL script to execute.</param>
        public void ExecuteScript(string sqlContent)
        {
            if (string.IsNullOrWhiteSpace(sqlContent))
            {
                return;
            }

            var batches = BatchSeparator.Split(sqlContent)
                .Where(b => !string.IsNullOrWhiteSpace(b))
                .ToList();

            using var connection = _connectionFactory.CreateConnection();
            connection.Open();

            foreach (var batch in batches)
            {
                try
                {
                    ExecuteBatch(connection, batch);
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException(
                        $"SQL batch execution failed. First 400 chars:\n{(batch.Length <= 400 ? batch : batch.Substring(0, 400))}",
                        ex);
                }
            }
        }

        private static void ExecuteBatch(DbConnection connection, string batch)
        {
            using var command = connection.CreateCommand();
            command.CommandType = CommandType.Text;
            command.CommandText = batch;
            command.ExecuteNonQuery();
        }
    }
}
