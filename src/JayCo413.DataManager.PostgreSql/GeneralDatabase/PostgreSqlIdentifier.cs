using System;
using System.Text;

namespace JayCo413.DataManager.PostgreSql
{
    /// <summary>
    /// Converts logical object names into the lowercase <c>snake_case</c> identifiers PostgreSQL databases use.
    /// </summary>
    /// <remarks>
    /// PostgreSQL folds unquoted identifiers to lowercase, so a PascalCase name only works when every reference quotes
    /// it. DataManager PostgreSQL objects are therefore lowercase <c>snake_case</c> and never quoted.
    /// </remarks>
    public static class PostgreSqlIdentifier
    {
        /// <summary>
        /// The longest identifier PostgreSQL keeps without truncation (<c>NAMEDATALEN - 1</c>).
        /// </summary>
        public const int MaximumLength = 63;

        /// <summary>
        /// Converts a PascalCase, camelCase or already snake_case name into a lowercase <c>snake_case</c> identifier.
        /// A schema-qualified name (<c>Schema.Table</c>) is converted part by part.
        /// </summary>
        /// <param name="name">The logical name, for example <c>DatabasePartialHistory</c>.</param>
        /// <returns>The identifier, for example <c>database_partial_history</c>.</returns>
        /// <exception cref="ArgumentException">
        /// Thrown when the name is empty, contains characters other than ASCII letters, digits, underscores and
        /// schema dots, starts a part with a digit, or produces a part longer than <see cref="MaximumLength"/>.
        /// </exception>
        public static string ToSnakeCase(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("An identifier name is required.", nameof(name));
            }

            var parts = name.Trim().Split('.');
            for (var i = 0; i < parts.Length; i++)
            {
                parts[i] = ConvertPart(parts[i], name);
            }

            return string.Join(".", parts);
        }

        private static string ConvertPart(string part, string originalName)
        {
            if (part.Length == 0)
            {
                throw new ArgumentException($"Identifier '{originalName}' has an empty part.", nameof(originalName));
            }

            var builder = new StringBuilder(part.Length + 8);
            for (var i = 0; i < part.Length; i++)
            {
                var current = part[i];
                if (!IsAsciiLetterOrDigit(current) && current != '_')
                {
                    // The name is interpolated into DDL, so anything outside the identifier alphabet is refused.
                    throw new ArgumentException(
                        $"Identifier '{originalName}' may contain only ASCII letters, digits, underscores and schema dots.",
                        nameof(originalName));
                }

                if (char.IsUpper(current) && i > 0 && builder.Length > 0 && builder[builder.Length - 1] != '_')
                {
                    var previous = part[i - 1];
                    var nextIsLower = i + 1 < part.Length && char.IsLower(part[i + 1]);

                    // A word starts at an upper-case letter after a lower-case letter or digit, or at the last
                    // upper-case letter of an acronym that is followed by a lower-case letter (SQLHistory).
                    if (char.IsLower(previous) || char.IsDigit(previous) || (char.IsUpper(previous) && nextIsLower))
                    {
                        builder.Append('_');
                    }
                }

                builder.Append(char.ToLowerInvariant(current));
            }

            var result = builder.ToString();
            if (char.IsDigit(result[0]))
            {
                throw new ArgumentException(
                    $"Identifier '{originalName}' must not start a part with a digit.",
                    nameof(originalName));
            }

            if (result.Length > MaximumLength)
            {
                throw new ArgumentException(
                    $"Identifier part '{result}' exceeds PostgreSQL's {MaximumLength}-character limit.",
                    nameof(originalName));
            }

            return result;
        }

        private static bool IsAsciiLetterOrDigit(char value)
        {
            return (value >= 'a' && value <= 'z') || (value >= 'A' && value <= 'Z') || (value >= '0' && value <= '9');
        }
    }
}
