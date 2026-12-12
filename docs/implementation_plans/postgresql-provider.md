# Implementation Plan: PostgreSQL Provider Package

## Objective And Request Summary

Add a PostgreSQL provider package to JayCo413.DataManager (requested by a consuming application), using Npgsql, mirroring the SqlServer and
Sqlite provider packages. Deliver unit tests, integration tests against the real development PostgreSQL 15 server,
and proof that the DataManager migration path (`SqlPartialLoader` / `SqlScriptExecutor` / `DatabaseMigrator`)
runs real plpgsql partials (`$$` bodies, `:=`, a `DO` block, `@` inside a string, `SECURITY DEFINER ... SET
search_path`) without corruption. Pack the package locally so a consuming application can consume it from a local source.

Constraints from the requester: work only in this worktree; do not push, publish to any feed, or open PRs
(publishing is the author's decision); commit on the branch when validated.

## Branch And Workspace

- Repository worktree: a sibling worktree, `../DataManager-postgres`
- Branch: `feature/postgresql-provider`, created by the requesting agent from `origin/master` (see Deviations)
- Feature workspace: a per-feature workspace folder outside the repository
- Model: Claude Opus 5.5 (`claude-opus-5-5`)

## Applicability Summary

- [x] Applicable - `AGENTS.md`: plan first (this file was the first file created); scope control; production
  database safety (the integration target is a development database, not production);
  validation and warnings rules; external database live verification rule.
- [x] Applicable - `Guidelines/CHECKIN_GUIDELINES.md`: commit on the feature branch after validation. Push, PR and
  promotion are explicitly withheld by the requester, so the PR/review-thread workflow is not reached.
- [x] Applicable - `Guidelines/IMPLEMENTATION_PLAN_GUIDELINES.md`: this file and its required sections.
- [x] Applicable - `Guidelines/CSHARP_GUIDELINES.md`: one class per file, brace namespaces, testability (credential
  reading and settings are injectable/isolated in tests), `DisableParallelization.cs` already present.
- [x] Applicable - `Guidelines/COMMENTING_GUIDELINES.md`: XML docs on public members; inline comments for why.
- [x] Applicable - `Guidelines/DATABASE_GUIDELINES.md` (repository copy) and the shared copy at
  the shared `DATABASE_GUIDELINES.md`: provider packages own connection creation
  and migration-history DDL (§4); migrations through the DataManager components (§2). The shared copy's
  "PostgreSQL Exception: Lowercase snake_case" governs the PostgreSQL history table names. The repository copy
  does not yet contain that exception (see Deviations / follow-ups).
- [x] Applicable - `Project Specific Guidelines/DATAMANAGER_PACKAGE_GUIDELINES.md`: separate package per provider,
  `JayCo413.DataManager.*` naming, provider-specific namespace, centralized version, PostgreSQL behavior tested
  through the PostgreSQL package, external-database tests follow production safety rules.
- [x] Applicable - `Guidelines/SOLUTION_STRUCTURE_GUIDELINES.md`: new project goes in the `/src/` solution folder;
  pipeline file already in `/Pipelines/`; guideline folders unchanged.
- [x] Applicable - `INFRASTRUCTURE_CREDENTIALS_GUIDELINES.md` (shared): password read from WCM at test time via
  `CredRead`; never printed, logged or committed.
- [x] Not applicable - `Guidelines/JAVASCRIPT_GUIDELINES.md`, `Guidelines/CSS_GUIDELINES.md`,
  `Guidelines/HTML_FRONTEND_GUIDELINES.md`, `Guidelines/HTML_EMAIL_GUIDELINES.md`,
  `Guidelines/WEB_DEVELOPMENT_GUIDELINES.md`, `Guidelines/LOOK_AND_FEEL_GUIDELINES.md`, `Guidelines/color_scheme.json`:
  no web, script, style or email surface.
- [x] Not applicable - `Guidelines/USER_DOCUMENTATION_GUIDELINES.md`: no end-user UX; the package README and root
  README are developer documentation and are updated.
- [x] Not applicable - `Guidelines/CONFIGURATION_GUIDELINES.md`: no executable project or appsettings.
- [x] Not applicable - `Guidelines/AI_AGENT_GUIDELINES.md`: no AI prompts or model calls.

## Design Decisions

1. **Name**: `JayCo413.DataManager.PostgreSql`, provider name `PostgreSql`, display name `PostgreSQL`. The siblings
   write the "SQL" acronym as `Sql` (`SqlServer`, `Sqlite`), so `PostgreSql` is the established pattern.
2. **Driver**: Npgsql (latest stable 10.x on nuget.org).
3. **Migration history in snake_case**: the base `DatabaseMigrationHistoryStore` hard-codes PascalCase
   `SELECT PartialName FROM DatabasePartialHistory WHERE FolderName = ...`. Unquoted, PostgreSQL folds that to
   `partialname`/`databasepartialhistory`, so a snake_case table would never be found. Minimal base change: two new
   `virtual` methods on `DbProvider` (`BuildSelectExecutedPartialNamesSql`, `BuildRecordPartialExecutionSql`) whose
   defaults return the exact SQL used today; the history store calls them. SqlServer and Sqlite behavior is
   unchanged. The PostgreSQL provider maps the logical name `DatabasePartialHistory` to
   `database_partial_history` with columns `folder_name`, `partial_name`, `applied_date_time`.
4. **Version**: left at `2.0.0` on this branch at the coordinator's direction (a bump to 2.1.0 was made and
   reverted); the coordinator sets the release version when rebasing onto `feature/remove-azure-devops` and
   `feature/upgrade-vulnerable-dependencies` (which moves to 2.0.1). Because Base gains public members that the
   PostgreSQL package calls, the released Base must be a version newer than any Base already on a feed; an
   additive minor (for example 2.1.0) is recommended.
5. **Prod-to-dev copy**: deliberately not implemented. The SQL Server implementation is backup/BACPAC based; a
   PostgreSQL equivalent needs `pg_dump`/`pg_restore` or `CREATE DATABASE ... TEMPLATE`, which needs `CREATEDB`
   that the only available test role lacks, so it could not be verified. The master plan's Phase 10 owns
   template databases. Documented in the package README.
6. **Legacy two-variant SQL selection**: not supported (base default throws), as intended for new provider
   families; documented.
7. **Integration test settings**: defaults point at the development server; environment variables override
   them; the password comes only from a WCM target named in the local settings. Absent credential → `Assert.Skip` with a
   clear reason. Each test creates `dm_test_<guid>` and drops it with `CASCADE`; the drop refuses any name not
   matching `^dm_test_[0-9a-f]{32}$`.

## Implementation Checklist

- [x] Read guidelines, master plan, sibling providers, base migration code.
- [x] Baseline build/test on `origin/master`: build OK with 12 pre-existing NuGet audit warnings (see Validation);
  28 tests pass.
- [x] Base: add the two virtual history SQL methods; history store uses them; unit tests for default SQL; SQLite
      end-to-end regression against a pre-existing PascalCase history table.
- [x] Package tags add `postgresql` (version unchanged, see Design Decision 4).
- [x] `src/JayCo413.DataManager.PostgreSql`: csproj (Npgsql 10.0.3), `PostgreSqlDbProvider`, `PostgreSqlIdentifier`,
      README.
- [x] Solution `/src/` folder, test project reference, root README package list, base Migration and
      GeneralDatabase READMEs.
- [x] Unit tests: provider identity/connection type/DDL/history SQL; identifier conversion; executor batch
      splitting leaves plpgsql intact (fake connection capturing command text).
- [x] Integration tests: migrator end to end with the plpgsql partial; idempotent second run; history table shape;
      Dapper call to the function with parameters; atomic failed partial; `GO`-separated batches.
- [x] Build, test, pack; no new warning codes (pre-existing NuGet audit advisories only, see Validation).
- [x] Commit (two focused commits).

## Affected Code Paths And Verification

| Code path | Verification | Result |
|---|---|---|
| `DbProvider.BuildSelectExecutedPartialNamesSql` / `BuildRecordPartialExecutionSql` defaults | `DbProviderMigrationHistorySqlTests` (SqlServer, Sqlite pinned to the pre-change SQL) | Pass |
| `DatabaseMigrationHistoryStore` using the hooks (pre-change shape) | `SqliteMigrationHistoryRegressionTests.Migrator_UsesExistingPascalCaseHistoryTable_AndSkipsRecordedPartials` | Pass |
| `PostgreSqlDbProvider` identity, registry lookup, `CreateConnection` | `PostgreSqlDbProviderTests` | Pass |
| PostgreSQL history DDL and queries, identifier refusal | `PostgreSqlDbProviderTests`, `PostgreSqlIdentifierTests` | Pass |
| `SqlScriptExecutor` batch splitting of plpgsql | `SqlScriptExecutorPlpgsqlTests` (3) | Pass |
| Migrator + Npgsql + server on the plpgsql partial (bodies byte-exact in `pg_proc.prosrc`, `prosecdef`, `proconfig`, PUBLIC revoked, comment with `;` and `@`, DO block seeded via `:=`) | Live: `Migrator_AppliesPlpgsqlPartial_WithBodiesStoredExactly` | Pass |
| Dapper parameters (`@Name`, `@Doc::jsonb`, values containing `@`, `:=`, `$$`), RAISE propagation | Live: `Functions_CalledThroughDapperParameters_ReceiveValuesWithAtSignsIntact` | Pass |
| Idempotent re-run | Live: `Migrator_SecondRun_SkipsAppliedPartials` | Pass |
| History table shape in the test schema | Live: `HistoryTable_IsLowercaseSnakeCaseInsideTheTestSchema` | Pass |
| Failed partial is atomic (implicit transaction), no history row | Live: `FailingPartial_LeavesNoPartialSchemaAndNoHistoryRow` | Pass |
| `GO` batch runs outside the first batch's transaction (`CREATE INDEX CONCURRENTLY`) | Live: `GoSeparatedBatch_RunsOutsideTheFirstBatchTransaction` | Pass |
| Missing credential → skipped, not passed | Run with `DATAMANAGER_POSTGRESQL_TEST_CREDENTIAL_TARGET` set to a nonexistent target | 6 Skipped with the clear reason |
| Schema isolation and cleanup | Read-only query on the development server after the runs (`sudo -u postgres psql`): zero `dm_test_%` schemas, `public` empty | Clean |

Live target classification: a development database on the development server, a development database owned by the
development role; not production. Connection over SSL (`SslMode=Require`). The password was read via
`CredRead` at test time and was never printed, logged or written to disk.

## Validation Record

- Baseline (`origin/master`, before changes): `dotnet build -c Release` 0 errors, 12 warnings, all NuGet audit
  advisories in pre-existing transitive dependencies: NU1902 `AngleSharp` 0.17.1 (via `HtmlSanitizer` in Base)
  and NU1903 `SQLitePCLRaw.lib.e_sqlite3` 2.1.11 (via `Microsoft.Data.Sqlite`). `dotnet test`: 28 passed.
- Final (this branch): `dotnet restore` OK; `dotnet build -c Release --no-restore` 0 errors, 0 compiler (CS)
  warnings, only the same NU1902/NU1903 advisories (the new project inherits Base's AngleSharp advisory; Npgsql
  adds none). Per the coordinator these are fixed by `feature/upgrade-vulnerable-dependencies` and are
  deliberately not fixed here. `dotnet test -c Release --no-build`: 67 passed, 0 failed, 0 skipped (6 live).
  `dotnet pack -c Release --no-build -o .\nupkgs`: all five packages at 2.0.0, including
  `JayCo413.DataManager.PostgreSql.2.0.0.nupkg` (deps: Base 2.0.0, Npgsql 10.0.3) and `.snupkg`.
  Project-agnostic text check (pipeline script run locally): 0 matches.

## Deviations

- Branch base: the check-in guideline says `feature/X` branches from `develop`; the requesting agent created this
  branch from `origin/master` because the GitHub repository is a mirror of the Azure DevOps repository and the
  local `DataManager` clone has diverged. Recorded, not changed.
- Plan location: the request asked for a "repository-local" plan; this repository's own convention
  (`IMPLEMENTATION_PLAN_GUIDELINES.md` §1) puts it in the feature workspace, which is followed here.

- Scope change mid-task (coordinator, 2026-10-08): the author is removing all Azure DevOps hooks and mentions on a
  separate branch `feature/remove-azure-devops`, onto which this branch will be rebased. Therefore this branch does
  not touch `azure-pipelines.yml`, any feed/publishing text in `README.md` or
  `DATAMANAGER_PACKAGE_GUIDELINES.md`, or anything under `Guidelines/`. The package is described only in the root
  README's package list and its own `src` README. The pipeline needed no per-package wiring in any case: it builds,
  tests and packs the whole `.slnx`.

- Coordinator, later: do not change `Version` and do not fix the NuGet audit warnings; both are handled by
  branches landing before this one. The 2.1.0 bump was reverted.
- The repository-local `Guidelines/DATABASE_GUIDELINES.md` lacks the shared copy's PostgreSQL snake_case exception;
  left untouched per the scope change (the guideline sync belongs to the author's removal/sync branch).

## Lessons Learned

- The base history store's unquoted PascalCase SQL is a silent PostgreSQL trap: it would have created and queried
  `databasepartialhistory`. Provider-owned DDL alone was not enough; the queries had to move to the provider too.
- Npgsql already handles dollar quoting, `:=` and `@` correctly, and a multi-statement command is atomic. The only
  splitter hazard is the base `GO` regex, which is harmless unless a line is exactly `go`.
- Npgsql 10 reports `NpgsqlConnection.Host` as null until the connection opens.

## Independent Review

Not run: the requester withheld push and PR, so no PR approval gate was reached. Recommended before the PR to
`develop`: an Opus-routed review of the base `DbProvider` change (public API of a shared package) and the
provider's history naming.

## Commits

- `2525667` Let providers own migration-history queries (base hooks, base READMEs, SqlServer/Sqlite pin tests,
  SQLite end-to-end regression test).
- `95b51d0` Add JayCo413.DataManager.PostgreSql provider package (package, solution, test reference, unit and
  live tests, root README package list, package tag).

Not pushed (requester's instruction).

## Pull Requests

None: the requester withheld push, PR and publishing.

## Independent Review

Pass 1 of 3, 2026-10-08: Claude Opus 5.5 through the Agent tool (explicit `opus` override), read-only, over the
whole stack `origin/develop..HEAD` (Azure removal, dependency upgrade, this provider). Chosen because the base
library's migration-history change touches persisted state in every consumer's database. Verdict: approve after
fixes; no blockers. Findings and outcomes (threads on DataManager PRs #1-#3):

| # | Severity | Finding | Outcome |
|---|---|---|---|
| 1 | Major | Integration settings and plans named a consuming project's database, server and credential | Fixed: settings come only from environment variables or a git-ignored `postgresql-test.local.json`; plans scrubbed; consumer names and private addresses added to the blocked terms |
| 2 | Minor | Text check case-sensitive, unlike the pipeline step | Fixed: case-insensitive; skips `.vs`, `TestResults` and per-developer `*.local.*` files (PR #1) |
| 3 | Minor | Two migrators at once race on a new database | Documented: run one migrator at a time, or hold `pg_advisory_lock` (package README) |
| 4 | Minor | A partial and its history row commit separately; a failed later `GO` batch is not re-runnable | Documented in the package README |
| 5 | Minor | `AngleSharp` 0.17 → 1.x under consumers | Release note in the root README |
| 6 | Minor | `ToSnakeCase` passes reserved words | Documented in the package README |
| 7 | Nit | Mangled `.gitignore` comment | Fixed (PR #2) |
| 8 | Nit | `Directory.Build.props` lacks fields `DOTNET_PROJECT_METADATA_GUIDELINES.md` requires | Deferred, pre-existing: left as an open thread and a follow-up |
| 9 | Nit | Consumers of the former feed need a new package source | Release note in the root README |
