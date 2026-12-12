# Remove Azure DevOps From DataManager

## Objective And Request Summary

The author, 2026-10-08: "get rid of the azure devops hooks/mentions/etc. that is not necessary anymore and should be
removed." This repository was mirrored from Azure DevOps to GitHub (`95ff493 Mirror Azure master as JayCo413
DataManager`), but still carried the Azure build pipeline, internal-feed publishing rules, and repository-local
copies of old guidelines whose check-in workflow is written for Azure DevOps.

Requested alongside a PostgreSQL provider for this repository (separate branch `feature/postgresql-provider`, rebased
onto this one).

## Branch And Workspace

- Branch: `feature/remove-azure-devops` from `origin/master` (GitHub has no `develop` branch yet; recorded as a
  deviation). Worktree: a sibling worktree, `../DataManager-noazure`.
- The local `DataManager` checkout's `master` has an unrelated, diverged pre-mirror history and is left untouched.

## Applicability Summary

- [x] Applicable - `AGENTS.md`: replaced by the minimal pointer to the shared guidelines (below).
- [x] Applicable - shared `AGENTS.md`, `CHECKIN_GUIDELINES.md`, `IMPLEMENTATION_PLAN_GUIDELINES.md`,
  `SOLUTION_STRUCTURE_GUIDELINES.md` §1 (shared guidelines must not be copied into a repository; the solution's
  `/Guidelines/` folder holds only `AGENTS.md`).
- [x] Applicable - `DOTNET_PROJECT_METADATA_GUIDELINES.md`: reviewed; no package metadata referenced Azure.
- [x] Applicable - `Project Specific Guidelines/DATAMANAGER_PACKAGE_GUIDELINES.md`: rewritten publishing section.
- [x] Not applicable - web, WPF, Java, installer, database-behavior guidelines: no code behavior change.

## Changes

- [x] [Model: anthropic/claude-opus-5-5] Delete `azure-pipelines.yml` and the slnx `/Pipelines/` folder.
- [x] [Model: anthropic/claude-opus-5-5] Keep the pipeline's one substantive check, the project-agnostic text scan,
  as a unit test so it still runs on every `dotnet test`.
- [x] [Model: anthropic/claude-opus-5-5] Rewrite README consumption and publishing: packages are built locally with
  `dotnet pack` and consumed from a local package source; no internal feed.
- [x] [Model: anthropic/claude-opus-5-5] Rewrite the package guideline's versioning and publishing rules to match.
- [x] [Model: anthropic/claude-opus-5-5] Remove the repository-local `Guidelines/` copies (Azure DevOps check-in
  workflow, old plan location) and replace `AGENTS.md` with the standard pointer to
  the shared guidelines `AGENTS.md`, the standard repository pointer. Update the slnx accordingly.
- [x] [Model: anthropic/claude-opus-5-5] Remove the `azure_devops_pat.txt` ignore entry. The generic Visual Studio
  `.gitignore` template entries that merely mention Azure are left; they are the standard template, not hooks.

## Validation Record

- `dotnet build JayCo413.DataManager.slnx -c Release`: succeeded, no compiler warnings. NuGet audit warnings
  NU1902 (`AngleSharp` 0.17.1) and NU1903 (`SQLitePCLRaw.lib.e_sqlite3` 2.1.11) are present on `origin/master`
  before this change; they are dependency upgrades outside this request and are reported to the author.
- `dotnet test JayCo413.DataManager.slnx -c Release`: 29 passed, 0 failed (includes the new
  `ProjectAgnosticTextTests`).
- The new test was proven to fail: a temporary file containing one blocked term made it fail with
  `Project-specific text found at: scan_probe.md:1`; the file was then removed.
- Repository text search for `azure`, `devops`, `ica.com`, `internal feed`: no hits outside the generic
  `.gitignore` template and this plan.

## Deviations

- Branch from `origin/master`: GitHub has only `master`. Creating `develop` on GitHub is an outward-facing step
  left for the author.

## Lessons Learned

- Removing a CI pipeline can silently remove a check that is not about CI at all (here, the project-agnostic text
  scan). Read a pipeline's steps before deleting it and move any real check into the test suite.

## Commits

_None yet._
