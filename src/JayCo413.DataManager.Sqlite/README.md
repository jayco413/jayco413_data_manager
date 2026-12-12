# JayCo413.DataManager.Sqlite

`JayCo413.DataManager.Sqlite` contains SQLite implementations for the provider-agnostic DataManager base abstractions.

## Included Behavior

- `SqliteDbProvider` creates `SqliteConnection` instances.
- SQLite migration-history DDL for `DatabaseMigrationHistoryStore`.
- Legacy two-variant SQL selection compatibility for existing repositories that still use the two-string helper.

## Usage

Reference this package only from projects that select, configure, test, or execute SQLite-specific behavior.

```csharp
var provider = SqliteDbProvider.Instance;
var factory = new DbConnectionFactory(provider, connectionString);
```

SQLite is commonly useful for disposable local or automated tests, but each consuming solution owns the rules for when SQLite is a supported runtime or test provider.
