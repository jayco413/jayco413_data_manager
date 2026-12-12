using System;
using System.IO;
using JayCo413.DataManager.IO;

namespace JayCo413.DataManager.DatabaseMaintenance
{
    /// <summary>
    /// Resolves the location of SqlPackage.exe from standard install paths.
    /// </summary>
    public class SqlPackageLocator
    {
        private readonly IFileSystem _fileSystem;
        private readonly ISystemPathProvider _pathProvider;

        /// <summary>
        /// Initializes a new instance of the <see cref="SqlPackageLocator"/> class.
        /// </summary>
        /// <param name="fileSystem">The file system abstraction.</param>
        /// <param name="pathProvider">The system path provider.</param>
        public SqlPackageLocator(IFileSystem fileSystem, ISystemPathProvider pathProvider)
        {
            _fileSystem = fileSystem ?? throw new ArgumentNullException(nameof(fileSystem));
            _pathProvider = pathProvider ?? throw new ArgumentNullException(nameof(pathProvider));
        }

        /// <summary>
        /// Finds SqlPackage.exe or throws if unavailable.
        /// </summary>
        /// <returns>The full path to SqlPackage.exe.</returns>
        public string FindOrThrow()
        {
            var pathCandidate = FindFromPath();
            if (!string.IsNullOrWhiteSpace(pathCandidate))
            {
                return pathCandidate;
            }

            var candidates = new[]
            {
                Path.Combine(_pathProvider.ProgramFiles, "Microsoft SQL Server", "160", "DAC", "bin", "SqlPackage.exe"),
                Path.Combine(_pathProvider.ProgramFiles, "Microsoft SQL Server", "150", "DAC", "bin", "SqlPackage.exe"),
                Path.Combine(_pathProvider.ProgramFilesX86, "Microsoft SQL Server", "160", "DAC", "bin", "SqlPackage.exe"),
                Path.Combine(_pathProvider.ProgramFilesX86, "Microsoft SQL Server", "150", "DAC", "bin", "SqlPackage.exe"),
                Path.Combine(_pathProvider.ProgramData, "chocolatey", "lib", "sqlpackage", "tools", "SqlPackage.exe")
            };

            foreach (var candidate in candidates)
            {
                if (_fileSystem.FileExists(candidate))
                {
                    return candidate;
                }
            }

            throw new InvalidOperationException("SqlPackage.exe not found. Install SQL Server Data Tools / DacFx.");
        }

        private string FindFromPath()
        {
            var pathValue = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
            if (string.IsNullOrWhiteSpace(pathValue))
            {
                return string.Empty;
            }

            var pathParts = pathValue.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);
            foreach (var part in pathParts)
            {
                var candidate = Path.Combine(part.Trim(), "SqlPackage.exe");
                if (_fileSystem.FileExists(candidate))
                {
                    return candidate;
                }
            }

            return string.Empty;
        }
    }
}
