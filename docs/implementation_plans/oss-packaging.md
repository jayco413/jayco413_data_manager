# OSS packaging and NuGet readiness

## Objective

Prepare `jayco413/jayco413_data_manager` to be a public, MIT-licensed open-source project whose
`JayCo413.DataManager.*` packages would pass a nuget.org review (December 2026 reorganization; coordinator notes in
the reorganization notes kept outside this repository). Publishing the repository and the packages was held for an
explicit owner decision; the owner later approved both (see the follow-up section below).

## Branch and workspace

- Branch: `feature/oss-packaging` from `develop`.
- Workspace: a workspace folder outside the repository.

## Applicability Summary

- [x] Applicable - `AGENTS.md`: minimal pointer, unchanged.
- [x] Applicable - `CHECKIN_GUIDELINES.md`: feature -> develop PR, then release -> master and sync-back.
- [x] Applicable - `Project Specific Guidelines/DATAMANAGER_PACKAGE_GUIDELINES.md`: package boundaries/naming kept; section 3 updated because CI packing and a guarded nuget.org release workflow now exist (guideline change -> independent review required).
- [x] Not applicable - `MODEL_DELEGATION_GUIDELINES.md`: OpenCode Task-tool delegation is unavailable in this Claude Code session (tooling limitation recorded). This worker session was also not permitted to spawn a reviewer sub-agent, so a documented stricter self-review is used (see Review).
- [x] Applicable - `IMPLEMENTATION_PLAN_GUIDELINES.md`: this file.
- [x] Applicable - `CSHARP_GUIDELINES.md`: no C# behavior change; XML docs must build without warnings.
- [x] Not applicable - `DESKTOP_WPF_GUIDELINES.md`, `JAVA_DESKTOP_GUIDELINES.md`: libraries only.
- [x] Applicable - `DOTNET_PROJECT_METADATA_GUIDELINES.md`: package metadata centralized in `Directory.Build.props` / `src/Directory.Build.props`; version 2.1.1 -> 2.1.2.
- [x] Not applicable - `JAVASCRIPT_GUIDELINES.md`, `CSS_GUIDELINES.md`, `HTML_FRONTEND_GUIDELINES.md`, `WEB_DEVELOPMENT_GUIDELINES.md`: no web code.
- [x] Applicable - `DATABASE_GUIDELINES.md`: reviewed; no database access behavior changes. Live PostgreSQL integration tests keep skipping when no settings/credential exist (CI).
- [x] Applicable - `USER_DOCUMENTATION_GUIDELINES.md`: README / package READMEs / CHANGELOG updated.
- [x] Not applicable - `SAVE_FILE_GUIDELINES.md`: no save files.
- [x] Applicable - `SOLUTION_STRUCTURE_GUIDELINES.md`: workflow YAML added under the `/Pipelines/` solution folder.
- [x] Not applicable - `WINDOWS_INSTALLER_GUIDELINES.md`: no installer.

## Checklist

- [x] [Model: anthropic/claude-opus-5-5] gitleaks full-history scan (all refs, incl. `legacy/pre-mirror-master`): no leaks. Manual grep: only placeholder test credentials (`Pass123!`, `pass`), no real secrets.
- [x] [Model: anthropic/claude-opus-5-5] Verified local branches equal origin (the tracker's "7 unpushed commits" were already pushed).
- [x] [Model: anthropic/claude-opus-5-5] HEAD review for employer-specific text: none outside historical plan worktree paths; the existing `ProjectAgnosticTextTests` guard stays.
- [x] [Model: anthropic/claude-opus-5-5] Security: `Microsoft.Data.SqlClient` 7.0.0 -> 7.1.2 removes the vulnerable transitive `System.Security.Cryptography.Pkcs` 9.0.13 (NU1902/NU1903 warnings).
- [x] [Model: anthropic/claude-opus-5-5] Shared package metadata (`src/Directory.Build.props`): correct repository URL, readme, icon, SourceLink, snupkg, XML docs, deterministic CI build, warnings as errors.
- [x] [Model: anthropic/claude-opus-5-5] Original package icon (`assets/icon.png`).
- [x] [Model: anthropic/claude-opus-5-5] LICENSE, CONTRIBUTING, SECURITY, CODE_OF_CONDUCT, CHANGELOG, .editorconfig, issue/PR templates, Dependabot.
- [x] [Model: anthropic/claude-opus-5-5] CI workflow (build, test, pack, artifacts) and release workflow (tag -> test, pack, guarded nuget.org push, GitHub Release).
- [x] [Model: anthropic/claude-opus-5-5] PR to develop, review, merge; release to master; sync-back.
- [x] [Model: anthropic/claude-opus-5-5] Neutral GitHub description/topics; Dependabot alerts on (visibility later changed by the owner's decision, below).

## Follow-up: portability (`feature/portability`)

New owner rule (reorganization decisions): every repository must work when cloned on another computer.

- [x] [Model: anthropic/claude-opus-5-5] `tools/Test-Portability.ps1` (shared template) run first in CI; justified exceptions in `.portability-allow` (`AGENTS.md`, sample SQL Server backup paths in in-memory tests).
- [x] [Model: anthropic/claude-opus-5-5] Machine-specific paths in implementation plans replaced with neutral wording.
- [x] [Model: anthropic/claude-opus-5-5] `global.json` (SDK 10.0.100, latestFeature) so CONTRIBUTING's pin claim is true; workflows use it.
- [x] [Model: anthropic/claude-opus-5-5] `postgresql-test.local.json.example` checked in; docs point to it.
- [x] [Model: anthropic/claude-opus-5-5] SECURITY.md / CODE_OF_CONDUCT.md re-copied from templates: reports go through GitHub private reporting, no personal email.
- Packages are still 2.1.2: it has not been released, so the PostgreSql README text change ships in 2.1.2.

## Follow-up: public republish with a fresh history (2026-12-12)

- Owner decision: the repository is published with a single-commit history because the old history contained
  internal details. The full history, PR and issue exports are archived
  privately by the maintainer; the old GitHub repository was deleted and recreated under the same name.
- Release publishing uses nuget.org Trusted Publishing (GitHub OIDC, `NuGet/login`), only from the public repository;
  no API key is stored.
- [x] [Model: anthropic/claude-opus-5-5] Fresh repository: orphan commit of the reviewed `master` tree, `develop` at the same commit; gitleaks clean.
- [x] [Model: anthropic/claude-opus-5-5] CI green on the new repository (independent review of #1 and #3, release #4, sync-back #5); gitleaks, author and portability checks on every commit; flip public; enable secret scanning, push protection, Dependabot alerts/updates, private vulnerability reporting.
- [x] [Model: anthropic/claude-opus-5-5] Tag `v2.1.2` on `master` after inspecting the packed `.nupkg`/`.snupkg`; release run 49036695512 pushed all five packages and symbols to nuget.org through Trusted Publishing and created the GitHub Release.

## Code paths and validation

| Path | Verification |
|---|---|
| `src/*/*.csproj`, `Directory.Build.props`, `src/Directory.Build.props` | `dotnet build`/`dotnet pack -c Release` with 0 warnings; `.nupkg`/`.snupkg` contents inspected |
| `JayCo413.DataManager.SqlServer` dependency upgrade | full test suite (SQL Server unit tests) |
| `PostgreSqlMigrationIntegrationTests` | skip path verified with no local settings (CI situation) |
| `.github/workflows/*.yml` | GitHub Actions run on the PR |

## Validation record

- Baseline before changes: 67 passed, 6 failed. The 6 failures are the live PostgreSQL integration tests, which
  could not reach the configured local test server (environment issue, not code; out of scope).
- After changes, without local PostgreSQL settings (CI situation): build 0 warnings / 0 errors; tests 67 passed,
  6 skipped; `dotnet pack -c Release -p:CI=true` produced 5 `.nupkg` + 5 `.snupkg` with dll, xml, README.md, icon.png,
  license expression and a SourceLink map in the pdb.
- PR #9 CI run 49027052767: build, test (67 passed, 6 skipped) and pack passed on windows-latest.
- Release workflow PowerShell (tag/version guard, CHANGELOG section extraction) exercised locally against 2.1.2.

## Deviations

- Version 2.1.1 -> 2.1.2: package metadata (repository URL, icon, SourceLink) and the SqlClient security update change
  package contents, and the package guideline forbids repacking different contents under an existing version.

## Review

Independent reviewer-agent: unavailable to this worker session (cannot spawn sub-agents). Fallback per
`CHECKIN_GUIDELINES.md`: stricter self-review, recorded on the PR as `Code Review` threads.

## Lessons Learned

- GitHub keeps `refs/pull/*` for merged PRs, so rewriting history with filter-repo does not remove old commits from a
  repository that has PRs; making a repository public publishes them.

## Commits / PRs

- `b2e6a35` Prepare the DataManager packages for open-source distribution (2.1.2)
- Follow-up commit for Code Review 001 (actions majors).
- PR #9 `feature/oss-packaging` -> `develop`: https://github.com/jayco413/jayco413_data_manager/pull/9
  - PR description starts with a plain-English summary.
  - Code Review 001: Actions use deprecated Node runtime majors - Active -> Pending -> Fixed -> Closed.
  - Code Review 002: README install text assumes packages are unpublished - Accepted with Conditions (owner updates it when publishing).
