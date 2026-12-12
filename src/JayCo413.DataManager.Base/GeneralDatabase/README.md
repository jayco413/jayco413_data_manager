# JayCo413.DataManager.Base General Database

This namespace contains the provider-agnostic database abstractions used by repositories and application composition code.

## `IDataProvider`

`IDataProvider` contains provider identity shared by provider capabilities. It is intentionally narrow so future non-relational packages can participate in provider discovery without implementing relational database behavior.

## `DbProvider`

`DbProvider` is the base type for ADO.NET relational database providers. A relational provider supplies:

- a stable configuration name,
- an optional display name,
- connection creation,
- migration-history DDL,
- optionally, migration-history queries when its history table uses different names (the defaults use the PascalCase names shared by SQL Server and SQLite),
- legacy two-variant SQL selection when a provider package supports it.

Concrete relational provider packages should derive from this type. The base package should not add switches for specific database engines. Non-relational providers should use separate capability-specific abstractions.

## `DbProviderRegistry`

`DbProviderRegistry` maps configured provider names to concrete provider instances. Applications should register the provider packages they support and parse configuration through the registry so unsupported provider names fail fast with clear messages.

## `DbConnectionFactory`

Repositories depend on `DbConnectionFactory`, not concrete provider connection types. The factory delegates connection creation to the configured `DbProvider`.

## `DatabaseConnectionOptionsCatalog`

Applications that configure more than one logical database can use `DatabaseConnectionOptionsCatalog` to resolve named `DatabaseConnectionSettings` entries through a shared `DbProviderRegistry`. `GetRequired("PrimaryDb")` returns the resolved `DbProvider` and connection string. `CreateFactory("ReportingDb")` returns a `DbConnectionFactory` for that named database.

## `BaseRepository`

Repositories inherit from `BaseRepository` to use common connection and transaction helpers:

- `OpenConnectionAsync()`
- `OpenConnection()`
- `ExecuteInTransactionAsync(...)`
- `SelectSql(...)`

New provider-aware SQL should prefer provider-keyed selection. The two-string `SelectSql` overload remains for existing two-provider repositories and should not be used as the default shape for new provider families.

## `IDbModule` And `AddDbModule`

Feature libraries expose an `IDbModule` when they need standardized registration of their connection factory and repositories.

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

Applications then register the module with the selected provider and connection string:

```csharp
services.AddDbModule<MyFeatureDbModule>(provider, connectionString);
```
