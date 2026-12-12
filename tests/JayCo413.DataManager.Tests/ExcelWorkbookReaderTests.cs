using ClosedXML.Excel;
using JayCo413.DataManager.Excel;
using Xunit;

namespace JayCo413.DataManager.Tests
{
    public sealed class ExcelWorkbookReaderTests
    {
        [Fact]
        public void ReadRows_ShouldMapWorksheetRowsByHeader()
        {
            var bytes = BuildWorkbook();
            var reader = new ClosedXmlWorkbookReader();

            var rows = reader.ReadRows(new MemoryStream(bytes), CreateReadOptions());

            Assert.Equal(2, rows.Count);
            Assert.Equal("12345", rows[0].ProjectNumber);
            Assert.Equal(7, rows[0].Priority);
            Assert.Equal(new DateTime(2026, 2, 1), rows[0].StartDate);
            Assert.Equal("67890", rows[1].ProjectNumber);
            Assert.Equal(3, rows[1].Priority);
        }

        [Fact]
        public void QueryRows_ShouldReturnFilteredRows()
        {
            var bytes = BuildWorkbook();
            var reader = new ClosedXmlWorkbookReader();

            var rows = reader.QueryRows(new MemoryStream(bytes), CreateReadOptions(), row => row.Priority >= 5);

            var row = Assert.Single(rows);
            Assert.Equal("12345", row.ProjectNumber);
        }

        [Fact]
        public void ReadRows_ShouldConvertWorkbookDateTimeToDateTimeOffsetWithUtcOffset()
        {
            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Projects");
            sheet.Cell(1, 1).Value = "Approved At";
            sheet.Cell(2, 1).Value = new DateTime(2026, 2, 1, 14, 30, 15);
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);

            var reader = new ClosedXmlWorkbookReader();
            var rows = reader.ReadRows(
                new MemoryStream(stream.ToArray()),
                new ExcelReadOptions<OffsetImportRow>
                {
                    RowFactory = () => new OffsetImportRow(),
                    Columns =
                    [
                        ExcelColumnMapping<OffsetImportRow>.For<DateTimeOffset>("Approved At", (row, value) => row.ApprovedAt = value)
                    ]
                });

            var row = Assert.Single(rows);
            Assert.Equal(new DateTimeOffset(2026, 2, 1, 14, 30, 15, TimeSpan.Zero), row.ApprovedAt);
        }

        private static ExcelReadOptions<ImportRow> CreateReadOptions()
        {
            return new ExcelReadOptions<ImportRow>
            {
                RowFactory = () => new ImportRow(),
                Columns =
                [
                    ExcelColumnMapping<ImportRow>.For<string>("Project #", (row, value) => row.ProjectNumber = value),
                    ExcelColumnMapping<ImportRow>.For<int>("Priority", (row, value) => row.Priority = value),
                    ExcelColumnMapping<ImportRow>.For<DateTime>("Start Date", (row, value) => row.StartDate = value)
                ]
            };
        }

        private static byte[] BuildWorkbook()
        {
            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Projects");
            sheet.Cell(1, 1).Value = "Project #";
            sheet.Cell(1, 2).Value = "Priority";
            sheet.Cell(1, 3).Value = "Start Date";
            sheet.Cell(2, 1).Value = "12345";
            sheet.Cell(2, 2).Value = 7;
            sheet.Cell(2, 3).Value = new DateTime(2026, 2, 1);
            sheet.Cell(3, 1).Value = "67890";
            sheet.Cell(3, 2).Value = 3;
            sheet.Cell(3, 3).Value = new DateTime(2026, 3, 1);

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        private sealed class ImportRow
        {
            public string? ProjectNumber { get; set; }

            public int Priority { get; set; }

            public DateTime StartDate { get; set; }
        }

        private sealed class OffsetImportRow
        {
            public DateTimeOffset ApprovedAt { get; set; }
        }
    }
}
