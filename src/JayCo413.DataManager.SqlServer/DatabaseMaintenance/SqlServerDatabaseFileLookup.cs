using System;
using System.Collections.Generic;
using System.IO;
using JayCo413.DataManager.GeneralDatabase;
using JayCo413.DataManager.SqlServer;

namespace JayCo413.DataManager.DatabaseMaintenance
{
    /// <summary>
    /// Reads SQL Server database file mappings for restore operations.
    /// </summary>
    public class SqlServerDatabaseFileLookup
    {
        /// <summary>
        /// Reads the logical and physical file mappings for the current database.
        /// </summary>
        /// <param name="connectionString">The SQL Server connection string.</param>
        /// <param name="databaseName">The database name whose files should be returned.</param>
        /// <returns>The database file mappings.</returns>
        public virtual IReadOnlyList<SqlServerDatabaseFile> GetDatabaseFiles(string connectionString, string databaseName)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("Connection string is required.", nameof(connectionString));
            }

            if (string.IsNullOrWhiteSpace(databaseName))
            {
                throw new ArgumentException("Database name is required.", nameof(databaseName));
            }

            var results = new List<SqlServerDatabaseFile>();
            var factory = new DbConnectionFactory(SqlServerDbProvider.Instance, connectionString);
            using var connection = factory.CreateConnection();
            using var command = connection.CreateCommand();
            command.CommandText = """
SELECT mf.name, mf.physical_name, mf.type_desc
FROM sys.master_files mf
INNER JOIN sys.databases d ON d.database_id = mf.database_id
WHERE d.name = @DatabaseName
""";
            var parameter = command.CreateParameter();
            parameter.ParameterName = "@DatabaseName";
            parameter.Value = databaseName;
            command.Parameters.Add(parameter);
            connection.Open();
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var logicalName = reader.IsDBNull(0) ? string.Empty : reader.GetString(0);
                var physicalName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                var fileType = reader.IsDBNull(2) ? string.Empty : reader.GetString(2);
                if (string.IsNullOrWhiteSpace(logicalName) || string.IsNullOrWhiteSpace(physicalName))
                {
                    continue;
                }

                results.Add(new SqlServerDatabaseFile
                {
                    LogicalName = logicalName,
                    PhysicalName = physicalName,
                    FileType = fileType
                });
            }

            return results;
        }

        /// <summary>
        /// Resolves the target restore file mappings for an existing or new database.
        /// </summary>
        /// <param name="connectionString">The SQL Server connection string.</param>
        /// <param name="databaseName">The target database name.</param>
        /// <param name="backupFilePath">The backup file path.</param>
        /// <returns>The resolved file mappings.</returns>
        public virtual IReadOnlyList<SqlServerDatabaseFile> GetRestoreTargetFiles(
            string connectionString,
            string databaseName,
            string backupFilePath)
        {
            var existingFiles = GetDatabaseFiles(connectionString, databaseName);
            if (existingFiles.Count > 0)
            {
                return existingFiles;
            }

            var backupFiles = GetBackupFiles(connectionString, backupFilePath);
            if (backupFiles.Count == 0)
            {
                return backupFiles;
            }

            var defaultPaths = GetInstanceDefaultPaths(connectionString);
            var resolvedFiles = new List<SqlServerDatabaseFile>();
            foreach (var backupFile in backupFiles)
            {
                var fileName = Path.GetFileName(backupFile.PhysicalName);
                if (string.IsNullOrWhiteSpace(fileName))
                {
                    fileName = backupFile.FileType.Equals("LOG", StringComparison.OrdinalIgnoreCase)
                        ? $"{databaseName}_log.ldf"
                        : $"{databaseName}.mdf";
                }

                var basePath = backupFile.FileType.Equals("LOG", StringComparison.OrdinalIgnoreCase)
                    ? defaultPaths.LogPath
                    : defaultPaths.DataPath;

                resolvedFiles.Add(new SqlServerDatabaseFile
                {
                    LogicalName = backupFile.LogicalName,
                    PhysicalName = Path.Combine(basePath, fileName),
                    FileType = backupFile.FileType
                });
            }

            return resolvedFiles;
        }

        /// <summary>
        /// Reads the logical and physical file mappings from a SQL Server backup file.
        /// </summary>
        /// <param name="connectionString">The SQL Server connection string.</param>
        /// <param name="backupFilePath">The backup file path.</param>
        /// <returns>The database file mappings stored in the backup.</returns>
        protected virtual IReadOnlyList<SqlServerDatabaseFile> GetBackupFiles(string connectionString, string backupFilePath)
        {
            if (string.IsNullOrWhiteSpace(backupFilePath))
            {
                throw new ArgumentException("Backup file path is required.", nameof(backupFilePath));
            }

            var results = new List<SqlServerDatabaseFile>();
            var factory = new DbConnectionFactory(SqlServerDbProvider.Instance, connectionString);
            using var connection = factory.CreateConnection();
            using var command = connection.CreateCommand();
            command.CommandText = $"RESTORE FILELISTONLY FROM DISK = N'{EscapeSqlLiteral(backupFilePath)}';";
            connection.Open();
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var logicalName = reader.IsDBNull(0) ? string.Empty : reader.GetString(0);
                var physicalName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                var fileType = reader.IsDBNull(2) ? string.Empty : reader.GetString(2);
                if (string.IsNullOrWhiteSpace(logicalName))
                {
                    continue;
                }

                results.Add(new SqlServerDatabaseFile
                {
                    LogicalName = logicalName,
                    PhysicalName = physicalName,
                    FileType = fileType
                });
            }

            return results;
        }

        /// <summary>
        /// Reads the default SQL Server data and log directory paths for the instance.
        /// </summary>
        /// <param name="connectionString">The SQL Server connection string.</param>
        /// <returns>The default SQL Server data and log directory paths.</returns>
        protected virtual SqlServerInstanceDefaultPaths GetInstanceDefaultPaths(string connectionString)
        {
            var factory = new DbConnectionFactory(SqlServerDbProvider.Instance, connectionString);
            using var connection = factory.CreateConnection();
            using var command = connection.CreateCommand();
            command.CommandText = """
SELECT
    CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(4000)),
    CAST(SERVERPROPERTY('InstanceDefaultLogPath') AS nvarchar(4000)),
    (SELECT TOP (1) physical_name FROM sys.master_files WHERE database_id = DB_ID(N'master') AND type_desc = 'ROWS'),
    (SELECT TOP (1) physical_name FROM sys.master_files WHERE database_id = DB_ID(N'master') AND type_desc = 'LOG')
""";
            connection.Open();
            using var reader = command.ExecuteReader();
            if (!reader.Read())
            {
                throw new InvalidOperationException("Unable to resolve SQL Server default data/log paths.");
            }

            var defaultDataPath = reader.IsDBNull(0) ? string.Empty : reader.GetString(0);
            var defaultLogPath = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
            var masterDataFile = reader.IsDBNull(2) ? string.Empty : reader.GetString(2);
            var masterLogFile = reader.IsDBNull(3) ? string.Empty : reader.GetString(3);

            return new SqlServerInstanceDefaultPaths
            {
                DataPath = NormalizeDirectoryPath(defaultDataPath, masterDataFile),
                LogPath = NormalizeDirectoryPath(defaultLogPath, masterLogFile)
            };
        }

        private static string NormalizeDirectoryPath(string configuredPath, string fallbackFilePath)
        {
            if (!string.IsNullOrWhiteSpace(configuredPath))
            {
                return configuredPath;
            }

            var fallbackDirectory = Path.GetDirectoryName(fallbackFilePath);
            if (!string.IsNullOrWhiteSpace(fallbackDirectory))
            {
                return fallbackDirectory;
            }

            throw new InvalidOperationException("Unable to resolve a SQL Server default directory path.");
        }

        private static string EscapeSqlLiteral(string value)
        {
            return (value ?? string.Empty).Replace("'", "''");
        }
    }
}
