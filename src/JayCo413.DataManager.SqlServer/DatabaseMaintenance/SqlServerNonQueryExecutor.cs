using System;
using System.Data;
using JayCo413.DataManager.GeneralDatabase;
using JayCo413.DataManager.SqlServer;
using Microsoft.Data.SqlClient;

namespace JayCo413.DataManager.DatabaseMaintenance
{
    /// <summary>
    /// Executes non-query SQL commands against SQL Server using library abstractions.
    /// </summary>
    public class SqlServerNonQueryExecutor
    {
        /// <summary>
        /// Executes a SQL non-query command using the provided connection string.
        /// </summary>
        /// <param name="connectionString">The SQL Server connection string.</param>
        /// <param name="sql">The SQL to execute.</param>
        public virtual void Execute(string connectionString, string sql)
        {
            Execute(connectionString, sql, null);
        }

        /// <summary>
        /// Executes a SQL non-query command and forwards informational messages when available.
        /// </summary>
        /// <param name="connectionString">The SQL Server connection string.</param>
        /// <param name="sql">The SQL to execute.</param>
        /// <param name="infoMessageCallback">Receives SQL Server informational messages.</param>
        public virtual void Execute(string connectionString, string sql, Action<string>? infoMessageCallback)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("Connection string is required.", nameof(connectionString));
            }

            if (string.IsNullOrWhiteSpace(sql))
            {
                throw new ArgumentException("SQL is required.", nameof(sql));
            }

            var factory = new DbConnectionFactory(SqlServerDbProvider.Instance, connectionString);
            using var connection = factory.CreateConnection();
            using var command = connection.CreateCommand();
            if (connection is SqlConnection sqlConnection && infoMessageCallback is not null)
            {
                sqlConnection.FireInfoMessageEventOnUserErrors = true;
                sqlConnection.InfoMessage += (_, args) =>
                {
                    foreach (SqlError error in args.Errors)
                    {
                        if (!string.IsNullOrWhiteSpace(error.Message))
                        {
                            infoMessageCallback(error.Message);
                        }
                    }
                };
            }

            command.CommandType = CommandType.Text;
            command.CommandText = sql;
            command.CommandTimeout = 0;
            connection.Open();
            command.ExecuteNonQuery();
        }
    }
}
