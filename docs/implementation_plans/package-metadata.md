# Package Metadata

## Objective And Request Summary

Complete the package metadata `DOTNET_PROJECT_METADATA_GUIDELINES.md` requires, the deferred review finding on PR
#3 (Code Review 005). The author, 2026-10-08, asked which company the packages carry: "Slade Digital, LLC", the
guideline default, replacing `JayCo413`.

## Branch And Workspace

- Branch: `feature/package-metadata` from `develop`. Worktree: a sibling worktree, `../DataManager-metadata`.

## Applicability Summary

- [x] Applicable - `AGENTS.md` (shared), `CHECKIN_GUIDELINES.md`, `IMPLEMENTATION_PLAN_GUIDELINES.md`.
- [x] Applicable - `DOTNET_PROJECT_METADATA_GUIDELINES.md`: the subject of the change.
- [x] Applicable - `Project Specific Guidelines/DATAMANAGER_PACKAGE_GUIDELINES.md`: versions centralized in
  `Directory.Build.props`; changed packages get a new version; package IDs and namespaces keep the
  `JayCo413.DataManager.*` prefix (only the company changes).
- [x] Not applicable - code, database, web, WPF, installer guidelines: metadata only.

## Decisions

- `Company` and `Authors`: `Slade Digital, LLC` (author's direction; `Authors` follows so the package's NuGet
  author matches).
- `Copyright`: `Copyright © Slade Digital, LLC 2026`, the current year.
- `Version` 2.1.0 → 2.1.1: packages change (metadata), and the package guideline forbids repacking changed
  contents under an existing version. No API or behavior change, so a patch.
- `AssemblyVersion` 2.1.0.0: binary compatibility identity, unchanged within 2.1.
- `FileVersion` 2.1.1.0.
- `InformationalVersion`: left to the .NET SDK, which sets it to `$(Version)+<commit>` when building from git
  (`IncludeSourceRevisionInInformationalVersion`). Setting `$(Version)+$(SourceRevisionId)` in
  `Directory.Build.props` would evaluate before the SDK's target fills `SourceRevisionId` and produce `2.1.1+`.
  Verified on the built assembly below.
- `Description` and `PackageLicenseExpression` (MIT) were already present and accurate in every packable project.

## Checklist

- [x] [Model: anthropic/claude-opus-5-5] Update `Directory.Build.props`.
- [x] [Model: anthropic/claude-opus-5-5] Build, test, pack; inspect the built assembly and nuspec metadata.

## Validation Record

- `dotnet build -c Release`: 0 warnings. `dotnet test -c Release`: 73 passed (live PostgreSQL tests included).
- `dotnet pack`: five packages at 2.1.1.
- Built `JayCo413.DataManager.Base.dll`: AssemblyVersion `2.1.0.0`, FileVersion `2.1.1.0`, ProductVersion
  `2.1.1+ff2d882a15db1765252ac7b76ffe9dce4f9e164a` (the SDK appended the commit), Company `Slade Digital, LLC`,
  LegalCopyright contains U+00A9.
- PostgreSql nuspec: version 2.1.1, authors `Slade Digital, LLC`, MIT, copyright `Copyright © Slade Digital, LLC 2026`.

## Deviations

None.

## Lessons Learned

- Do not set `InformationalVersion` to `$(Version)+$(SourceRevisionId)` in `Directory.Build.props`: the property is
  evaluated before the SDK fills `SourceRevisionId`. The SDK's default already produces `Version+commit`.

## Commits

_None yet._
