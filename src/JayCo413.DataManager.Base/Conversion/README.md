# Conversion helpers

This folder contains types that convert legacy or external data into formats that are safe and convenient for the rest of the application.

## `RtfHtmlConverter`
- Converts RTF (Rich Text Format) input into HTML.
- Accepts either a raw RTF string or a `Stream` containing RTF data.
- Automatically detects whether input is RTF or plain text.
  - RTF content is converted to HTML using the `RtfPipe` library.
  - Plain text is HTML-encoded so that it can be safely rendered.
- Can optionally return a full HTML document or just an HTML fragment (without `html`/`body` tags).
- Can optionally sanitize the resulting HTML using `Ganss.Xss.HtmlSanitizer` to strip unsafe markup.
- Throws `ArgumentException` when the supplied RTF is invalid or unsupported.