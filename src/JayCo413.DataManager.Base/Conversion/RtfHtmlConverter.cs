using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Ganss.Xss;
using RtfPipe;

namespace JayCo413.DataManager.Conversion
{
    /// <summary>
    ///     Provides helper methods to convert legacy RTF content into sanitized HTML strings.
    /// </summary>
    public static class RtfHtmlConverter
    {
        static RtfHtmlConverter()
        {
            // RtfPipe decodes RTF through Windows code pages such as 1252, which .NET Core only provides once this
            // provider is registered. Without it every RTF input fails in RtfPipe's type initializer.
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }

        /// <summary>
        ///     Converts a string containing RTF content into HTML.
        /// </summary>
        /// <param name="rtf">The string that may contain RTF markup.</param>
        /// <param name="fragment">Indicates whether the output should omit the html/body wrapper elements.</param>
        /// <param name="sanitize">Indicates whether the resulting HTML should be sanitized.</param>
        /// <returns>A sanitized HTML fragment representing the source content.</returns>
        /// <exception cref="ArgumentException">Thrown when the supplied content is malformed RTF.</exception>
        public static string ConvertRtfToHtml(string rtf, bool fragment = true, bool sanitize = true)
        {
            if (string.IsNullOrWhiteSpace(rtf))
            {
                return string.Empty;
            }

            try
            {
                if (!IsRtfContent(rtf))
                {
                    var encoded = WebUtility.HtmlEncode(rtf);
                    return sanitize ? SanitizeHtml(encoded) : encoded;
                }

                var html = Rtf.ToHtml(rtf);
                html = fragment ? StripDocumentWrappers(html) : html;
                return sanitize ? SanitizeHtml(html) : html;
            }
            catch (ArgumentException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new ArgumentException("Invalid or unsupported RTF input.", ex);
            }
        }

        /// <summary>
        ///     Converts RTF content supplied through a stream into HTML.
        /// </summary>
        /// <param name="rtfStream">The stream that contains the RTF payload.</param>
        /// <param name="fragment">Indicates whether the output should omit the html/body wrapper elements.</param>
        /// <param name="sanitize">Indicates whether the resulting HTML should be sanitized.</param>
        /// <returns>A sanitized HTML fragment representing the stream contents.</returns>
        /// <exception cref="ArgumentException">Thrown when the stream does not contain valid RTF.</exception>
        public static string ConvertRtfToHtml(Stream rtfStream, bool fragment = true, bool sanitize = true)
        {
            if (rtfStream == null || !rtfStream.CanRead)
            {
                return string.Empty;
            }

            try
            {
                using var reader = new StreamReader(rtfStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, bufferSize: 1024, leaveOpen: true);
                var content = reader.ReadToEnd();

                if (rtfStream.CanSeek)
                {
                    rtfStream.Seek(0, SeekOrigin.Begin);
                }

                return ConvertRtfToHtml(content, fragment, sanitize);
            }
            catch (ArgumentException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new ArgumentException("Invalid or unsupported RTF input stream.", ex);
            }
        }

        private static bool IsRtfContent(string content)
        {
            var trimmed = content.TrimStart();
            return trimmed.StartsWith("{\\rtf", StringComparison.OrdinalIgnoreCase);
        }

        private static string SanitizeHtml(string html)
        {
            if (string.IsNullOrEmpty(html))
            {
                return string.Empty;
            }

            var sanitizer = new HtmlSanitizer();
            return sanitizer.Sanitize(html);
        }

        private static string StripDocumentWrappers(string html)
        {
            if (string.IsNullOrEmpty(html))
            {
                return string.Empty;
            }

            var withoutHtml = StripWrapperTag(html, "html");
            var withoutBody = StripWrapperTag(withoutHtml, "body");
            return withoutBody.Trim();
        }

        private static string StripWrapperTag(string html, string tagName)
        {
            if (string.IsNullOrEmpty(html))
            {
                return string.Empty;
            }

            var pattern = string.Format(
                CultureInfo.InvariantCulture,
                @"^\s*<{0}\b[^>]*>(?<inner>.*)</{0}>\s*$",
                Regex.Escape(tagName));

            var match = Regex.Match(html, pattern, RegexOptions.IgnoreCase | RegexOptions.Singleline);
            return match.Success ? match.Groups["inner"].Value : html;
        }
    }
}
