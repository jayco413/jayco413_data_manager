using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.IO;
using System.Text.RegularExpressions;
using JayCo413.DataManager.IO;

namespace JayCo413.DataManager.DatabaseMaintenance
{
    /// <summary>
    /// Executes a production-to-development copy plan using SqlPackage.exe.
    /// </summary>
    public class SqlServerProdToDevCopyRunner
    {
        private static readonly Regex SqlProgressRegex = new Regex(
            @"(?<percent>\d+)\s+percent processed\.",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private readonly IFileSystem _fileSystem;
        private readonly IProcessRunner _processRunner;
        private readonly SqlPackageLocator _sqlPackageLocator;
        private readonly SqlServerNonQueryExecutor _nonQueryExecutor;
        private readonly SqlServerDatabaseFileLookup _fileLookup;
        private readonly IProdToDevCopyLogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="SqlServerProdToDevCopyRunner"/> class.
        /// </summary>
        /// <param name="fileSystem">The file system abstraction.</param>
        /// <param name="processRunner">The process runner.</param>
        /// <param name="sqlPackageLocator">The SqlPackage locator.</param>
        /// <param name="nonQueryExecutor">The SQL non-query executor.</param>
        /// <param name="fileLookup">The SQL Server file lookup.</param>
        /// <param name="logger">The prod-to-dev copy logger.</param>
        public SqlServerProdToDevCopyRunner(
            IFileSystem fileSystem,
            IProcessRunner processRunner,
            SqlPackageLocator sqlPackageLocator,
            SqlServerNonQueryExecutor nonQueryExecutor,
            SqlServerDatabaseFileLookup fileLookup,
            IProdToDevCopyLogger logger)
        {
            _fileSystem = fileSystem ?? throw new ArgumentNullException(nameof(fileSystem));
            _processRunner = processRunner ?? throw new ArgumentNullException(nameof(processRunner));
            _sqlPackageLocator = sqlPackageLocator ?? throw new ArgumentNullException(nameof(sqlPackageLocator));
            _nonQueryExecutor = nonQueryExecutor ?? throw new ArgumentNullException(nameof(nonQueryExecutor));
            _fileLookup = fileLookup ?? throw new ArgumentNullException(nameof(fileLookup));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Executes the copy plan.
        /// </summary>
        /// <param name="plan">The plan to run.</param>
        public void Execute(SqlServerProdToDevCopyPlan plan)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            if (plan.UseBackupRestore)
            {
                LogInfo("CopyEnvironmentOnLoad.Strategy", "Using backup/restore strategy.", new Dictionary<string, object?>
                {
                    ["ProdBackupFilePath"] = plan.ProdBackupFilePath,
                    ["DevBackupFilePath"] = plan.DevBackupFilePath
                });
                ExecuteBackupRestore(plan);
                return;
            }

            LogInfo("CopyEnvironmentOnLoad.Strategy", "Using bacpac export/import strategy.", new Dictionary<string, object?>
            {
                ["BacpacPath"] = plan.BacpacPath
            });

            var sqlPackage = _sqlPackageLocator.FindOrThrow();
            LogInfo("CopyEnvironmentOnLoad.SqlPackagePath", "Located SqlPackage.exe.", new Dictionary<string, object?>
            {
                ["SqlPackagePath"] = sqlPackage
            });
            var bacpacDirectory = Path.GetDirectoryName(plan.BacpacPath) ?? string.Empty;
            _fileSystem.EnsureDirectory(bacpacDirectory);
            _fileSystem.DeleteFile(plan.BacpacPath);

            LogInfo("CopyEnvironmentOnLoad.Export", "Starting BACPAC export.");
            RunSqlPackage(sqlPackage,
                "/Action:Export",
                $"/SourceConnectionString:{plan.ProductionConnectionString}",
                $"/TargetFile:{plan.BacpacPath}",
                "/p:VerifyExtraction=False",
                "/p:TargetEngineVersion=Default",
                "/p:CommandTimeout=0");

            LogInfo("CopyEnvironmentOnLoad.DropCreate", "Recreating development database.");
            var developmentDatabaseLiteral = EscapeSqlLiteral(plan.DevelopmentDatabaseName);
            var developmentDatabaseIdentifier = QuoteSqlIdentifier(plan.DevelopmentDatabaseName);
            var dropCreateSql = $@"
IF DB_ID(N'{developmentDatabaseLiteral}') IS NOT NULL
BEGIN
  IF EXISTS (
    SELECT 1
    FROM sys.databases
    WHERE name = N'{developmentDatabaseLiteral}'
      AND state_desc = 'RESTORING'
  )
  BEGIN
    DROP DATABASE {developmentDatabaseIdentifier};
  END
  ELSE
  BEGIN
    ALTER DATABASE {developmentDatabaseIdentifier} SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE {developmentDatabaseIdentifier};
  END
END
CREATE DATABASE {developmentDatabaseIdentifier};";

            _nonQueryExecutor.Execute(plan.DevelopmentServerConnectionString, dropCreateSql);

            LogInfo("CopyEnvironmentOnLoad.Import", "Starting BACPAC import.");
            RunSqlPackage(sqlPackage,
                "/Action:Import",
                $"/TargetConnectionString:{plan.DevelopmentDatabaseConnectionString}",
                $"/SourceFile:{plan.BacpacPath}",
                "/p:CommandTimeout=0");
        }

        private void ExecuteBackupRestore(SqlServerProdToDevCopyPlan plan)
        {
            if (ShouldReuseLocalBackup(plan))
            {
                LogInfo("CopyEnvironmentOnLoad.ReuseLocalBackup", "Reusing recent local backup file. Skipping production backup and copy.", new Dictionary<string, object?>
                {
                    ["LocalBackupFilePath"] = plan.DevBackupFilePath,
                    ["RecentBackupMaxAgeMinutes"] = plan.RecentBackupMaxAgeMinutes
                });
            }
            else
            {
                var backupPath = EscapeSqlLiteral(plan.ProdBackupFilePath);

                LogInfo("CopyEnvironmentOnLoad.Backup", "Starting production backup.", new Dictionary<string, object?>
                {
                    ["BackupFilePath"] = plan.ProdBackupFilePath,
                    ["ProductionDatabaseName"] = plan.ProductionDatabaseName
                });
                var productionDatabaseIdentifier = QuoteSqlIdentifier(plan.ProductionDatabaseName);
                var backupSql = $"BACKUP DATABASE {productionDatabaseIdentifier} TO DISK = N'{backupPath}' WITH INIT, COPY_ONLY, FORMAT, STATS = 5;";
                _nonQueryExecutor.Execute(
                    plan.ProductionConnectionString,
                    backupSql,
                    message => LogSqlProgress("CopyEnvironmentOnLoad.BackupProgress", "Backup progress update.", message));
                LogInfo("CopyEnvironmentOnLoad.BackupComplete", "Production backup completed.", new Dictionary<string, object?>
                {
                    ["BackupFilePath"] = plan.ProdBackupFilePath
                });

                if (!string.IsNullOrWhiteSpace(plan.BackupCopySourcePath))
                {
                    var localBackupDirectory = Path.GetDirectoryName(plan.DevBackupFilePath) ?? string.Empty;
                    _fileSystem.EnsureDirectory(localBackupDirectory);
                    _fileSystem.DeleteFile(plan.DevBackupFilePath);
                    LogInfo("CopyEnvironmentOnLoad.CopyBackup", "Copying backup file to local machine.", new Dictionary<string, object?>
                    {
                        ["SourcePath"] = plan.BackupCopySourcePath,
                        ["DestinationPath"] = plan.DevBackupFilePath
                    });
                    var nextCopyProgressPercent = 0;
                    _fileSystem.CopyFileWithProgress(
                        plan.BackupCopySourcePath,
                        plan.DevBackupFilePath,
                        overwrite: true,
                        (copiedBytes, totalBytes) =>
                        {
                            if (totalBytes <= 0)
                            {
                                return;
                            }

                            var percentComplete = (int)Math.Floor((decimal)copiedBytes * 100m / totalBytes);
                            if (percentComplete < nextCopyProgressPercent && percentComplete < 100)
                            {
                                return;
                            }

                            LogInfo("CopyEnvironmentOnLoad.CopyBackupProgress", BuildPercentCompleteMessage("Local backup copy progress update.", percentComplete), new Dictionary<string, object?>
                            {
                                ["PercentComplete"] = percentComplete,
                                ["CopiedBytes"] = copiedBytes,
                                ["TotalBytes"] = totalBytes
                            });

                            while (nextCopyProgressPercent <= percentComplete)
                            {
                                nextCopyProgressPercent += 10;
                            }
                        });
                    LogInfo("CopyEnvironmentOnLoad.CopyBackupComplete", "Finished copying backup file to local machine.", new Dictionary<string, object?>
                    {
                        ["DestinationPath"] = plan.DevBackupFilePath
                    });
                }
            }

            var databaseFiles = _fileLookup.GetRestoreTargetFiles(
                plan.DevelopmentServerConnectionString,
                plan.DevelopmentDatabaseName,
                plan.DevBackupFilePath);
            if (databaseFiles.Count == 0)
            {
                throw new InvalidOperationException("Unable to resolve development database file paths for restore.");
            }

            var restorePath = EscapeSqlLiteral(plan.DevBackupFilePath);
            LogInfo("CopyEnvironmentOnLoad.Restore", "Restoring backup into development database.", new Dictionary<string, object?>
            {
                ["RestoreFilePath"] = plan.DevBackupFilePath,
                ["DevelopmentDatabaseName"] = plan.DevelopmentDatabaseName
            });
            var moveClauses = databaseFiles
                .Select(file => $"MOVE N'{EscapeSqlLiteral(file.LogicalName)}' TO N'{EscapeSqlLiteral(file.PhysicalName)}'");

            var restoreDatabaseIdentifier = QuoteSqlIdentifier(plan.DevelopmentDatabaseName);
            var restoreSql = string.Join(Environment.NewLine, new[]
            {
                $"ALTER DATABASE {restoreDatabaseIdentifier} SET SINGLE_USER WITH ROLLBACK IMMEDIATE;",
                $"RESTORE DATABASE {restoreDatabaseIdentifier} FROM DISK = N'{restorePath}' WITH REPLACE, {string.Join(", ", moveClauses)}, STATS = 5;",
                $"ALTER DATABASE {restoreDatabaseIdentifier} SET MULTI_USER;"
            });

            _nonQueryExecutor.Execute(
                plan.DevelopmentServerConnectionString,
                restoreSql,
                message => LogSqlProgress("CopyEnvironmentOnLoad.RestoreProgress", "Restore progress update.", message));
            LogInfo("CopyEnvironmentOnLoad.RestoreComplete", "Development database restore completed.");
        }

        private bool ShouldReuseLocalBackup(SqlServerProdToDevCopyPlan plan)
        {
            if (plan.RecentBackupMaxAgeMinutes <= 0)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(plan.DevBackupFilePath) || !_fileSystem.FileExists(plan.DevBackupFilePath))
            {
                return false;
            }

            var backupAge = DateTime.UtcNow - _fileSystem.GetLastWriteTimeUtc(plan.DevBackupFilePath);
            return backupAge <= TimeSpan.FromMinutes(plan.RecentBackupMaxAgeMinutes);
        }

        private static string EscapeSqlLiteral(string value)
        {
            return (value ?? string.Empty).Replace("'", "''");
        }

        private static string QuoteSqlIdentifier(string value)
        {
            return $"[{(value ?? string.Empty).Replace("]", "]]")}]";
        }

        private void RunSqlPackage(string sqlPackagePath, params string[] arguments)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = sqlPackagePath,
                CreateNoWindow = true,
                UseShellExecute = false
            };

            foreach (var argument in arguments)
            {
                if (!string.IsNullOrWhiteSpace(argument))
                {
                    startInfo.ArgumentList.Add(argument);
                }
            }

            var result = _processRunner.Run(startInfo);
            if (result.ExitCode != 0)
            {
                var details = string.Join(Environment.NewLine, new[]
                {
                    $"SqlPackage exited with code {result.ExitCode}.",
                    string.IsNullOrWhiteSpace(result.StandardOutput) ? string.Empty : $"StdOut: {result.StandardOutput}",
                    string.IsNullOrWhiteSpace(result.StandardError) ? string.Empty : $"StdErr: {result.StandardError}"
                }).Trim();
                throw new InvalidOperationException(details);
            }
        }

        private void LogInfo(string eventName, string message, IReadOnlyDictionary<string, object?>? data = null)
        {
            _logger.Log(new ProdToDevCopyLogEntry
            {
                EventName = eventName,
                Message = message,
                Level = "Information",
                Data = data
            });
        }

        private void LogSqlProgress(string eventName, string message, string sqlMessage)
        {
            if (string.IsNullOrWhiteSpace(sqlMessage))
            {
                return;
            }

            var data = new Dictionary<string, object?>
            {
                ["SqlMessage"] = sqlMessage
            };

            var match = SqlProgressRegex.Match(sqlMessage);
            if (match.Success && int.TryParse(match.Groups["percent"].Value, out var percent))
            {
                data["PercentComplete"] = percent;
                LogInfo(eventName, BuildPercentCompleteMessage(message, percent), data);
                return;
            }

            LogInfo(eventName, $"{message} SQL Server reported: {sqlMessage}", data);
        }

        private static string BuildPercentCompleteMessage(string message, int percentComplete)
        {
            return $"{message} {percentComplete}% complete.";
        }
    }
}
