using ClosedXML.Excel;
using JayCo413.DataManager.Excel;
using Xunit;

namespace JayCo413.DataManager.Tests
{
    public sealed class ExcelWorkbookUpdaterTests
    {
        [Fact]
        public void UpdateWorkbook_ShouldUpdateMatchingRowsAndAppendMissingRows()
        {
            var workbookBytes = BuildWorkbook();
            var updater = new ClosedXmlWorkbookUpdater();
            var rows = new[]
            {
                new UpdateRow("12345", "Complete", 9),
                new UpdateRow("67890", "Queued", 3)
            };
            var options = new ExcelUpdateOptions<UpdateRow>
            {
                MatchColumnHeader = "Project #",
                MatchValueSelector = row => row.ProjectNumber,
                Rows = rows,
                AppendMissingRows = true,
                Columns =
                [
                    new ExcelColumnDefinition<UpdateRow> { Header = "Status", ValueSelector = row => row.Status },
                    new ExcelColumnDefinition<UpdateRow> { Header = "Priority", ValueSelector = row => row.Priority }
                ]
            };

            var updatedBytes = updater.UpdateWorkbook(new MemoryStream(workbookBytes), options);

            using var workbook = new XLWorkbook(new MemoryStream(updatedBytes));
            var sheet = workbook.Worksheet("Projects");

            Assert.Equal("Complete", sheet.Cell(2, 2).GetString());
            Assert.Equal("Priority", sheet.Cell(1, 3).GetString());
            Assert.Equal(9, sheet.Cell(2, 3).GetValue<int>());
            Assert.Equal("67890", sheet.Cell(3, 1).GetString());
            Assert.Equal("Queued", sheet.Cell(3, 2).GetString());
            Assert.Equal(3, sheet.Cell(3, 3).GetValue<int>());
        }

        [Fact]
        public void UpdateWorkbook_ShouldTreatMatchValuesAsCaseSensitive()
        {
            var workbookBytes = BuildWorkbook(("ABC", "Upper"), ("abc", "Lower"));
            var updater = new ClosedXmlWorkbookUpdater();
            var options = new ExcelUpdateOptions<UpdateRow>
            {
                MatchColumnHeader = "Project #",
                MatchValueSelector = row => row.ProjectNumber,
                Rows = [new UpdateRow("abc", "Updated", 0)],
                Columns =
                [
                    new ExcelColumnDefinition<UpdateRow> { Header = "Status", ValueSelector = row => row.Status }
                ]
            };

            var updatedBytes = updater.UpdateWorkbook(new MemoryStream(workbookBytes), options);

            using var workbook = new XLWorkbook(new MemoryStream(updatedBytes));
            var sheet = workbook.Worksheet("Projects");

            Assert.Equal("Upper", sheet.Cell(2, 2).GetString());
            Assert.Equal("Updated", sheet.Cell(3, 2).GetString());
        }

        [Fact]
        public void UpdateWorkbook_ShouldRejectDuplicateMatchValues()
        {
            var workbookBytes = BuildWorkbook(("ABC", "First"), ("ABC", "Second"));
            var updater = new ClosedXmlWorkbookUpdater();
            var options = new ExcelUpdateOptions<UpdateRow>
            {
                MatchColumnHeader = "Project #",
                MatchValueSelector = row => row.ProjectNumber,
                Rows = [new UpdateRow("ABC", "Updated", 0)],
                Columns =
                [
                    new ExcelColumnDefinition<UpdateRow> { Header = "Status", ValueSelector = row => row.Status }
                ]
            };

            var exception = Assert.Throws<InvalidOperationException>(() => updater.UpdateWorkbook(new MemoryStream(workbookBytes), options));

            Assert.Equal("Duplicate Excel row match value 'ABC' was found.", exception.Message);
        }

        private static byte[] BuildWorkbook()
        {
            return BuildWorkbook(("12345", "Active"));
        }

        private static byte[] BuildWorkbook(params (string ProjectNumber, string Status)[] rows)
        {
            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Projects");
            sheet.Cell(1, 1).Value = "Project #";
            sheet.Cell(1, 2).Value = "Status";

            for (var index = 0; index < rows.Length; index++)
            {
                var rowNumber = index + 2;
                sheet.Cell(rowNumber, 1).Value = rows[index].ProjectNumber;
                sheet.Cell(rowNumber, 2).Value = rows[index].Status;
            }

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        private sealed record UpdateRow(string ProjectNumber, string Status, int Priority);
    }
}
