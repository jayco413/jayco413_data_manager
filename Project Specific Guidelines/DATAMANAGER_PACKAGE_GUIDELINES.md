# DataManager Package Guidelines

These rules are specific to the `JayCo413.DataManager` repository. Reusable database policy remains in the shared `DATABASE_GUIDELINES.md` (see `AGENTS.md`).

## 1. Package Boundaries

- `JayCo413.DataManager.Base` must remain provider-agnostic.
- `JayCo413.DataManager.SqlServer` owns SQL Server-specific dependencies, connection creation, migration-history DDL, and SQL Server maintenance operations.
- `JayCo413.DataManager.Sqlite` owns SQLite-specific dependencies, connection creation, and migration-history DDL.
- `JayCo413.DataManager.PostgreSql` owns Npgsql, PostgreSQL connection creation, and its lowercase `snake_case` migration-history DDL and queries (the shared PostgreSQL naming exception).
- Future providers, such as MySQL, must be added as separate packages instead of adding closed provider switches to the base package.
- Non-relational providers must use capability-specific contracts rather than forcing non-relational sources into the ADO.NET `DbProvider` shape.

## 2. Naming

- Package IDs, project names, and assembly names must use the `JayCo413.DataManager.*` prefix.
- Public namespaces must use `JayCo413.DataManager.*`.
- Provider packages should expose concrete provider types under provider-specific namespaces, such as `JayCo413.DataManager.SqlServer` or `JayCo413.DataManager.Sqlite`.

## 3. Versioning And Publishing

- Package versions are centralized in `Directory.Build.props` unless a provider package needs an explicit documented exception.
- Packages must be built and tested before they are packed.
- Package metadata shared by all packages (license, URLs, icon, readme, SourceLink, symbols, XML docs) lives in
  `src/Directory.Build.props`; a project file only adds its own `Description` and dependencies.
- CI (`.github/workflows/ci.yml`) builds, tests and packs every push and pull request. Packages may also be packed
  locally into the git-ignored `nupkgs` folder and consumed from a local package source.
- Publishing is tag-driven: pushing `vX.Y.Z` on `master` runs `.github/workflows/release.yml`, which fails unless the
  tag equals `Version` in `Directory.Build.props`, then tests, packs, creates a GitHub Release with the packages
  attached and, only when the repository is public, pushes to nuget.org through Trusted Publishing (GitHub OIDC;
  nuget.org policy for owner `jayco413`, this repository and `release.yml`; no stored API key). Never push a
  `v*` tag unless the release is intended to be published.
- A changed package gets a new version before it is packed; never repack different contents under an existing
  version.
- Package consumers should pin explicit versions instead of floating versions.

## 4. Tests

- Provider-neutral behavior belongs in tests that reference `JayCo413.DataManager.Base`.
- SQL Server-specific behavior must be tested through `JayCo413.DataManager.SqlServer`.
- SQLite-specific behavior must be tested through `JayCo413.DataManager.Sqlite`.
- Tests that require external or production-like databases must follow the production database safety rules in `AGENTS.md`.
