using System.Globalization;
using ClosedXML.Excel;
using JayCo413.DataManager.Excel;
using Xunit;

namespace JayCo413.DataManager.Tests
{
    public sealed class ExcelWorkbookBuilderTests
    {
        [Fact]
        public void BuildWorkbook_ShouldWriteHeadersAndTypedCells()
        {
            var builder = new ClosedXmlWorkbookBuilder();
            var startDate = new DateTime(2026, 2, 1, 14, 30, 15);
            var rows = new[]
            {
                new ExportRow("12345", 7, startDate)
            };
            var columns = new ExcelColumnDefinition<ExportRow>[]
            {
                new() { Header = "Project #", ValueSelector = row => row.ProjectNumber, CellType = ExcelCellType.Text },
                new() { Header = "Priority", ValueSelector = row => row.Priority },
                new() { Header = "Start Date", ValueSelector = row => row.StartDate }
            };

            var bytes = builder.BuildWorkbook("Export", columns, rows);

            using var workbook = new XLWorkbook(new MemoryStream(bytes));
            var sheet = workbook.Worksheet("Export");

            Assert.Equal("Project #", sheet.Cell(1, 1).GetString());
            Assert.Equal(XLDataType.Text, sheet.Cell(2, 1).DataType);
            Assert.Equal("12345", sheet.Cell(2, 1).GetString());
            Assert.Equal(XLDataType.Number, sheet.Cell(2, 2).DataType);
            Assert.Equal(7, sheet.Cell(2, 2).GetValue<int>());
            Assert.Equal(startDate, sheet.Cell(2, 3).GetDateTime());
        }

        [Fact]
        public void BuildWorkbook_ShouldPreserveDateTimeOffsetAndLeaveNullCellsBlank()
        {
            var builder = new ClosedXmlWorkbookBuilder();
            var approvedAt = new DateTimeOffset(2026, 2, 1, 14, 30, 15, TimeSpan.FromHours(-5));
            var rows = new[]
            {
                new OptionalExportRow(approvedAt, null)
            };
            var columns = new ExcelColumnDefinition<OptionalExportRow>[]
            {
                new() { Header = "Approved At", ValueSelector = row => row.ApprovedAt },
                new() { Header = "Comment", ValueSelector = row => row.Comment, CellType = ExcelCellType.Text }
            };

            var bytes = builder.BuildWorkbook("Export", columns, rows);

            using var workbook = new XLWorkbook(new MemoryStream(bytes));
            var sheet = workbook.Worksheet("Export");

            Assert.Equal(approvedAt.ToString("O", CultureInfo.InvariantCulture), sheet.Cell(2, 1).GetString());
            Assert.True(sheet.Cell(2, 2).Value.IsBlank);
        }

        private sealed record ExportRow(string ProjectNumber, int Priority, DateTime StartDate);

        private sealed record OptionalExportRow(DateTimeOffset ApprovedAt, string? Comment);
    }
}
