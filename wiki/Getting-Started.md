# Getting Started

Connect to a repository, find your way around, and make a first edit that lands on disk.

Install first — see [Installation](Installation).

## 1. Open a repository

On first launch the app shows the welcome screen:

> **Welcome to CimianStudio**
> Open a Cimian deployment repository to manage its catalogs, manifests, and pkginfo files.

Click **Open Repository...** and pick the **repository root** — the folder that contains `pkgsinfo`
and `manifests`, not one of those folders. If there are no recent repositories, the folder picker
opens by itself.

### What counts as a path

The picker takes a filesystem path. That covers:

- a local directory,
- a mapped drive,
- a UNC path such as `\\fileserver\share\cimian-repo`.

There is **no HTTP repository client, no URL support and no credential prompt** anywhere in the app.
Authentication to a share is Windows' job — connect it as the user running Cimian Studio first. Long
paths are supported (the app is long-path aware).

For a repository that lives somewhere remote, the intended pattern is a **git clone plus the Git
tab**, not a remote repo connection.

### Opening never fails

Cimian Studio opens whatever folder you point it at. A folder missing `pkgsinfo` or `manifests` still
opens, still navigates to the dashboard, and still enables every tab — the browsers will simply be
empty. Use **Validate repository** on the dashboard to find out what is wrong:

| Result | InfoBar |
| --- | --- |
| Errors present | *Repository has errors* — `N error(s), M warning(s).` |
| Warnings only | *Repository is valid with warnings* — `M warning(s).` |
| Clean | *Repository looks good* — *All required directories are present.* |

The detail list prefixes each line with `Error:` or `Warning:`. `pkgsinfo` and `manifests` missing are
errors; `catalogs` and `pkgs` missing are warnings. Validation reports; it does not repair.

There is no "New repository" command in this revision — create the folder structure yourself, or let
`cimiimport` do it, then open it.

### Reopening

The last repository path and a list of recent ones (10 by default) are remembered. On the next launch
the app reopens the last repository automatically if the directory still exists, and lands on the
dashboard. The welcome screen's **Recent repositories** list is the manual route.

## 2. The layout

A compact navigation rail down the left:

| Tab | What it is |
| --- | --- |
| **Dashboard** | Repository statistics, health checks, recent activity, repo-wide search, and the validate button. |
| **Packages** | The pkginfo browser and editor. See [Editing Package Info](Editing-Package-Info). |
| **Manifests** | The manifest browser and editor. See [Editing Manifests](Editing-Manifests). |
| **Catalogs** | Catalog contents, compare, and rebuild. See [Catalogs And Promotion](Catalogs-And-Promotion). |
| **Build** | Drives `cimipkg.exe` to build packages from a project folder. See [Import Build And Git](Import-Build-And-Git). |
| **Import** | Drives `cimiimport.exe` to bring an installer into the repo. |
| **Git** | The working tree: status, diffs, staging, commit, push. The only tab with keyboard shortcuts. |
| **Settings** | Tool paths and hooks configuration. |

Three more views — **Icons**, **Categories** and **Developers** — have no rail entry. They are reached
by clicking the matching card on the dashboard.

Every tab except Build and Settings is disabled until a repository is open.

The title bar carries Back and Forward navigation, the repository name, a git chip showing the branch
and ahead/behind counts, and — only when something is unsaved — a **Save all (N)** button.

## 3. Search the repository

The **Search the repo** box on the dashboard is a full-text scan of file contents, and it is the only
search that looks inside the files rather than at fields.

- It indexes `pkgsinfo\` and `manifests\` recursively, `.yaml` and `.yml` only. Catalogs, `pkgs\` and
  `icons\` are **not** indexed.
- It is a plain case-insensitive substring match — no tokenizing, no field syntax, no regex, no
  ranking.
- One hit per file, first match only, capped at 50 results.
- Each result shows the file, whether it is a package or a manifest, the line number, and the matched
  line with one line of context either side. Clicking it opens the file in the right editor.

The index is live: file watchers on both directories re-index a changed file about a fifth of a
second after it settles, so an edit made outside the app shows up without a reload. While the initial
scan runs, an `indexing {n}/{total}…` pill sits next to the search box.

## 4. Make a first edit

The smallest useful change — publishing a package into another catalog:

1. **Packages** tab. Find the package (the search box matches name, display name, description,
   developer and category).
2. In the **General** card, tick the catalog you are promoting into. The checkboxes are ordered
   Development, Testing, Staging, Production, then anything else.
3. The header shows **Modified** and the **Save** button enables. Click **Save**. The status bar reads
   *Saved — Wrote {path}*.
4. **Catalogs** tab, click **Rebuild**, confirm. This runs `makecatalogs.exe` against the repository
   and regenerates every catalog file. Status: *Rebuilt {n} catalog(s).*
5. **Git** tab. Review the diff, stage, commit, push.

Step 5 is not optional if your repo is under git — Cimian Studio never commits for you.

### Four things that will surprise you once

- **Clicking away does not discard.** Selecting a different package or manifest while dirty flushes
  your edits onto the in-memory object and keeps it dirty. Nothing is lost — and nothing is on disk
  until you save.
- **Revert is not "reload from disk".** It repopulates from the in-memory model, which may already
  hold flushed edits. To go back to the committed state, discard the file in the Git tab.
- **Rebuild reads files, not editors.** Save (or Save all) before rebuilding catalogs; the
  confirmation dialog says so.
- **A GUI save rewrites the whole file.** Comments are lost and keys are reordered into canonical
  form. The v0.0.2 release also drops keys the app has no field for.

## 5. Point the app at your CLI tools

The Catalogs, Import and Build tabs shell out to Cimian's command-line tools. Auto-discovery covers
the normal install:

| Tool | Lookup |
| --- | --- |
| `makecatalogs.exe` | `%ProgramFiles%\Cimian\makecatalogs.exe`, else `PATH` |
| `cimiimport.exe` | settings override, else `%ProgramFiles%\Cimian\`, else `PATH` |
| `cimipkg.exe` | settings override, else the standard install location, else `PATH` |

If a tool lives somewhere else, set the path in **Settings**. The Build and Import sections show a
detection line — `Detected cimipkg v<version> at <path>` — so you can confirm the app found the one
you meant.

Settings also has a **Git Hooks** section for a hooks-directory override, and an **About** section
with the app version, the settings file path, and an **Open settings file** button.

## Where settings live

```text
%LOCALAPPDATA%\Cimian Studio\settings.json
```

Indented JSON: the last repository path, the recent list and its cap, and a `Sections` map of
per-feature blobs keyed by section id (`hooks`, `build`, `import`). A corrupt file falls back to
defaults rather than failing startup. On first launch the app copies a settings file from an earlier
`CimianAdmin` install if one exists.

Nothing is stored inside the repository, and there is no cache or database to clear.

## Next

- [Repository Layout](Repository-Layout) — what the app expects on disk
- [Editing Package Info](Editing-Package-Info)
- [Editing Manifests](Editing-Manifests)
- [Coming From MunkiAdmin](Coming-From-MunkiAdmin)
