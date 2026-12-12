using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace JayCo413.DataManager.Tests
{
    /// <summary>
    /// Keeps the names of consuming projects out of this repository's text, so the packages stay reusable.
    /// </summary>
    /// <remarks>
    /// This check used to run as a step of the hosted build pipeline. It runs here so every local test run enforces it.
    /// </remarks>
    public sealed class ProjectAgnosticTextTests
    {
        // Built from character codes so the blocked terms never appear in this file's own text. Matching ignores case,
        // as the pipeline step this replaces did.
        private static readonly string[] BlockedTerms =
        [
            new string([(char)75, (char)97, (char)102, (char)107, (char)97]),
            new string([(char)69, (char)82, (char)80, (char)83, (char)65]),
            new string([(char)67, (char)111, (char)116, (char)115, (char)68, (char)98]),
            new string([(char)65, (char)112, (char)112, (char)68, (char)98]),
            new string([(char)67, (char)111, (char)109, (char)109, (char)111, (char)110, (char)68, (char)98]),
            new string([(char)87, (char)111, (char)114, (char)107, (char)102, (char)111, (char)114, (char)99, (char)101,
                (char)77, (char)97, (char)110, (char)97, (char)103, (char)101, (char)109, (char)101, (char)110, (char)116,
                (char)68, (char)98]),
            new string([(char)115, (char)116, (char)97, (char)102, (char)102, (char)105, (char)110, (char)103, (char)32,
                (char)116, (char)114, (char)97, (char)110, (char)115, (char)102, (char)101, (char)114]),
            new string([(char)112, (char)105, (char)120, (char)101, (char)108, (char)115, (char)97, (char)109, (char)117,
                (char)114, (char)97, (char)105]),
            new string([(char)110, (char)101, (char)115, (char)100, (char)111, (char)106, (char)111]),
            new string([(char)49, (char)57, (char)50, (char)46, (char)49, (char)54, (char)56, (char)46]),
        ];

        private static readonly HashSet<string> TextExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".config", ".cs", ".csproj", ".json", ".md", ".props", ".sln", ".slnx", ".targets", ".txt", ".xml",
            ".yaml", ".yml",
        };

        private static readonly HashSet<string> ExcludedDirectories = new(StringComparer.OrdinalIgnoreCase)
        {
            ".git", ".vs", "bin", "obj", "nupkgs", "TestResults",
        };

        [Fact]
        public void RepositoryText_ShouldNotNameConsumingProjects()
        {
            string root = FindRepositoryRoot();

            List<string> findings = EnumerateTextFiles(root)
                .SelectMany(path => File.ReadLines(path)
                    .Select((line, index) => (line, number: index + 1))
                    .Where(entry => BlockedTerms.Any(term => entry.line.Contains(term, StringComparison.OrdinalIgnoreCase)))
                    .Select(entry => $"{Path.GetRelativePath(root, path)}:{entry.number}"))
                .ToList();

            Assert.True(findings.Count == 0, "Project-specific text found at: " + string.Join(", ", findings));
        }

        private static string FindRepositoryRoot()
        {
            DirectoryInfo? directory = new(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "JayCo413.DataManager.slnx")))
            {
                directory = directory.Parent;
            }

            return directory?.FullName
                ?? throw new InvalidOperationException("Could not find JayCo413.DataManager.slnx above the test output.");
        }

        private static IEnumerable<string> EnumerateTextFiles(string directory)
        {
            foreach (string file in Directory.EnumerateFiles(directory))
            {
                // The git-ignored per-developer test settings file exists to name a real development database, so it
                // is the one file skipped by exact name; any other file is scanned whatever its name.
                if (TextExtensions.Contains(Path.GetExtension(file))
                    && !string.Equals(Path.GetFileName(file), PostgreSqlIntegrationSettings.LocalSettingsFileName,
                        StringComparison.OrdinalIgnoreCase))
                {
                    yield return file;
                }
            }

            foreach (string child in Directory.EnumerateDirectories(directory))
            {
                if (ExcludedDirectories.Contains(Path.GetFileName(child)))
                {
                    continue;
                }

                foreach (string file in EnumerateTextFiles(child))
                {
                    yield return file;
                }
            }
        }
    }
}
