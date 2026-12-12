using System;
using System.Collections.Generic;
using System.Linq;
using Dapper;
using JayCo413.DataManager.GeneralDatabase;

namespace JayCo413.DataManager.Migration
{
    /// <summary>
    /// Persists and queries migration history records to coordinate execution of database partials.
    /// </summary>
    public sealed class DatabaseMigrationHistoryStore : BaseRepository
    {
        private const string HistoryTableName = "DatabasePartialHistory";

        /// <summary>
        /// Initializes a new instance of the <see cref="DatabaseMigrationHistoryStore"/> class.
        /// </summary>
        /// <param name="connectionFactory">The connection factory used to access the migration history store.</param>
        public DatabaseMigrationHistoryStore(DbConnectionFactory connectionFactory)
            : base(connectionFactory)
        {
        }

        /// <summary>
        /// Ensures that the migration history table exists for the current database provider.
        /// </summary>
        public void EnsureHistoryTable()
        {
            using var connection = OpenConnection();
            var ddl = Provider.BuildEnsureMigrationHistoryTableSql(HistoryTableName);
            connection.Execute(ddl);
        }

        /// <summary>
        /// Retrieves the set of partial script names that have already been executed for a folder.
        /// </summary>
        /// <param name="folderName">The logical folder name used to group partial scripts.</param>
        /// <returns>A case-insensitive set of executed partial names.</returns>
        public ISet<string> GetExecutedPartialNames(string folderName)
        {
            if (string.IsNullOrWhiteSpace(folderName))
            {
                throw new ArgumentException("Folder name is required.", nameof(folderName));
            }

            using var connection = OpenConnection();

            var rows = connection.Query<string>(
                Provider.BuildSelectExecutedPartialNamesSql(HistoryTableName),
                new { FolderName = folderName });

            return new HashSet<string>(rows, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Records that a specific partial script has been executed for a folder.
        /// </summary>
        /// <param name="folderName">The logical folder name used to group partial scripts.</param>
        /// <param name="partialName">The name of the partial script that was applied.</param>
        public void RecordPartialExecution(string folderName, string partialName)
        {
            if (string.IsNullOrWhiteSpace(folderName))
            {
                throw new ArgumentException("Folder name is required.", nameof(folderName));
            }

            if (string.IsNullOrWhiteSpace(partialName))
            {
                throw new ArgumentException("Partial name is required.", nameof(partialName));
            }

            using var connection = OpenConnection();

            connection.Execute(
                Provider.BuildRecordPartialExecutionSql(HistoryTableName),
                new { FolderName = folderName, PartialName = partialName });
        }
    }
}
