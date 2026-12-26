# Development

How the repository is laid out, how to build and test it, and how a release is cut.

## Prerequisites

| Item | Notes |
| --- | --- |
| Windows 10 1809+ | x64 or ARM64. |
| .NET 10 SDK | Pinned in `global.json` with `rollForward: latestMajor` and `allowPrerelease: true`. |
| Visual Studio 2022 17.12+ or VS Code with the C# Dev Kit | Either works; the solution is a plain `dotnet build`. |
| PowerShell 7 | `build.ps1` declares `#Requires -Version 7.0`. |
| `cimipkg.exe` | Only needed for `build.ps1 -Release`, which produces the MSI. |
| A code-signing certificate | Only needed if you sign locally; see below. |

## Repository layout

```text
CimianStudio.sln
build.ps1                     local build / sign / package / release driver
build-info.yaml               cimipkg package definition for the app itself
global.json                   SDK pin
Directory.Build.props         shared MSBuild properties for every project
Directory.Packages.props      central package version management
.env.example                  cimipkg identity placeholders
scripts/                      MSI custom-action scripts (preinstall/postinstall/uninstall)
samples/SampleRepository/     a minimal Cimian repo used for manual testing
docs/                         design plans (some are historical — read dates before trusting them)
src/
  CimianStudio/               WinUI 3 host: App, MainWindow, Views, ViewModels
  CimianStudio.Core/          domain models + service interfaces, no infrastructure
  CimianStudio.Infrastructure/ filesystem, YAML, git, process-runner implementations
  CimianStudio.Shared/        constants and settings types
tests/
  CimianStudio.Core.Tests/
  CimianStudio.Infrastructure.Tests/
```

### Architecture in one paragraph

Clean-architecture layering with WinUI 3 on top. `Core` holds the domain models
(`Models/{Packages,Manifests,Catalogs,Predicates,Repository,Git,Search,Icons,Builds,Imports}`) and the
service interfaces (`I*Service`, `ISessionState`) and depends on nothing. `Infrastructure` implements
them against the filesystem, Git (`git.exe` and LibGit2Sharp), and the Cimian CLIs. `CimianStudio` is the shell: the DI graph
is built in `App.xaml.cs` using `Microsoft.Extensions.Hosting`, services register as singletons;
most pages are transient, and view-models are a mix. MVVM uses `CommunityToolkit.Mvvm` source generators
(`[ObservableProperty]`, `[RelayCommand]`).

`GitPage`, `ImportPage`, `BuildPage` and `SettingsPage` are singletons so state and cross-tab handoffs
(Packages drop → Import, Import → Git) survive navigation.

`App.PendingPackageSelection` / `App.PendingManifestSelection` are one-shot statics consumed by the
next-loaded page. They are for navigation handoff only; do not turn them into long-lived state.

### YAML is the contract, not a shared assembly

`src/CimianStudio.Infrastructure/Yaml/CimianYaml.cs` is a port of the upstream `YamlUtils` from the
Cimian repository. It is deliberately a copy rather than a `ProjectReference`, so this repo clones and
builds standalone; the Build and Import tabs shell out to `cimipkg.exe` / `cimiimport.exe` at runtime
rather than type-coupling to their source.

**Drift contract:** the on-disk pkginfo/manifest/catalog format is authoritative. If upstream changes
key order, quoting, literal-block handling or `_metadata` placement, update `CimianYaml.cs` to match.
The canary tests in `CimianStudio.Infrastructure.Tests` guard round-tripping against the sample-repo
fixtures — if you change serialization, expect them to fail, and check the diff before "fixing" them.

Do not add a second YAML serializer anywhere in the app.

## Build and run

The supported entry point is `build.ps1`, because Defender's ASR rule
`01443614-cd74-433a-b99e-2ecdc07bfc25` blocks freshly built unsigned executables from starting. The
script signs by default, which satisfies the trusted-list criterion.

Debug x64 build, signed:

```powershell
.\build.ps1
```

Build, sign and launch:

```powershell
.\build.ps1 -Run
```

Clean Release ARM64 build:

```powershell
.\build.ps1 -Configuration Release -Architecture arm64 -Clean
```

Skip signing (only useful when the binary will run on a different machine, or you have added a
Defender exclusion yourself):

```powershell
.\build.ps1 -NoSign
```

Certificate selection is by subject. There is no default that will match your environment — set it:

```powershell
$env:CIMIAN_CERT_SUBJECT = 'Your Org'
.\build.ps1
```

`-Thumbprint` overrides subject lookup entirely. The script prefers `CurrentUser\My` and falls back to
`LocalMachine\My`, and it tries three RFC3161 timestamp authorities in order. If ASR denies modifying
the fresh binary, it falls back to a single elevated `signtool` invocation that signs every file at
once — one UAC prompt per build, not one per file.

### Plain `dotnet` iteration

Faster when you do not need a signed binary or packaging:

```powershell
dotnet restore CimianStudio.sln
dotnet build CimianStudio.sln -c Release
```

## Tests

```powershell
dotnet test CimianStudio.sln -c Release
```

A single project:

```powershell
dotnet test tests/CimianStudio.Core.Tests/CimianStudio.Core.Tests.csproj
```

The idempotency canary, which round-trips real deployment-shaped files:

```powershell
dotnet test --filter "FullyQualifiedName~Canary"
```

The suites are xUnit with FluentAssertions and Moq. The Infrastructure tests cover the YAML emitter,
package and manifest round-tripping, metadata round-tripping, the git service, the icon service, the
search service and the settings service.

## Coding conventions

- `TreatWarningsAsErrors=true` and `AnalysisLevel=latest-all` are set for every project in
  `Directory.Build.props`. The suppressed rules are listed there **with a reason each**. Do not add a
  `NoWarn` entry without one.
- File-scoped namespaces, nullable reference types on, `LangVersion=preview`.
- Models that round-trip through YAML use `List<T>` and public setters by design — that is why
  `CA1002`/`CA2227` are silenced.
- Package versions are centrally managed in `Directory.Packages.props`. Add the version there, not in
  the csproj.
- Builds are deterministic and `PathMap` rewrites absolute source paths in PDBs, so shipped symbols do
  not leak the build machine's profile path.

## Continuous integration

`.github/workflows/ci.yml` runs on pull requests and pushes to `main`, on `windows-latest`, with a
45-minute timeout:

1. `actions/setup-dotnet` with `dotnet-version: 10.0.x` and `dotnet-quality: preview`
2. NuGet cache keyed on the csproj and `Directory.*.props` hashes
3. `dotnet restore CimianStudio.sln`
4. `dotnet build CimianStudio.sln -c Release --no-restore`
5. `dotnet test CimianStudio.sln -c Release --no-restore` with a TRX logger
6. Test results uploaded as an artifact

There is no sibling-repository checkout step — the app is self-contained by design.

## Cutting a release

`.github/workflows/release.yml` triggers on a pushed tag matching `v*`.

```powershell
git tag v0.3.0
git push origin v0.3.0
```

The workflow then:

1. **Derives a datestamp version.** The tag stays semantic for readability, but the shipped binaries
   carry a fresh `yyyy.MM.dd.HHmm` stamp so every build is uniquely identifiable downstream. The
   workflow sets `TZ` so the stamp is generated in a fixed timezone.
2. **Publishes per architecture** — `dotnet publish` for `win-x64` and `win-arm64` with
   `-p:WindowsAppSDKSelfContained=true -p:SelfContained=true` into `publish/<arch>`.
3. **Downloads `cimipkg`** from the `windowsadmins/cimian-pkg` releases (zip first, bare exe as
   fallback) and fails the job if neither lands.
4. **Builds MSI and nupkg per architecture.** It stages `payload/` from the publish output and
   `scripts/*.ps1` into `scripts/`, expands the `build-info.yaml` placeholders (`${TIMESTAMP}`,
   `${ARCH}`, `${PACKAGE_ID_PREFIX}`, `${PACKAGE_DEVELOPER}`), and **strips any
   `signing_certificate:` line** so `cimipkg` does not attempt to sign on the runner. Then it runs
   `cimipkg` twice — once for the MSI, once with `--nupkg`.
5. **Zips the raw publish output** per architecture.
6. **Creates the GitHub release**, with body = a build-info block (SDK version, runner OS, link to the
   run) + GitHub's auto-generated notes + the signing instructions reproduced on
   [Installation](Installation). Every file in `release/` is attached.

Artifacts uploaded by CI are **unsigned**. To publish signed media, build locally and clobber the CI
uploads:

```powershell
.\build.ps1 -Release -Upload v0.3.0
```

`-Release` runs the full local pipeline — publish per architecture, sign the app's own binaries, run
`cimipkg` for MSI + nupkg, sign the MSI — into `./release/`. `-Upload` then pushes those artifacts to
the named tag with `gh release upload --clobber`, which requires the `gh` CLI and `contents: write`.

To build and immediately install on the current host for a test loop (triggers UAC — never point this
at a production machine):

```powershell
.\build.ps1 -Release -Architecture x64 -Install
```

### `cimipkg` resolution and the supply-chain pin

`build.ps1` finds `cimipkg.exe` by searching a sibling release directory, then `PATH`, then a pinned
GitHub download. Two guards are deliberate:

- It **refuses to run a `cimipkg.exe` whose Authenticode subject does not match the expected subject**
  (`$env:CIMIPKG_EXPECTED_SUBJECT`). It must be set for a local `-Release`, because the default is a
  placeholder that rejects every `cimipkg.exe`.
- The GitHub download path requires `$env:CIMIPKG_VERSION` to name a release tag. There is no
  "latest" fallback, on purpose.

### What signing does and does not touch

The release pipeline signs the binaries Cimian Studio itself ships and **leaves the `Microsoft.*` and
Windows App SDK runtime DLLs alone** — re-signing those invalidates Microsoft's signatures.

## Contributing

`CONTRIBUTING.md` in the repository has the process. In short: fork, branch, keep the build
warning-free, keep the tests green, write a PR description that explains the change, and link the
issue. One feature per PR.

## Related pages

- [Installation](Installation)
- [Troubleshooting](Troubleshooting)
