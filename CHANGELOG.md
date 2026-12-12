# Changelog

All notable changes to the `JayCo413.DataManager.*` packages are documented in this file. All packages share one
version. The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the packages adhere
to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [2.1.2] - 2026-12-12

### Changed

- Each package now has its own NuGet tags instead of one shared list.

### Security

- `JayCo413.DataManager.SqlServer` now depends on `Microsoft.Data.SqlClient` 7.1.2 (was 7.0.0), which moves the
  transitive `System.Security.Cryptography.Pkcs` off the vulnerable 9.0.13
  ([GHSA-846f-f764-76mx](https://github.com/advisories/GHSA-846f-f764-76mx),
  [GHSA-2fmv-rv2c-59x7](https://github.com/advisories/GHSA-2fmv-rv2c-59x7)).

### Changed

- `JayCo413.DataManager.Excel` depends on `ClosedXML` 0.105.1 (was 0.105.0).
- Package metadata prepared for public distribution: corrected repository and project URLs, package icon,
  SourceLink with embedded untracked sources, deterministic CI builds, release-notes link.
- MIT `LICENSE`, contributing, security and code-of-conduct documents, CI and a tag-triggered release workflow.
- Repository portability: CI fails on machine-specific paths or hosts (`tools/Test-Portability.ps1`), the SDK is
  pinned in `global.json`, and `postgresql-test.local.json.example` documents the optional live-test settings.

## [2.1.1] - 2026-10-08

### Changed

- Complete package metadata (authors, company, copyright) for Slade Digital, LLC.

## [2.1.0] - 2026-10-08

### Added

- New package `JayCo413.DataManager.PostgreSql` (Npgsql), with `snake_case` migration history.
- `DbProvider` gains two virtual migration-history query methods. Their defaults are the previous SQL, so SQL Server
  and SQLite behave exactly as before.

### Fixed

- `RtfHtmlConverter` works on .NET Core: it registers the code-page encodings RtfPipe needs.

### Security

- `HtmlSanitizer` 9.2.1039 and `Microsoft.Data.Sqlite` 10.0.12. `JayCo413.DataManager.Base` now depends, through
  `HtmlSanitizer`, on `AngleSharp` 1.7.2 or later (was exactly 0.17.1). A consumer that pins `AngleSharp` 0.17
  directly must move to 1.x.

### Removed

- Packages are no longer published to a hosted feed; 2.1.x was distributed from a local package source.

## [2.0.0] - 2026-06-03

### Added

- Named database connection catalog (`DatabaseConnectionOptionsCatalog`) with a configurable primary database
  section, and the `JayCo413.DataManager.Excel` workbook package.

[Unreleased]: https://github.com/jayco413/jayco413_data_manager/compare/v2.1.2...HEAD
[2.1.2]: https://github.com/jayco413/jayco413_data_manager/releases/tag/v2.1.2
