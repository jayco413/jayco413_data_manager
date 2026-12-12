# JayCo413.DataManager.SqlServer

`JayCo413.DataManager.SqlServer` contains Microsoft SQL Server implementations for the provider-agnostic DataManager base abstractions.

## Included Behavior

- `SqlServerDbProvider` creates `SqlConnection` instances and supplies SQL Server migration-history DDL.
- SQL Server prod-to-dev copy planning and execution.
- SQL Server backup file lookup and default path helpers.
- `SqlPackage` location support for BACPAC-based copy operations.
- SQL Server non-query execution helpers used by maintenance workflows.

## Usage

Reference this package only from projects that select, configure, test, or execute SQL Server-specific behavior.

```csharp
var provider = SqlServerDbProvider.Instance;
var factory = new DbConnectionFactory(provider, connectionString);
```

Provider-agnostic repositories should continue to depend on `DbConnectionFactory` and `JayCo413.DataManager.Base` abstractions.
