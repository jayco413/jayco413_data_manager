using JayCo413.DataManager.Conversion;
using Xunit;

namespace JayCo413.DataManager.Tests
{
    public sealed class RtfHtmlConverterTests
    {
        private const string BoldRtf = @"{\rtf1\ansi\deff0{\fonttbl{\f0 Arial;}}\f0 Plain and {\b bold} text.\par}";

        private const string JavaScriptLinkRtf =
            @"{\rtf1\ansi\deff0{\fonttbl{\f0 Arial;}}\f0 {\field{\*\fldinst HYPERLINK ""javascript:alert(1)""}{\fldrslt click}}\par}";

        [Fact]
        public void ConvertRtfToHtml_Rtf_ShouldKeepTextAndFormatting()
        {
            string html = RtfHtmlConverter.ConvertRtfToHtml(BoldRtf);

            Assert.Contains("Plain and", html);
            Assert.Matches("<(strong|b)>bold</(strong|b)>|font-weight:\\s*bold", html);
        }

        [Fact]
        public void ConvertRtfToHtml_Fragment_ShouldOmitDocumentWrappers()
        {
            string html = RtfHtmlConverter.ConvertRtfToHtml(BoldRtf, fragment: true);

            Assert.DoesNotContain("<html", html, System.StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("<body", html, System.StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void ConvertRtfToHtml_Sanitized_ShouldRemoveJavaScriptLinks()
        {
            string unsanitized = RtfHtmlConverter.ConvertRtfToHtml(JavaScriptLinkRtf, sanitize: false);
            string sanitized = RtfHtmlConverter.ConvertRtfToHtml(JavaScriptLinkRtf);

            // The unsanitized output proves the dangerous link reaches the sanitizer, so the second assertion tests it.
            Assert.Contains("javascript:", unsanitized);
            Assert.DoesNotContain("javascript:", sanitized);
            Assert.Contains("click", sanitized);
        }

        [Fact]
        public void ConvertRtfToHtml_PlainText_ShouldBeEncodedNotInterpreted()
        {
            string html = RtfHtmlConverter.ConvertRtfToHtml("<script>alert(1)</script>");

            Assert.DoesNotContain("<script", html);
            Assert.Contains("alert(1)", html);
        }

        [Fact]
        public void ConvertRtfToHtml_Empty_ShouldReturnEmpty()
        {
            Assert.Equal(string.Empty, RtfHtmlConverter.ConvertRtfToHtml("   "));
        }
    }
}
