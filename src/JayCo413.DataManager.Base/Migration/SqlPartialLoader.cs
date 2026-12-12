using System.Data;
using System.Globalization;

namespace JayCo413.DataManager.Migration
{
    /// <summary>
    /// Loads SQL partial definitions from a directory on disk.
    /// </summary>
    public sealed class SqlPartialLoader
    {
        /// <summary>
        /// Loads the SQL partials from the provided directory.
        /// </summary>
        /// <param name="partialsDirectory">The directory that contains the partial SQL files.</param>
        /// <returns>A sorted collection of <see cref="DatabasePartial"/> entries.</returns>
        public IReadOnlyList<DatabasePartial> LoadPartials(string partialsDirectory)
        {
            if (string.IsNullOrWhiteSpace(partialsDirectory))
            {
                throw new ArgumentException("The partials directory is required.", nameof(partialsDirectory));
            }

            if (!Directory.Exists(partialsDirectory))
            {
                throw new DirectoryNotFoundException($"The partials directory '{partialsDirectory}' does not exist.");
            }

            var files = Directory.GetFiles(partialsDirectory, "*.sql");
            var partials = new List<DatabasePartial>();

            foreach (var file in files)
            {
                var fileName = Path.GetFileName(file) ?? string.Empty;

                var underscoreIndex = fileName.IndexOf('_');
                if (underscoreIndex <= 0)
                {
                    throw new InvalidOperationException(
                        $"SQL partial '{fileName}' must start with a numeric sequence followed by an underscore, e.g. '001_Init.sql'.");
                }

                var sequencePart = fileName.Substring(0, underscoreIndex);
                if (!int.TryParse(sequencePart, NumberStyles.None, CultureInfo.InvariantCulture, out var sequenceNumber))
                {
                    throw new InvalidOperationException(
                        $"SQL partial '{fileName}' has an invalid numeric prefix '{sequencePart}'.");
                }

                partials.Add(new DatabasePartial(sequenceNumber, fileName, file));
            }

            return partials
                .OrderBy(p => p.SequenceNumber)
                .ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }
}
