# Cimian Studio

**Cimian Studio is the Windows GUI for managing a Cimian software-deployment repository.** It browses
and edits the repository's package definitions, manifests and catalogs in a form-based editor instead
of a text editor, and drives the Cimian command-line tools — `makecatalogs`, `cimiimport`, `cimipkg` —
from inside the app. It is a WinUI 3 / .NET 10 desktop application, installed on the admin workstation
that owns the repository.

Its macOS counterpart is **MunkiAdmin**. If you have edited a Munki repo in MunkiAdmin, everything
here is familiar: the same `pkgsinfo` / `manifests` / `catalogs` / `pkgs` / `icons` layout, the same
`managed_installs` / `managed_uninstalls` / `managed_updates` / `optional_installs` /
`included_manifests` vocabulary, the same conditional items with a predicate editor, and the same rule
that catalogs are generated rather than authored. The differences — in both directions — are set out
on [Coming From MunkiAdmin](Coming-From-MunkiAdmin).

## Quick start

Install the MSI for your architecture from the repository's Releases page:

```powershell
msiexec /i CimianStudio-x64-<version>.msi /qn
```

Launch **Cimian Studio** from the Start Menu, click **Open Repository...**, and pick the repository
**root** — the folder containing `pkgsinfo` and `manifests`. The app remembers it and reopens it next
launch.

Then the shortest useful loop, publishing a package into another catalog:

1. **Packages** tab — find the package, tick the target catalog in the General card, **Save**.
2. **Catalogs** tab — **Rebuild**. This runs `makecatalogs` against the repository.
3. **Git** tab — review the diff, stage, commit, push.

Cimian Studio never commits for you, and never rebuilds catalogs for you. Both steps are explicit.

Full walkthrough: [Getting Started](Getting-Started).

## What it does

| Area | Summary |
| --- | --- |
| **Packages** | Browse every pkginfo under `pkgsinfo\`, grouped by category, developer, directory or capability. Edit identity, installer, behaviour flags, requirements, detection rules and the six script slots — with PowerShell syntax highlighting and a lightweight linter. |
| **Manifests** | Browse the manifest tree, edit every install list as autocompleting chips, and scope entries to conditional items with a predicate builder. |
| **Catalogs** | See what is in each catalog, diff two catalogs, and regenerate them with `makecatalogs`. |
| **Icons / Categories / Developers** | Read-only facet browsers, plus regeneration of `_icon_hashes.plist`. |
| **Import** | Drives `cimiimport.exe`: drop installers in, queue them, set the flags once for the batch, and watch it hash the payload, copy it into `pkgs\` and write the pkginfo. |
| **Build** | Drives `cimipkg.exe` to build a package from a project folder, edit its `build-info.yaml`, and run or re-sign it. |
| **Git** | Working-tree status, file and hunk staging, diffs, commit, push, pull, fetch, branches, stashes and history. |
| **Dashboard** | Repository statistics, health checks, orphan and largest-package reports, recent activity, and a full-text search across `pkgsinfo\` and `manifests\`. |

## Read these before you edit a repository in anger

- **A GUI save rewrites the whole file.** Comments are lost and keys are reordered into canonical
  form. Keys the app has no field for are kept, although the v0.0.2 release drops them.
- **Clicking away does not discard, and Revert is not "reload from disk."** See
  [Getting Started](Getting-Started#four-things-that-will-surprise-you-once).
- **A file whose YAML does not parse is silently dropped from the browser.** No error, no warning.

## Pages

| Page | Contents |
| --- | --- |
| [Installation](Installation) | Requirements, MSI / nupkg / zip, signing, verification, uninstall |
| [Getting Started](Getting-Started) | Open a repository, the layout, search, a first edit, tool paths, settings |
| [Repository Layout](Repository-Layout) | The directory tree, validation rules, `All.yaml`, catalog shape, payload path resolution |
| [Editing Manifests](Editing-Manifests) | The manifest browser and editor, chips, conditional items, the predicate editor, saving |
| [Editing Package Info](Editing-Package-Info) | The package browser and editor, every card, the script editor, saving, validation |
| [Catalogs And Promotion](Catalogs-And-Promotion) | The promotion loop, catalog ordering, rebuild, compare, icon hashes |
| [Pkgsinfo Field Reference](Pkgsinfo-Field-Reference) | Every pkginfo key, its type and meaning, how the file is written, keys the editor drops |
| [Import Build And Git](Import-Build-And-Git) | The three tool-driving tabs, in detail |
| [Coming From MunkiAdmin](Coming-From-MunkiAdmin) | Concept mapping, what differs, what is missing on each side |
| [Troubleshooting](Troubleshooting) | Symptom → cause → fix, with the literal message strings |
| [Development](Development) | Repo layout, build, test, CI, cutting a release |
| [FAQ](FAQ) | Short answers to the common questions |

## Related projects

- **Cimian** — the Windows software-deployment system this repository manages.
- **MunkiAdmin** — the macOS repository editor this app is modelled on.
- **Munki** — the macOS deployment system Cimian follows.
