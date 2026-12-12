# JayCo413.DataManager.Base

`JayCo413.DataManager.Base` contains provider-agnostic building blocks for data access, migration orchestration, configuration snapshots, environment-copy orchestration, IO abstractions, paging/search helpers, and conversion utilities.

The package intentionally does not reference concrete database client packages. Relational provider packages, such as SQL Server or SQLite implementations, supply concrete `DbProvider` types. Non-relational packages can share provider identity through `IDataProvider` without pretending to expose an ADO.NET connection.

## Features

### General Database Infrastructure

- `IDataProvider` defines common provider identity.
- `DbProvider` defines ADO.NET relational provider behavior for repositories and migrations.
- `DbProviderRegistry` resolves configured provider names to available provider implementations.
- `DbConnectionFactory` creates provider-specific connections through the configured `DbProvider`.
- `DatabaseConnectionOptionsCatalog` resolves named `DatabaseConnectionSettings` entries into validated runtime options and factories.
- `BaseRepository` provides connection helpers, transaction helpers, and provider-aware SQL selection.
- `IDbModule` and `IServiceCollection.AddDbModule<TModule>()` standardize DI wiring for provider plus connection string.

### Database Migrations

- `DatabaseMigrationTarget` describes a logical database, SQL partial directory, and connection factory.
- `DatabasePartial` represents a single SQL partial file.
- `SqlPartialLoader` discovers and loads SQL partials from the filesystem.
- `DatabaseMigrationHistoryStore` tracks which partials have been applied.
- `SqlScriptExecutor` executes SQL scripts against the configured provider connection.
- `DatabaseMigrator` orchestrates migration runs.

### Database Maintenance

- `ProdToDevCopyOrchestrator` coordinates provider-agnostic production-to-development copy decisions.
- `IProdToDevCopyProvider` lets provider packages implement concrete copy planning and execution.
- Logging and plan models remain in the base package so callers can use one orchestration surface.

### Utilities

- `RtfHtmlConverter` converts RTF or plain text into sanitized HTML fragments or full documents.
- IO abstractions allow file and process behavior to be tested without invoking the real filesystem or process runner.

## Intended Usage

Reference `JayCo413.DataManager.Base` from libraries that need common database abstractions but do not need a concrete provider dependency. Reference provider-specific packages only where concrete provider behavior is selected, configured, or tested.

```csharp
public sealed class MyFeatureDbModule : IDbModule
{
    public void Register(IServiceCollection services, DbProvider provider, string connectionString)
    {
        services.AddSingleton(_ => new MyFeatureConnectionFactory(provider, connectionString));
        services.AddSingleton<IMyRepository, MyRepository>();
    }
}
```

Application startup supplies the concrete provider:

```csharp
services.AddDbModule<MyFeatureDbModule>(provider, connectionString);
```

Applications that configure multiple logical databases can bind names to `DatabaseConnectionSettings` and resolve each one through a shared catalog:

```csharp
var registry = new DbProviderRegistry(new[] { provider });
var catalog = new DatabaseConnectionOptionsCatalog(
    databaseSettingsByName,
    registry);

var primaryFactory = catalog.CreateFactory("PrimaryDb");
var reportingOptions = catalog.GetRequired("ReportingDb");
```

Relational provider packages should derive from `DbProvider` and implement connection creation, migration-history DDL, and any provider-specific maintenance behavior outside this base package. Non-relational providers should use narrower capability interfaces rather than forcing data into the relational provider shape.
