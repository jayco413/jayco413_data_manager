# JayCo413.DataManager.PostgreSql

`JayCo413.DataManager.PostgreSql` contains PostgreSQL implementations for the provider-agnostic DataManager base abstractions, using Npgsql.

## Included Behavior

- `PostgreSqlDbProvider` creates `NpgsqlConnection` instances. Its configuration name is `PostgreSql`.
- PostgreSQL migration-history DDL and history queries for `DatabaseMigrationHistoryStore`, in lowercase `snake_case`.
- `PostgreSqlIdentifier` converts logical PascalCase names into unquoted lowercase `snake_case` identifiers and refuses anything outside the identifier alphabet.

## Usage

Reference this package only from projects that select, configure, test, or execute PostgreSQL-specific behavior.

```csharp
var provider = PostgreSqlDbProvider.Instance;
var factory = new DbConnectionFactory(provider, connectionString);
```

Provider-agnostic repositories should continue to depend on `DbConnectionFactory` and `JayCo413.DataManager.Base` abstractions.

## Naming

`PostgreSqlIdentifier.ToSnakeCase` checks the identifier alphabet and the 63-character limit only. It does not
reject reserved words: `User` becomes `user` and `Order` becomes `order`, which break unquoted DDL. Choose names that
are not reserved words.

PostgreSQL folds unquoted identifiers to lowercase, so PostgreSQL objects use lowercase `snake_case` and are never quoted. The migration history is stored in:

```sql
database_partial_history (
    folder_name varchar(200),      -- DatabaseMigrationTarget.Name
    partial_name varchar(260),     -- the partial file name
    applied_date_time timestamptz, -- defaults to now()
    CONSTRAINT pk_database_partial_history PRIMARY KEY (folder_name, partial_name)
)
```

The history table name is unqualified, so it is created in the first schema of the connection's `search_path`. To keep one logical database's history in a dedicated schema, set `Search Path` in the connection string.

## Writing PostgreSQL Partials

- A partial without `GO` lines is sent to the server as one command. Npgsql sends its statements as one batch, which PostgreSQL runs as one implicit transaction: if any statement fails, none of the partial is applied and no history row is written.
- Dollar-quoted bodies (`$$ ... $$`, `$tag$ ... $tag$`), plpgsql `:=` assignments, `DO` blocks, `@` inside strings and comments, operators such as `@>`, and `SECURITY DEFINER ... SET search_path` clauses pass through `SqlScriptExecutor` unchanged. This is covered by unit tests and by live tests against PostgreSQL 15.
- A line containing only `GO` (any case, surrounding whitespace allowed) still splits batches. Use it only for statements that must run outside a transaction block, such as `CREATE INDEX CONCURRENTLY`; each batch is then its own transaction. Do not write a line that is only `go` inside a function body.
- Parameterized Dapper calls work with Npgsql's `@Name` placeholders, including casts such as `@Document::jsonb`.
- A partial that fails in a later `GO` batch leaves its earlier batches committed and writes no history row, so
  re-running it repeats those earlier batches. Write batched partials so their earlier batches are re-runnable
  (`IF NOT EXISTS`, `CREATE OR REPLACE`), or keep a partial to one batch.
- Each partial and its history row are committed separately. If the process dies between the two, the partial is
  applied but unrecorded and the next run executes it again; idempotent partials are the defense here too.

## Running Migrations

Run one migrator at a time against a database. `CREATE TABLE IF NOT EXISTS` for the history table is not race-free
in PostgreSQL, and two migrators started together can both execute the same partial; the second then fails on the
history key after the partial's DDL has run. SQL Server's existence check has the same race. Serialize migrations
in the deployment step, or hold `pg_advisory_lock` around the run in the caller.

## Not Implemented

- **Production-to-development copy.** The SQL Server package implements `IProdToDevCopyProvider` with backups and BACPAC files. A PostgreSQL equivalent needs `pg_dump`/`pg_restore` or `CREATE DATABASE ... TEMPLATE`, which needs a role with `CREATEDB`. No such role was available to verify it, so it is deliberately left out rather than shipped untested.
- **Legacy two-variant SQL selection.** `SelectLegacySqlVariant` throws `NotSupportedException`, as the base class intends for new provider families. Use provider-keyed `SelectSql` maps instead.

## Tests

PostgreSQL behavior is tested in `tests/JayCo413.DataManager.Tests`. Unit tests need no database. The live integration
tests (`PostgreSqlMigrationIntegrationTests`) run against a development database that each developer names; nothing
about any database is in the repository. Copy `postgresql-test.local.json.example` to `postgresql-test.local.json` at the repository root (git-ignored)
and fill it in:

```json
{
  "host": "db.example.internal",
  "database": "example_dev",
  "username": "example_dev",
  "credentialTarget": "example-dev-db"
}
```

`port` is optional (default 5432). Each value can instead come from an environment variable:
`DATAMANAGER_POSTGRESQL_TEST_HOST`, `DATAMANAGER_POSTGRESQL_TEST_PORT`, `DATAMANAGER_POSTGRESQL_TEST_DATABASE`,
`DATAMANAGER_POSTGRESQL_TEST_USERNAME` and `DATAMANAGER_POSTGRESQL_TEST_CREDENTIAL_TARGET`. The password is read at
test time from the Windows Credential Manager generic credential named by `credentialTarget`. When any setting or
the credential is missing, the tests report themselves skipped. Never point them at production.

Each test creates its own `dm_test_<guid>` schema and drops it afterwards. The test role needs only `CREATE` on the
test database. It does not need `CREATEDB`.
