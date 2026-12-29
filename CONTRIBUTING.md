# Contributing to `PoliPage` (sdk-csharp)

Thanks for your interest. A few short rules:

## Working method

We use **TDD**: write a failing test first, then the minimum code to
pass. Each public method has a corresponding test in
`tests/PoliPage.Tests/`.

## Commit messages

[Conventional Commits](https://www.conventionalcommits.org/):
`feat:`, `fix:`, `docs:`, `refactor:`, `test:`, `chore:`.

## Local development

```bash
dotnet restore
dotnet format --verify-no-changes
dotnet build --configuration Release --no-restore
POLI_CONTRACT=/path/to/contract.json \
  dotnet test --configuration Release --no-build --logger "trx;LogFileName=test-results.trx"
```

`POLI_CONTRACT` is explained under [API contract tests](#api-contract-tests).

`dotnet format` runs the .NET formatter and the analyzers configured in
`.editorconfig` and `Directory.Build.props`. CI fails on any formatting
or analyzer violation.

## API contract tests

`tests/PoliPage.Tests/Contract` runs the SDK cases of the Poli Page API
contract ([poli-page/api-contract](https://github.com/poli-page/api-contract))
against a local mock server. CI runs them on every leg against the pinned
version (`api-contract.pin`); the auto loop opens an issue for each new
minor. Locally, download the pinned `contract.json`
and point `POLI_CONTRACT` at it; without it the suite fails:

```bash
read -r sha _ < api-contract.pin
curl -fsSL -o /tmp/contract.json \
  "https://raw.githubusercontent.com/poli-page/api-contract/$sha/contract.json"
POLI_CONTRACT=/tmp/contract.json dotnet test --filter "Category!=Integration"
```

Every case must pass: the last contract test fails when one did not run or
did not pass. Cancellation cases count only while the contract lists `csharp`
in `policy.cancellationSdks`, and the `localProjectCheck` case is not run,
since this SDK leaves the check of an empty `project` to the API. Because
that last test counts the cases run before it, it fails when run alone.

`CensusTests` runs the contract's census, which compares the public methods of
`client.Render`, `client.Documents` and `client.Auth`, their parameters and
whether each is required, the properties of `ThumbnailOptions` and the error
codes with `contract.json`, both ways. `surface.map`, at the repository root,
lists the files it reads. A public member of `PoliPageClient` that is neither a
namespace nor in the contract fails it, unless `clientMembers` of `surface.map`
says why it is there (`RenderToFileAsync`, `Dispose`). The test
downloads `census.py` from the pinned commit and installs its requirements in a
temporary virtual environment: it needs Python 3.9 or later (`python3`,
`python` on Windows) and the network.

`DocsCoverageTests` generates the reference pages of the docs site in a
temporary copy of the repository and runs the contract's `check-consumer.py
docs` on it: every method has a page and an example and is named in
`README.md`, every API code is on the errors page, and `CHANGELOG.md` has an
`Unreleased` entry once the pin has moved since the last release. It needs
Node 20 or later (`npx` fetches the `tsx` of `docs/package-lock.json`), git,
Python and the network; from a shallow clone it also fetches the history from
`origin`.

The reference pages are not committed: `scripts/extract-api` writes them from
the contract, `surface.map` and the XML docs of the source (`npm run build` in
`docs/`; `POLI_CONTRACT` names a local contract, and without it the pinned one
is downloaded). It fails on a method, parameter or code of the contract that it
cannot find in the source, and on a public `Task` method of the files it reads,
`PoliPageClient.cs` included, that gets no page.

## Integration tests

Integration tests live in `tests/PoliPage.IntegrationTests` and hit the
real API. Every test carries the `Category=Integration` trait and is
skipped when `POLI_PAGE_API_KEY` is unset or empty, or is not a `sandbox`
key: they never render into a counted environment. Use a `sandbox` key
(`pp_sandbox_…`) of an organization whose `getting-started` project is
untouched; `POLI_PAGE_BASE_URL` (optional) overrides the API host.

```bash
export POLI_PAGE_API_KEY=pp_sandbox_x   # replace with your full key
dotnet test tests/PoliPage.IntegrationTests --filter "Category=Integration"
```

CI (`ci.yml`, `release.yml`) excludes them with
`--filter "Category!=Integration"`. The `Integration` workflow runs them
nightly and on `workflow_dispatch` with the `POLI_PAGE_API_KEY` (and
optional `POLI_PAGE_BASE_URL`) repo secrets, logs a skip when the key
secret is not set, and fails when it is set but is not a full `pp_sandbox_`
key.

## Releasing

Which version to release (the SDK shares its major.minor with the Poli Page
API) is in [RELEASING.md](RELEASING.md#versions).

Nothing publishes without a maintainer's approval. Pushing a `vX.Y.Z`
tag runs `.github/workflows/release.yml`: its `build` job checks that the
tag matches `<Version>`, that the pinned API contract has the tag's
major.minor and that only a breaking bump breaks the public API
([RELEASING.md](RELEASING.md#public-api)), runs format, build, unit tests and pack; its
`publish` job then waits for approval on the `nuget-release`
environment, and only on approval pushes to nuget.org (Trusted
Publishing / OIDC) and creates the GitHub Release from the version's
`CHANGELOG.md` section.

1. Check that `<Version>` in `Directory.Build.props` is the version to release.
   For a stable release, also set it in the install snippet of `README.md` and
   `docs/src/content/docs/getting-started/install.mdx`: until then they name the
   last published version, not `<Version>`.
2. Move `[Unreleased]` to `[X.Y.Z] - YYYY-MM-DD` in `CHANGELOG.md`.
3. If the release breaks the public surface (a minor bump while on 0.x,
   a major bump from 1.0 on), add a section to `MIGRATION.md`, or rename
   its `Unreleased` section to `From X to Y`, and summarise it in
   `docs/src/content/docs/support/migration.mdx`.
4. Merge the release commit to `main`.
5. Run the pre-flight verification locally:
   ```bash
   scripts/check-contract-version.sh X.Y.Z
   dotnet format --verify-no-changes
   dotnet build --configuration Release --no-restore -warnaserror
   POLI_CONTRACT=/path/to/contract.json \
     dotnet test --configuration Release --no-build --filter "Category!=Integration"
   dotnet pack  --configuration Release --no-build --output ./nupkg
   ```
6. Inspect the `.nupkg` contents (`unzip -l ./nupkg/PoliPage.X.Y.Z.nupkg`).
7. Tag the release commit on `main` and push the tag:
   `git tag vX.Y.Z && git push origin vX.Y.Z`.
8. Approve the `publish` job in the Actions run (environment
   `nuget-release`). It pushes to nuget.org and creates the GitHub Release.
9. Bump `<Version>` to the next release's through a pull request.

### Stable vs. prerelease channels

NuGet treats any semver with a prerelease suffix
(`-rc.1`, `-beta.2`, `-alpha.0`) as a prerelease. `dotnet add package`
without `--prerelease` ignores them; users opt in explicitly.

#### Cutting a prerelease

1. Bump `<Version>` to e.g. `2.0.0-rc.1`.
2. Move `[Unreleased]` → `[2.0.0-rc.1] - YYYY-MM-DD` in `CHANGELOG.md`.
3. Commit `chore(release): v2.0.0-rc.1`.
4. Tag and approve as above. NuGet routes the prerelease
   automatically, and the GitHub Release is marked as a prerelease.

Users opt in:

```bash
dotnet add package PoliPage --prerelease
dotnet add package PoliPage --version 2.0.0-rc.1
```

#### Promoting a prerelease to stable

When the prerelease is ready, cut a stable release at the same semver
minus the suffix:

1. Bump `<Version>` to `2.0.0` (drop the suffix).
2. Move the prerelease entries in `CHANGELOG.md` under
   `[2.0.0] - YYYY-MM-DD`.
3. Commit, tag, and approve the publish as above.

Stable and prerelease versions must never share a build identifier —
once a prerelease is promoted, the next prerelease starts a new
pre-suffix sequence (e.g. `2.1.0-beta.0`).
