# JayCo413.DataManager.Excel

`JayCo413.DataManager.Excel` contains Excel workbook support for DataManager consumers.

## Included Behavior

- Build new workbooks from typed rows and column definitions.
- Read worksheet rows into typed models using header-based column mappings.
- Query worksheet rows by applying a predicate after import.
- Update existing workbooks by matching rows on a header value.
- Append missing rows and add missing update columns when explicitly configured.

## Usage

Reference this package only from projects that import, export, query, or update Excel workbooks.

```csharp
var reader = new ClosedXmlWorkbookReader();
var rows = reader.ReadRows(stream, new ExcelReadOptions<MyRow>
{
    RowFactory = () => new MyRow(),
    Columns =
    [
        ExcelColumnMapping<MyRow>.For<string>("Project #", (row, value) => row.ProjectNumber = value),
        ExcelColumnMapping<MyRow>.For<DateTime>("Start Date", (row, value) => row.StartDate = value)
    ]
});
```

Excel is handled through workbook-specific contracts. It is not exposed as a relational `DbProvider`.
