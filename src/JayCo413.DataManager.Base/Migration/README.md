# Incremental Database Partials

The migration namespace implements a simple incremental migration system based on numbered `.sql` partial files.

Each logical database target points at one partial directory and one configured `DbConnectionFactory`. Provider-specific folder names and dialect rules belong to the consuming solution or provider package, not this base package.

## Core Components

- `DatabasePartial`: metadata and SQL text for one partial file.
- `SqlPartialLoader`: discovers and loads partials from a directory.
- `SqlScriptExecutor`: executes SQL scripts against the target connection.
- `DatabaseMigrationHistoryStore`: records which partials have been applied.
- `DatabaseMigrationTarget`: describes the logical target name, partials directory, and connection factory.
- `DatabaseMigrator`: finds unapplied partials, executes them, and records success.

## Directory Layout

Each `DatabaseMigrationTarget` reads from exactly one partial directory. A solution may maintain multiple provider-specific directories for the same logical target, but each migration run receives only the directory for the provider currently being migrated.

Recommended generic shape:

```text
Database/
  Partials/
    MainApp/
      <ProviderName>/
        001_InitSchema.sql
        010_AddUsersTable.sql
```

Provider-specific guidance should define the supported provider folder names and whether folders must be kept one-for-one.

## File Naming

Partial files must follow this pattern:

```text
<SequenceNumber>_<DescriptiveName>.sql
```

Rules:

1. `<SequenceNumber>` must be an integer.
2. An underscore must immediately follow the number.
3. Everything after the underscore is the descriptive name.
4. The full file name, including `.sql`, is treated as the partial identity within that target.

Execution order is by sequence number, then by name when sequence numbers match.

## Execution History

`DatabaseMigrationHistoryStore` records executed partials in `DatabasePartialHistory`:

- `FolderName`: the `DatabaseMigrationTarget.Name`
- `PartialName`: the full partial file name
- `AppliedOn`: the application timestamp supplied by the provider-specific history DDL

Each `(FolderName, PartialName)` pair is executed at most once for the configured history database.

These are the logical names. A provider may store them under its own naming convention: the history DDL, the executed-partials query and the record statement all come from the provider (`BuildEnsureMigrationHistoryTableSql`, `BuildSelectExecutedPartialNamesSql`, `BuildRecordPartialExecutionSql`). SQL Server and SQLite use the PascalCase names above; PostgreSQL uses `database_partial_history` with `folder_name`, `partial_name` and `applied_date_time`.

Do not rename or delete partial files once they have been applied in a shared environment. Add a new higher-numbered partial to change behavior.

## Running Migrations

```csharp
var factory = new DbConnectionFactory(provider, connectionString);
var historyStore = new DatabaseMigrationHistoryStore(factory);

var target = new DatabaseMigrationTarget(
    name: "MainApp",
    partialsDirectory: @"Database\Partials\MainApp\<ProviderName>",
    connectionFactory: factory);

var migrator = new DatabaseMigrator(historyStore);
migrator.ApplyPendingPartials(target);
```

The caller is responsible for running each provider target that the solution supports.

## Batch Separators

`SqlScriptExecutor` recognizes lines containing only `GO`, ignoring whitespace and case, and treats them as batch separators. Provider-specific guidance should define whether `GO` is expected or optional for a given dialect.

## Checklist For A New Migration

1. Choose the logical target.
2. Determine the next sequence number.
3. Add the partial file or provider-aligned set of partial files required by the solution.
4. Implement equivalent logical behavior for every supported provider target.
5. Run the relevant migration tests or migration path for each affected provider target.
6. Commit related provider partials together.
