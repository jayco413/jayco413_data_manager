using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using JayCo413.DataManager.DatabaseMaintenance;
using JayCo413.DataManager.IO;
using Xunit;

namespace JayCo413.DataManager.Tests
{
    public sealed class ProdToDevCopyRunnerTests
    {
        [Fact]
        public void Execute_BacpacExport_DisablesVerification()
        {
            var fileSystem = new InMemoryFileSystem();
            const string sqlPackagePath = @"C:\Program Files\Microsoft SQL Server\160\DAC\bin\SqlPackage.exe";
            fileSystem.WriteAllText(sqlPackagePath, "stub");

            var processRunner = new CapturingProcessRunner();
            var runner = new SqlServerProdToDevCopyRunner(
                fileSystem,
                processRunner,
                new SqlPackageLocator(fileSystem, new StubSystemPathProvider()),
                new StubSqlServerNonQueryExecutor(),
                new StubSqlServerDatabaseFileLookup(),
                NullProdToDevCopyLogger.Instance);

            var plan = new SqlServerProdToDevCopyPlan
            {
                ProductionConnectionString = "Server=prod;Database=PrimaryDb;Trusted_Connection=True;TrustServerCertificate=True;",
                DevelopmentServerConnectionString = "Server=localhost;Database=master;Trusted_Connection=True;TrustServerCertificate=True;",
                DevelopmentDatabaseConnectionString = "Server=localhost;Database=PrimaryDb;Trusted_Connection=True;TrustServerCertificate=True;",
                DevelopmentDatabaseName = "PrimaryDb",
                ProductionDatabaseName = "PrimaryDb",
                BacpacPath = @"C:\Temp\PrimaryDb_Clone.bacpac"
            };

            runner.Execute(plan);

            Assert.Equal(2, processRunner.StartInfos.Count);
            var export = processRunner.StartInfos[0];
            Assert.Contains("/Action:Export", export.ArgumentList);
            Assert.Contains("/p:VerifyExtraction=False", export.ArgumentList);
            Assert.Contains("/p:TargetEngineVersion=Default", export.ArgumentList);
        }

        [Fact]
        public void Execute_BackupRestoreWithLocalCopy_LogsCopyProgress()
        {
            var fileSystem = new InMemoryFileSystem();
            fileSystem.WriteAllText(@"\\backup-server\d$\Backups\PrimaryDb_Clone.bak", "backup-contents");
            var logEntries = new List<ProdToDevCopyLogEntry>();
            var nonQueryExecutor = new StubSqlServerNonQueryExecutor();

            var runner = new SqlServerProdToDevCopyRunner(
                fileSystem,
                new CapturingProcessRunner(),
                new SqlPackageLocator(fileSystem, new StubSystemPathProvider()),
                nonQueryExecutor,
                new StubSqlServerDatabaseFileLookup(),
                new DelegatingProdToDevCopyLogger(entry => logEntries.Add(entry)));

            var plan = new SqlServerProdToDevCopyPlan
            {
                ProductionConnectionString = "Server=prod;Database=PrimaryDb;Trusted_Connection=True;TrustServerCertificate=True;",
                DevelopmentServerConnectionString = "Server=localhost;Database=master;Trusted_Connection=True;TrustServerCertificate=True;",
                DevelopmentDatabaseConnectionString = "Server=localhost;Database=PrimaryDb;Trusted_Connection=True;TrustServerCertificate=True;",
                DevelopmentDatabaseName = "PrimaryDb",
                ProductionDatabaseName = "PrimaryDb",
                ProdBackupFilePath = @"D:\Backups\PrimaryDb_Clone.bak",
                BackupCopySourcePath = @"\\backup-server\d$\Backups\PrimaryDb_Clone.bak",
                DevBackupFilePath = @"C:\Temp\PrimaryDb_Clone.bak"
            };

            runner.Execute(plan);

            Assert.Equal(2, nonQueryExecutor.ExecuteCalls.Count);
            Assert.Equal("Server=localhost;Database=master;Trusted_Connection=True;TrustServerCertificate=True;", nonQueryExecutor.ConnectionStrings[1]);
            Assert.Contains(logEntries, entry => entry.EventName == "CopyEnvironmentOnLoad.CopyBackup");
            Assert.Contains(logEntries, entry => entry.EventName == "CopyEnvironmentOnLoad.BackupProgress" && entry.Message.Contains("5% complete."));
            Assert.Contains(logEntries, entry => entry.EventName == "CopyEnvironmentOnLoad.BackupComplete");
            Assert.Contains(logEntries, entry => entry.EventName == "CopyEnvironmentOnLoad.CopyBackupProgress" && entry.Message.Contains("100% complete."));
            Assert.Contains(logEntries, entry => entry.EventName == "CopyEnvironmentOnLoad.CopyBackupComplete");
            Assert.Contains(logEntries, entry => entry.EventName == "CopyEnvironmentOnLoad.RestoreProgress" && entry.Message.Contains("5% complete."));
            Assert.Contains(logEntries, entry => entry.EventName == "CopyEnvironmentOnLoad.RestoreComplete");
        }

        [Fact]
        public void Execute_BackupRestoreWithRecentLocalBackup_SkipsBackupAndCopy()
        {
            var fileSystem = new InMemoryFileSystem();
            fileSystem.WriteAllText(@"C:\Temp\PrimaryDb_Clone.bak", "local-backup");
            fileSystem.SetLastWriteTimeUtc(@"C:\Temp\PrimaryDb_Clone.bak", DateTime.UtcNow.AddMinutes(-15));
            var logEntries = new List<ProdToDevCopyLogEntry>();
            var nonQueryExecutor = new StubSqlServerNonQueryExecutor();

            var runner = new SqlServerProdToDevCopyRunner(
                fileSystem,
                new CapturingProcessRunner(),
                new SqlPackageLocator(fileSystem, new StubSystemPathProvider()),
                nonQueryExecutor,
                new StubSqlServerDatabaseFileLookup(),
                new DelegatingProdToDevCopyLogger(entry => logEntries.Add(entry)));

            var plan = new SqlServerProdToDevCopyPlan
            {
                ProductionConnectionString = "Server=prod;Database=PrimaryDb;Trusted_Connection=True;TrustServerCertificate=True;",
                DevelopmentServerConnectionString = "Server=localhost;Database=master;Trusted_Connection=True;TrustServerCertificate=True;",
                DevelopmentDatabaseConnectionString = "Server=localhost;Database=PrimaryDb;Trusted_Connection=True;TrustServerCertificate=True;",
                DevelopmentDatabaseName = "PrimaryDb",
                ProductionDatabaseName = "PrimaryDb",
                ProdBackupFilePath = @"D:\Backups\PrimaryDb_Clone.bak",
                BackupCopySourcePath = @"\\backup-server\d$\Backups\PrimaryDb_Clone.bak",
                DevBackupFilePath = @"C:\Temp\PrimaryDb_Clone.bak",
                RecentBackupMaxAgeMinutes = 60
            };

            runner.Execute(plan);

            Assert.Single(nonQueryExecutor.ExecuteCalls);
            Assert.Contains(logEntries, entry => entry.EventName == "CopyEnvironmentOnLoad.ReuseLocalBackup");
            Assert.DoesNotContain(logEntries, entry => entry.EventName == "CopyEnvironmentOnLoad.Backup");
            Assert.DoesNotContain(logEntries, entry => entry.EventName == "CopyEnvironmentOnLoad.CopyBackup");
            Assert.Contains(logEntries, entry => entry.EventName == "CopyEnvironmentOnLoad.RestoreComplete");
        }

        [Fact]
        public void Execute_BacpacExport_QuotesDevelopmentDatabaseIdentifier()
        {
            var fileSystem = new InMemoryFileSystem();
            const string sqlPackagePath = @"C:\Program Files\Microsoft SQL Server\160\DAC\bin\SqlPackage.exe";
            fileSystem.WriteAllText(sqlPackagePath, "stub");
            var nonQueryExecutor = new StubSqlServerNonQueryExecutor();

            var runner = new SqlServerProdToDevCopyRunner(
                fileSystem,
                new CapturingProcessRunner(),
                new SqlPackageLocator(fileSystem, new StubSystemPathProvider()),
                nonQueryExecutor,
                new StubSqlServerDatabaseFileLookup(),
                NullProdToDevCopyLogger.Instance);

            var plan = new SqlServerProdToDevCopyPlan
            {
                ProductionConnectionString = "Server=prod;Database=ERP;Trusted_Connection=True;TrustServerCertificate=True;",
                DevelopmentServerConnectionString = "Server=localhost;Database=master;Trusted_Connection=True;TrustServerCertificate=True;",
                DevelopmentDatabaseConnectionString = "Server=localhost;Database=ERP]Dev;Trusted_Connection=True;TrustServerCertificate=True;",
                DevelopmentDatabaseName = "ERP]Dev",
                ProductionDatabaseName = "ERP",
                BacpacPath = @"C:\Temp\ERP_Clone.bacpac"
            };

            runner.Execute(plan);

            var dropCreateSql = Assert.Single(nonQueryExecutor.ExecuteCalls);
            Assert.Contains("DB_ID(N'ERP]Dev')", dropCreateSql);
            Assert.Contains("DROP DATABASE [ERP]]Dev];", dropCreateSql);
            Assert.Contains("ALTER DATABASE [ERP]]Dev] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;", dropCreateSql);
            Assert.Contains("CREATE DATABASE [ERP]]Dev];", dropCreateSql);
        }

        [Fact]
        public void Execute_BackupRestore_QuotesDatabaseIdentifiers()
        {
            var fileSystem = new InMemoryFileSystem();
            fileSystem.WriteAllText(@"C:\Temp\ERP_Clone.bak", "local-backup");
            fileSystem.SetLastWriteTimeUtc(@"C:\Temp\ERP_Clone.bak", DateTime.UtcNow.AddHours(-2));
            var nonQueryExecutor = new StubSqlServerNonQueryExecutor();

            var runner = new SqlServerProdToDevCopyRunner(
                fileSystem,
                new CapturingProcessRunner(),
                new SqlPackageLocator(fileSystem, new StubSystemPathProvider()),
                nonQueryExecutor,
                new StubSqlServerDatabaseFileLookup(),
                NullProdToDevCopyLogger.Instance);

            var plan = new SqlServerProdToDevCopyPlan
            {
                ProductionConnectionString = "Server=prod;Database=ERP]Prod;Trusted_Connection=True;TrustServerCertificate=True;",
                DevelopmentServerConnectionString = "Server=localhost;Database=master;Trusted_Connection=True;TrustServerCertificate=True;",
                DevelopmentDatabaseConnectionString = "Server=localhost;Database=ERP]Dev;Trusted_Connection=True;TrustServerCertificate=True;",
                DevelopmentDatabaseName = "ERP]Dev",
                ProductionDatabaseName = "ERP]Prod",
                ProdBackupFilePath = @"D:\Backups\ERP_Clone.bak",
                DevBackupFilePath = @"C:\Temp\ERP_Clone.bak"
            };

            runner.Execute(plan);

            Assert.Equal(2, nonQueryExecutor.ExecuteCalls.Count);
            Assert.Contains("BACKUP DATABASE [ERP]]Prod]", nonQueryExecutor.ExecuteCalls[0]);
            Assert.Contains("ALTER DATABASE [ERP]]Dev] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;", nonQueryExecutor.ExecuteCalls[1]);
            Assert.Contains("RESTORE DATABASE [ERP]]Dev]", nonQueryExecutor.ExecuteCalls[1]);
            Assert.Contains("ALTER DATABASE [ERP]]Dev] SET MULTI_USER;", nonQueryExecutor.ExecuteCalls[1]);
        }

        [Fact]
        public async Task Run_DrainsStandardOutputAndErrorConcurrently()
        {
            var runner = new SystemProcessRunner();
            var runTask = Task.Run(
                () => runner.Run(CreateDualStreamProcessStartInfo()),
                TestContext.Current.CancellationToken);

            var result = await runTask.WaitAsync(
                TimeSpan.FromSeconds(15),
                TestContext.Current.CancellationToken);

            Assert.Equal(0, result.ExitCode);
            Assert.Contains("stdout-complete", result.StandardOutput);
            Assert.Contains("stderr-5000", result.StandardError);
        }

        private sealed class CapturingProcessRunner : IProcessRunner
        {
            public List<ProcessStartInfo> StartInfos { get; } = new();

            public ProcessRunResult Run(ProcessStartInfo startInfo)
            {
                StartInfos.Add(startInfo);
                return new ProcessRunResult
                {
                    ExitCode = 0
                };
            }
        }

        private static ProcessStartInfo CreateDualStreamProcessStartInfo()
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    UseShellExecute = false
                };
                startInfo.ArgumentList.Add("/c");
                startInfo.ArgumentList.Add("for /L %i in (1,1,5000) do @echo stderr-%i 1>&2 & echo stdout-complete");
                return startInfo;
            }

            var unixStartInfo = new ProcessStartInfo
            {
                FileName = "/bin/sh",
                UseShellExecute = false
            };
            unixStartInfo.ArgumentList.Add("-c");
            unixStartInfo.ArgumentList.Add("i=1; while [ $i -le 5000 ]; do echo stderr-$i 1>&2; i=$((i+1)); done; echo stdout-complete");
            return unixStartInfo;
        }

        private sealed class StubSystemPathProvider : ISystemPathProvider
        {
            public string ProgramFiles => @"C:\Program Files";

            public string ProgramFilesX86 => string.Empty;

            public string ProgramData => string.Empty;
        }

        private sealed class StubSqlServerNonQueryExecutor : SqlServerNonQueryExecutor
        {
            public List<string> ConnectionStrings { get; } = new();

            public List<string> ExecuteCalls { get; } = new();

            public override void Execute(string connectionString, string sql)
            {
                ConnectionStrings.Add(connectionString);
                ExecuteCalls.Add(sql);
            }

            public override void Execute(string connectionString, string sql, Action<string>? infoMessageCallback)
            {
                ConnectionStrings.Add(connectionString);
                ExecuteCalls.Add(sql);
                infoMessageCallback?.Invoke("5 percent processed.");
            }
        }

        private sealed class StubSqlServerDatabaseFileLookup : SqlServerDatabaseFileLookup
        {
            public override IReadOnlyList<SqlServerDatabaseFile> GetRestoreTargetFiles(
                string connectionString,
                string databaseName,
                string backupFilePath)
            {
                return new[]
                {
                    new SqlServerDatabaseFile
                    {
                        LogicalName = "PrimaryDb",
                        PhysicalName = @"C:\SqlData\PrimaryDb.mdf"
                    }
                };
            }
        }
    }
}
