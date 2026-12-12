# JayCo413.DataManager

[![CI](https://github.com/jayco413/jayco413_data_manager/actions/workflows/ci.yml/badge.svg)](https://github.com/jayco413/jayco413_data_manager/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

Reusable .NET 10 data-access infrastructure: provider-neutral database abstractions on top of ADO.NET and Dapper,
a named connection catalog, SQL-partial database migrations with history tracking, production-to-development
database copy orchestration, paging/search helpers, RTF/HTML conversion, and Excel workbook import/export, with
separate provider packages for SQL Server, SQLite and PostgreSQL.

## Why

Applications that talk to more than one database engine tend to re-implement the same plumbing: picking a
provider from configuration, opening connections, applying ordered SQL scripts exactly once, and refreshing a
development database from production safely. These packages keep that plumbing in one tested place while the
base package stays free of any concrete database client dependency.

## Packages

- `JayCo413.DataManager.Base` contains provider-agnostic database abstractions, named database connection catalog support, migration helpers, paging/search helpers, prod-to-dev orchestration contracts, file/process abstractions, and RTF/HTML conversion.
- `JayCo413.DataManager.Excel` contains Excel workbook import, query, export, and update support through workbook-specific contracts.
- `JayCo413.DataManager.SqlServer` contains SQL Server provider support, SQL Server migration-history DDL, and SQL Server prod-to-dev copy implementation.
- `JayCo413.DataManager.Sqlite` contains SQLite provider support and SQLite migration-history DDL.
- `JayCo413.DataManager.PostgreSql` contains PostgreSQL (Npgsql) provider support and lowercase `snake_case` PostgreSQL migration history.

Applications should reference only the provider packages they compose or test. Libraries that only need provider-neutral database abstractions should reference `JayCo413.DataManager.Base`. Excel workbook behavior is intentionally exposed through capability-specific contracts instead of the relational `DbProvider` abstraction.

## Install

The packages are not on nuget.org yet. Until they are, build them locally (see Build) and add the output folder
as a package source in your solution's `nuget.config`:

```xml
<configuration>
  <packageSources>
    <add key="local-datamanager" value="path/to/nupkgs" />
  </packageSources>
</configuration>
```

Then reference the packages you need with an explicit version:

```powershell
dotnet add package JayCo413.DataManager.Base --version 2.1.2
dotnet add package JayCo413.DataManager.SqlServer --version 2.1.2
```

## Usage

Libraries depend only on the provider-neutral base package and register themselves through an `IDbModule`:

```csharp
public sealed class MyFeatureDbModule : IDbModule
{
    public void Register(IServiceCollection services, DbProvider provider, string connectionString)
    {
        services.AddSingleton(_ => new DbConnectionFactory(provider, connectionString));
        services.AddSingleton<IMyRepository, MyRepository>();
    }
}
```

The application picks the concrete provider at startup:

```csharp
services.AddDbModule<MyFeatureDbModule>(SqlServerDbProvider.Instance, connectionString);
```

Each package README (shown on its package page) documents its own API: [Base](src/JayCo413.DataManager.Base/README.md),
[SqlServer](src/JayCo413.DataManager.SqlServer/README.md), [Sqlite](src/JayCo413.DataManager.Sqlite/README.md),
[PostgreSql](src/JayCo413.DataManager.PostgreSql/README.md), [Excel](src/JayCo413.DataManager.Excel/README.md).

## Build

Requirements: the [.NET 10 SDK](https://dotnet.microsoft.com/download). CI runs on Windows.

```powershell
dotnet restore .\JayCo413.DataManager.slnx
dotnet build .\JayCo413.DataManager.slnx -c Release
dotnet test .\JayCo413.DataManager.slnx -c Release
dotnet pack .\JayCo413.DataManager.slnx -c Release -o .\nupkgs
```

All packages share one version, set in `Directory.Build.props`. Bump it before packing changed contents, so a
consumer never restores different bits under a version it already cached. Release history is in
[CHANGELOG.md](CHANGELOG.md).

The live PostgreSQL integration tests are skipped unless you configure a test database; see
[CONTRIBUTING.md](CONTRIBUTING.md).

## Project-Agnostic Text

These packages are reusable across solutions, so repository text must not name the projects that use them. The
`ProjectAgnosticTextTests` test scans the repository's text files for the blocked terms and fails the test run if
any appear.

## Contributing

Contributions are welcome. See [CONTRIBUTING.md](CONTRIBUTING.md) and the [Code of Conduct](CODE_OF_CONDUCT.md).
Report security issues privately as described in [SECURITY.md](SECURITY.md).

## License

[MIT](LICENSE) © Slade Digital, LLC
