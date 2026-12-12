# Contributing to JayCo413.DataManager

Thanks for your interest in improving JayCo413.DataManager! Bug reports, ideas, documentation fixes and code are all welcome.
By participating you agree to follow the [Code of Conduct](CODE_OF_CONDUCT.md).

## Reporting bugs and requesting features

- Search the [existing issues](https://github.com/jayco413/jayco413_data_manager/issues) first.
- Use the issue templates; include the version, your OS and database provider/version and exact steps to reproduce.
- Security problems: **do not** open an issue; follow [SECURITY.md](SECURITY.md).

## Development setup

- Windows 10/11 x64 is what CI uses (the libraries themselves target `net10.0` and are not Windows-specific)
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (the exact feature band is pinned in `global.json`)
- Any editor; Visual Studio 2026, Rider and VS Code with C# Dev Kit all work.

```powershell
dotnet build JayCo413.DataManager.slnx -c Release
dotnet test JayCo413.DataManager.slnx -c Release
```

`./tools/Test-Portability.ps1` (also run by CI) fails if a tracked file contains a machine-specific path, host
or identifier; the repository must build and test on any machine after a plain clone.

The build treats warnings as errors; please keep it at zero warnings, including missing XML documentation
on public APIs.

### Optional live PostgreSQL tests

`PostgreSqlMigrationIntegrationTests` run against a real PostgreSQL database only when you configure one; otherwise
they report themselves skipped (as in CI). Set `DATAMANAGER_POSTGRESQL_TEST_HOST`, `..._DATABASE`, `..._USERNAME`
and `..._CREDENTIAL_TARGET` (or copy `postgresql-test.local.json.example` to the git-ignored `postgresql-test.local.json` at the
repository root and fill in `host`, `database`, `username`, `credentialTarget`), and store the password as a generic credential with that
target name in Windows Credential Manager. Use a disposable development database: the tests create and drop
their own schema.

### Package boundaries

See `Project Specific Guidelines/DATAMANAGER_PACKAGE_GUIDELINES.md`: `JayCo413.DataManager.Base` stays
provider-agnostic, each database provider is its own package, and repository text must not name the
applications that consume the packages (`ProjectAgnosticTextTests` enforces this).

## Branches and pull requests

- `master` holds released code; `develop` is the integration branch and the target for pull requests.
- Create a branch named `feature/<short-name>` (or `fix/<short-name>`) from `develop`.
- Keep pull requests focused on one change, add or update tests for behavior changes, and update
  `README.md` / `CHANGELOG.md` (under **Unreleased**) when user-visible behavior changes.
- CI must be green before a pull request is merged.
- Code style follows `.editorconfig`; match the surrounding code.

## Releases

Maintainers release by bumping `Version` in `Directory.Build.props`, merging `develop` into `master` through a
release pull request and pushing a matching `vX.Y.Z` tag on `master`. The release workflow tests, packs and
publishes all packages with the same version. Versions follow [Semantic Versioning](https://semver.org/).

## License

By contributing you agree that your contributions are licensed under the project's [MIT License](LICENSE).
