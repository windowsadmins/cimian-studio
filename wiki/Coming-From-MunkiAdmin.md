# Coming From MunkiAdmin

Cimian Studio is to a Cimian repository what MunkiAdmin is to a Munki repository: a GUI that browses
and edits pkginfo, manifests and catalogs so you do not have to hand-edit the files. The concepts
transfer almost unchanged. The differences are in the file format (YAML, not plists), the workflow
around saving (explicit, git-aware), and a handful of features that exist on one side and not the
other.

This page is written for someone who already knows MunkiAdmin. Read it before assuming a habit
carries over.

## Concept mapping

| Munki / MunkiAdmin | Cimian / Cimian Studio |
| --- | --- |
| Munki repo (`pkgsinfo`, `manifests`, `catalogs`, `pkgs`, `icons`) | Same directory names, same roles |
| pkginfo plist | pkginfo YAML under `pkgsinfo\` |
| Manifest plist | Manifest YAML under `manifests\` |
| `makecatalogs` | `makecatalogs.exe`, invoked from the Catalogs tab |
| `munkiimport` | `cimiimport.exe`, driven by the Import tab |
| `pkgbuild` / `munkipkg` | `cimipkg.exe`, driven by the Build tab |
| Managed Software Center | Managed Software Center (the Cimian client GUI) |
| `managed_installs` / `managed_uninstalls` / `managed_updates` / `optional_installs` / `included_manifests` | Identical key names |
| `default_installs` | `default_installs`, top level only |
| `conditional_items` with an NSPredicate `condition` | `conditional_items` with a predicate-style `condition` string |
| `installs` array | `installs` array — but with Windows detection types |
| `receipts` array | No equivalent. Windows detection is `installs` entries of type `msi` / `msix` / `registry` / `file`. |
| `blocking_applications` (app names) | `blocking_applications` (process names, `firefox.exe`) |
| `RestartAction`, `installer_choices_xml`, `installer_environment` | Not modelled by the editor. `restart_action` is a real Cimian key; the GUI has no control for it but keeps it on save (the v0.0.2 release drops it). |
| Icon hashes in `_icon_hashes.plist` | Same file, same shape, regenerated from the Icons view |

## Things that work the way you expect

- **Two-pane browse-and-edit** for packages and manifests, with grouping and sorting.
- **Faceted views** for Categories, Developers and Icons.
- **Manifests as chips**, added by autocomplete, removed with an ×, reorderable by drag.
- **Conditional items with a predicate builder**, including an All / Any / None compound and a raw
  text tab for expressions the builder cannot represent — very close to MunkiAdmin's predicate editor
  with its "custom" escape hatch.
- **Catalogs are generated.** As in MunkiAdmin, you edit a package's catalog membership and then run
  the catalog builder; you never edit a catalog file.
- **A repository-wide search** across pkginfo and manifest file contents.

## Things that work differently

### Saving is explicit, and dirty state is app-wide

MunkiAdmin's Core Data model with undo lets you treat the whole session as one editable graph. Cimian
Studio tracks dirty objects by reference in a session store, shows a **Modified** badge, and gives you
per-item **Save** / **Revert** plus a title-bar **Save all (N)**.

Two consequences worth internalising:

- Clicking another package or manifest while dirty **does not prompt and does not discard** — the
  edits flush onto the in-memory object and stay dirty until you save or revert.
- **Revert restores the in-memory model, not the file on disk.** If edits were already flushed by a
  switch-away, Revert will not undo them. To get back to the committed state, use the Git tab's
  discard.

There is **no undo stack** and no Cmd/Ctrl+Z.

### Git is a first-class tab, not a preference

MunkiAdmin can auto-commit repository changes to git as a preference. Cimian Studio never commits for
you. Instead it ships a full Git tab — status, per-file and per-hunk staging, diff, commit, push,
pull, fetch, branches, stashes and history — and package/manifest headers show a **Modified on disk**
badge driven by the working-tree diff.

The publishing loop is: edit → save → rebuild catalogs → review the diff → commit → push.

### Saving normalises the file

A GUI save reserializes the whole file. That means:

- **YAML comments are lost.**
- Keys are rewritten in canonical order for pkginfo (`name`, `display_name`, `version`, then
  alphabetical, then `_metadata` last).
- Empty strings and empty collections disappear rather than being written empty.

If your repo relies on comments in pkginfo files, keep those files out of the GUI.

### The repository is a filesystem path, always

MunkiAdmin has a repository plugin architecture, so a repo can be fronted by something other than a
mounted filesystem. Cimian Studio has **no plugin surface**: you open a local path, a mapped drive, or
a UNC share, and Windows handles authentication. There is no HTTP repository client and no credential
store in the app.

The intended pattern for a remote repo is a git clone plus the built-in Git tab.

## Features MunkiAdmin has that Cimian Studio does not

Listed as gaps, not as things to look for in the UI.

| Gap | Notes |
| --- | --- |
| **Repository plugins** | No plugin API. Filesystem and UNC paths only. |
| **Undo / redo** | No undo stack anywhere in the app. |
| **Bulk edit of multiple pkginfos** | Every list in the app is single-selection. There is no "select ten packages and set the category". |
| **Bulk catalog assignment / promote** | Catalog membership is edited one package at a time in the package editor. |
| **Create / duplicate / rename a manifest** | Not implemented. Copy a file into `manifests\` and it appears; delete exists inside the editor. |
| **Create a new pkginfo from scratch** | New pkginfo files come from the Import tab (`cimiimport`), not from a "New package" command. |
| **Rename a category or developer across the repo** | The Categories and Developers views are read-only browsers. |
| **Icon management** | The Icons view previews and rebuilds hashes. It cannot add, rename, delete or assign an icon; association is the pkginfo's `icon_name`. |
| **Saved / smart searches in the sidebar** | The Find dialogs build session-only criteria. Nothing is persisted. |
| **Receipts editing** | No receipts concept on Windows. |
| **`installer_choices_xml`, `installer_environment`** | macOS-specific; not modelled. |
| **`.mobileconfig` / profile editing** | macOS-only concern; explicitly out of scope. |
| **A repository cleanup / keep-N-versions tool** | Not implemented in the GUI. |
| **A dependency graph view** | Not implemented; `requires` and `update_for` are edited as chip lists. |
| **Auto-commit to git on save** | Deliberately absent — the Git tab is manual. |
| **Automatic `makecatalogs` after an edit** | Rebuild is an explicit action. |

## Features Cimian Studio has that MunkiAdmin does not

| Feature | Notes |
| --- | --- |
| **Git tab** | Full working-tree UI: staging by file and by hunk, diffs, commit with identity management, push/pull/fetch, branches, stashes, history with a commit graph, tags, cherry-pick, revert, merge, rebase, reset, amend, hooks management. |
| **Build tab** | Drives `cimipkg.exe` — discover package projects, edit `build-info.yaml`, edit the preinstall/postinstall/uninstall scripts, run a build with streamed output, scaffold a new project, re-sign an existing package. |
| **Import tab** | A front end for `cimiimport.exe`: drag installers in, queue them, set the flags once for the batch, and watch the run. |
| **PowerShell script editor** | Syntax highlighting, a line-number gutter, a full-screen editor and a lightweight linter for the six script slots. |
| **Package Inspector integration** | Opens `.msi` / `.pkg` / `.nupkg` payloads in an external inspector, with an in-app install prompt if it is missing. |

## A first session, translated

If your muscle memory is MunkiAdmin, the equivalent sequence is:

1. Open the repository folder (the app remembers recent ones).
2. Packages tab — find the package, tick the catalog you are promoting into, **Save**.
3. Catalogs tab — **Rebuild**. This is your "Make catalogs".
4. Git tab — review the diff, stage, commit, push. This is the step MunkiAdmin could do for you
   silently and Cimian Studio makes you look at.

## Related pages

- [Getting Started](Getting-Started)
- [Editing Package Info](Editing-Package-Info)
- [Editing Manifests](Editing-Manifests)
- [Catalogs And Promotion](Catalogs-And-Promotion)
- [FAQ](FAQ)
