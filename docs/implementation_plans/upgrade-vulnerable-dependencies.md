# Upgrade Vulnerable Dependencies

## Objective And Request Summary

The author, 2026-10-08: "upgrade the vulnerable dependencies". `dotnet list package --vulnerable
--include-transitive` on `develop` reports:

| Package | Version | Severity | Advisory | Brought in by |
|---|---|---|---|---|
| `AngleSharp` | 0.17.1 | Moderate | GHSA-pgww-w46g-26qg | `HtmlSanitizer` 9.0.892 (Base) |
| `SQLitePCLRaw.lib.e_sqlite3` | 2.1.11 | High | GHSA-2m69-gcr7-jv3q | `Microsoft.Data.Sqlite` 10.0.5 (Sqlite) |

Both are transitive. Fix by upgrading the direct references where a patched chain exists, otherwise by pinning the
patched transitive package directly, and prove the build is free of NuGet audit warnings.

## Branch And Workspace

- Branch: `feature/upgrade-vulnerable-dependencies` from `develop` (created on GitHub the same day from `master`).
- Worktree: a sibling worktree, `../DataManager-deps`.

## Applicability Summary

- [x] Applicable - `AGENTS.md` (shared), `CHECKIN_GUIDELINES.md`, `IMPLEMENTATION_PLAN_GUIDELINES.md`.
- [x] Applicable - `DOTNET_PROJECT_METADATA_GUIDELINES.md`: package references change; package version bump.
- [x] Applicable - `Project Specific Guidelines/DATAMANAGER_PACKAGE_GUIDELINES.md`: a changed package gets a new
  version.
- [x] Applicable - `DATABASE_GUIDELINES.md` §4.1 (SQLite test hygiene): SQLite tests must still pass.
- [x] Not applicable - web, WPF, Java, installer guidelines.

## Checklist

- [x] [Model: anthropic/claude-opus-5-5] Upgrade `HtmlSanitizer` 9.0.892 → 9.2.1039 (brings `AngleSharp` 1.7.2,
  `AngleSharp.Css` 1.0.2) and `Microsoft.Data.Sqlite` 10.0.5 → 10.0.12 (brings `SQLitePCLRaw.lib.e_sqlite3`
  2.1.12); the audit then reports no vulnerable packages in any project.
- [x] [Model: anthropic/claude-opus-5-5] No transitive pin needed.
- [x] [Model: anthropic/claude-opus-5-5] `AngleSharp` jumped a major version (0.17 → 1.7) under the sanitizer, and
  `RtfHtmlConverter` had no tests, so added `RtfHtmlConverterTests`: formatting kept, fragment wrappers removed, a
  `javascript:` link that demonstrably reaches the sanitizer is removed, plain text is encoded, empty input.
- [x] [Model: anthropic/claude-opus-5-5] **Existing defect found by those tests and fixed**: RTF conversion has never
  worked on .NET Core. RtfPipe decodes through Windows code page 1252, which needs
  `CodePagesEncodingProvider` registered; without it every RTF input threw from RtfPipe's type initializer. The
  same three tests failed identically on the old `HtmlSanitizer` 9.0.892, proving the failure predates the upgrade.
  Fixed with a static constructor registering the provider.
- [x] [Model: anthropic/claude-opus-5-5] Version 2.0.0 → 2.0.1; `nupkgs/` added to `.gitignore`.

## Validation Record

- `dotnet build JayCo413.DataManager.slnx -c Release`: 0 warnings, 0 errors (the NU1902/NU1903 audit warnings are
  gone).
- `dotnet test JayCo413.DataManager.slnx -c Release`: 33 passed, 0 failed.
- `dotnet pack ... -o ./nupkgs`: eight packages at 2.0.1 (Base, Excel, SqlServer, Sqlite, each with symbols).
- `dotnet list ... package --vulnerable --include-transitive`: every project reports no vulnerable packages.

## Deviations

- Scope grew by one fix: the RTF code-page defect above. It was found by the tests needed to trust the upgrade, is a
  one-line change, and leaving a known-broken public API in a release that was being cut anyway would be worse.

## Lessons Learned

- A dependency upgrade under untested code is a prompt to write characterization tests first, and to run them on
  the old version too: that is how a long-standing defect was told apart from an upgrade regression here.

## Commits

_None yet._
