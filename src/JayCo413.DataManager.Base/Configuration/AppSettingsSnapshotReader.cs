using System;
using System.Collections.Generic;
using System.Text.Json;
using JayCo413.DataManager.IO;

namespace JayCo413.DataManager.Configuration
{
    /// <summary>
    /// Loads a minimal configuration snapshot from an appsettings JSON file.
    /// </summary>
    public class AppSettingsSnapshotReader
    {
        private readonly IFileSystem _fileSystem;
        private readonly string _primaryDatabaseSectionName;

        /// <summary>
        /// Initializes a new instance of the <see cref="AppSettingsSnapshotReader"/> class.
        /// </summary>
        /// <param name="fileSystem">The file system abstraction.</param>
        /// <param name="primaryDatabaseSectionName">The appsettings section that contains the primary database connection settings.</param>
        public AppSettingsSnapshotReader(IFileSystem fileSystem, string primaryDatabaseSectionName = "PrimaryDb")
        {
            _fileSystem = fileSystem ?? throw new ArgumentNullException(nameof(fileSystem));
            if (string.IsNullOrWhiteSpace(primaryDatabaseSectionName))
            {
                throw new ArgumentException("Primary database section name is required.", nameof(primaryDatabaseSectionName));
            }

            _primaryDatabaseSectionName = primaryDatabaseSectionName.Trim();
        }

        /// <summary>
        /// Reads the configuration snapshot from the specified path.
        /// </summary>
        /// <param name="path">The appsettings file path.</param>
        /// <returns>The loaded snapshot.</returns>
        public AppSettingsSnapshot Read(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !_fileSystem.FileExists(path))
            {
                return new AppSettingsSnapshot();
            }

            var json = _fileSystem.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(json))
            {
                return new AppSettingsSnapshot();
            }

            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            return new AppSettingsSnapshot
            {
                CopyEnvironmentOnLoad = ReadBoolean(root, "CopyEnvironmentOnLoad"),
                PrimaryDb = ReadDatabaseSettings(root, _primaryDatabaseSectionName),
                CopyEnvironmentOnLoadOptions = ReadCopyOptions(root, "CopyEnvironmentOnLoadOptions")
            };
        }

        private static bool ReadBoolean(JsonElement root, string propertyName)
        {
            if (!root.TryGetProperty(propertyName, out var property))
            {
                return false;
            }

            return property.ValueKind switch
            {
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                JsonValueKind.String => bool.TryParse(property.GetString(), out var value) && value,
                _ => false
            };
        }

        private static DatabaseConnectionSettings ReadDatabaseSettings(JsonElement root, string propertyName)
        {
            if (!root.TryGetProperty(propertyName, out var section) || section.ValueKind != JsonValueKind.Object)
            {
                return new DatabaseConnectionSettings();
            }

            return new DatabaseConnectionSettings
            {
                Provider = ReadString(section, "Provider"),
                ConnectionString = ReadString(section, "ConnectionString")
            };
        }

        private static string ReadString(JsonElement element, string propertyName)
        {
            if (!element.TryGetProperty(propertyName, out var property))
            {
                return string.Empty;
            }

            return property.ValueKind == JsonValueKind.String ? property.GetString() ?? string.Empty : string.Empty;
        }

        private static CopyEnvironmentOnLoadOptions ReadCopyOptions(JsonElement root, string propertyName)
        {
            if (!root.TryGetProperty(propertyName, out var section) || section.ValueKind != JsonValueKind.Object)
            {
                return new CopyEnvironmentOnLoadOptions();
            }

            return new CopyEnvironmentOnLoadOptions
            {
                EnvironmentToCopy = ReadString(section, "EnvironmentToCopy"),
                ProviderOptions = ReadProviderOptions(section)
            };
        }

        private static Dictionary<string, string> ReadProviderOptions(JsonElement section)
        {
            var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var property in section.EnumerateObject())
            {
                if (string.Equals(property.Name, "EnvironmentToCopy", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var value = property.Value.ValueKind switch
                {
                    JsonValueKind.String => property.Value.GetString() ?? string.Empty,
                    JsonValueKind.Number => property.Value.ToString(),
                    JsonValueKind.True => bool.TrueString,
                    JsonValueKind.False => bool.FalseString,
                    _ => string.Empty
                };

                if (!string.IsNullOrWhiteSpace(value))
                {
                    options[property.Name] = value;
                }
            }

            return options;
        }
    }
}
