# Editing Package Info

The Packages tab is the pkginfo editor — the equivalent of MunkiAdmin's Packages view. It browses
every YAML file under `pkgsinfo\` and edits one at a time in a form instead of a text editor.

For the meaning and type of each key, see [Pkgsinfo Field Reference](Pkgsinfo-Field-Reference).

## The browser

The left pane is a fixed-width column: a search box, a Find button, group-by and sort-by pickers, a
count line, and a single-selection tree. The right pane is the editor.

### Search

The search box filters as you type. It matches, case-insensitively, on five fields only:

`name`, `display_name`, `description`, `developer`, `category`.

Version, catalogs, file path and script bodies are **not** searched here. Use the **Search the repo**
box on the Dashboard for a full-text scan — see [Getting Started](Getting-Started).

A non-empty search expands every group so matches are visible.

### Find — criteria search

The funnel button opens **Find packages**, a rule builder. The header reads `All`/`Any` **of the
following are true**; each rule is attribute · operator · value with a Remove button, and
**+ Add rule** appends one. Buttons are **Apply**, **Clear**, **Cancel**. When rules are active the
button reads `Find (N)`.

| Attributes | Operators |
| --- | --- |
| Name, Display name, Version, Category, Developer, Description, Catalog, Installer type, Requires, Blocking app, Architecture | contains, does not contain, equals, starts with, ends with, is empty, is not empty |

The value box disables for `is empty` / `is not empty`. A rule whose operator needs a value but has
none is dropped on Apply rather than matching everything. List attributes (Catalog, Requires,
Blocking app, Architecture) evaluate as "any element matches"; `is empty` means the list has no
entries.

The criteria search and the text search combine with AND. Nothing is persisted — the rules live for
the session only.

### Group by

| Option | Behaviour |
| --- | --- |
| `By category` (default) | One bucket per `category`, alphabetical; packages with none land in `(Uncategorized)`, pinned last. |
| `By developer` | Same shape on `developer`; the orphan bucket is `(Unknown developer)`. |
| `By directory` | Buckets follow the folder structure under `pkgsinfo\`; top-level files land in `(Top level)`. |
| `By type` | Smart buckets, multi-membership — a package can appear in several. Empty buckets are hidden and each label carries a count. |
| `All packages` | One flat expanded root. |

The `By type` buckets are: **Has installer**, **Has uninstaller**, **Has install_check**,
**Has uninstall_check**, **Has pre/post-install script**, **Has blocking applications**,
**Unattended**.

### Sort by

`Sort: Name` (default, on the effective display name), `Sort: Recently modified`,
`Sort: Recently created`.

Both timestamp sorts read **filesystem** times of the working copy. A fresh clone, a copy, or a
branch checkout resets them, so they tell you what you touched recently on this machine — not what
changed in the repository's history. Use the Git tab for that.

### Context menu

The tree has exactly one command: **Open in new window**. It opens a second editor window bound to the
*same* package object, so dirty state and Save are shared between the two windows.

### Drag and drop

Dropping installer files anywhere on the Packages page shows the caption **Start import wizard** and
hands the files to the Import tab. Tree rows themselves are not draggable, and there is no
multi-select — **the Packages page has no bulk operations at all**.

## The editor

One scrolling column of cards, not tabs. The header shows the display name, version, repo-relative
file path, and a created/modified line. On the right of the header:

| Control | Meaning |
| --- | --- |
| **Modified on disk** | Caution label. Tooltip: *This file differs from HEAD in the git working tree.* Informational — it does not gate saving. |
| **Modified** | The dirty indicator for unsaved editor changes. |
| Trash icon | *Delete this pkginfo file.* |
| **Revert** | Repopulate from the in-memory model. |
| **Save** | Write to disk. |

Empty state: *Select a package to view or edit its details.*

### General

| Control | Key |
| --- | --- |
| Name | `name` |
| Version | `version` |
| Display name | `display_name` |
| Icon name | `icon_name` |
| Developer | `developer` |
| Category | `category` |
| Description (multi-line) | `description` |
| Catalogs (checkbox row) | `catalogs` |

The catalog checkboxes are the union of the repository's catalog names and any catalog already on the
package, minus the generated `All`, ordered **Development, Testing, Staging, Production** and then
anything else alphabetically.

Developer and Category are free text here. The Developers and Categories views are read-only
browsers; renaming a developer or category across the repo is not an operation the app offers.

### Installer

Maps to the `installer:` block. Fields: **Type** (an editable combo offering `msi`, `msix`, `exe`,
`ps1`, `nupkg`, `bat`, `cmd`, and accepting free text), **Location**, **Size (bytes)**,
**Hash (sha256)**, **Arguments (one per line)**, **Switches (one per line)**,
**Flags (one per line)**, **Subcommand**, **Temp dir**.

The visible field set follows the type: `msi`/`msix`/`nupkg` hide arguments, switches, flags,
subcommand and temp dir; `ps1`/`bat`/`cmd` show arguments and subcommand only; `exe` and unknown types
show everything.

`product_code`, `upgrade_code` and `identity_name` are deliberately **not** on this card — Cimian
convention puts those on `installs[]` entries. Existing values are preserved untouched.

Next to Location is a **Package Inspector** button, visible when the location ends in `.pkg`,
`.nupkg` or `.msi` and enabled when the file resolves. See [Troubleshooting](Troubleshooting) for
its failure messages.

### Behavior

Checkboxes: **Unattended install**, **Unattended uninstall**, **Uninstallable**, **On demand**.

Then **Install window** with **Start (HH:MM)**, **End (HH:MM)** and **Weekdays (e.g. Mon, Tue)**.
Blank all three and the `install_window:` block is dropped on save.

`Uninstallable` writes `true` when checked. When unchecked it writes `false`, unless the file never had
the key, in which case the key stays absent (the v0.0.2 release omits it when unchecked, which leaves
the item removable). `On demand` is omitted when false.

### Requirements

- **Min OS version**, **Max OS version**, **Min Cimian version** — free text.
- **Supported architectures** — `x64` and `arm64` checkboxes.
- Chip lists, each an autocomplete box over removable, drag-reorderable chips:

| List | Key | Suggestions |
| --- | --- | --- |
| Blocking applications | `blocking_applications` | none — type an `.exe` name and press Enter |
| Requires | `requires` | every package `name` in the repo |
| Update for | `update_for` | every package `name` in the repo |
| Managed profiles | `managed_profiles` | none |
| Managed apps | `managed_apps` | package names, but free text is accepted |

The suggestion dropdown is capped at 50 entries. Duplicate chips are silently refused
(case-insensitive). **Suggestions are not validation** — a typed name that matches no package is
accepted and saved.

### Detection (installs)

`installs:` rules, one bordered row each. **Add install rule** appends a row with type `file`; each row
has a **Remove** button and an editable type combo offering `file`, `msi`, `msix`, `registry`, `exe`,
`ps1`. Empty state: *No detection rules.*

The fields rebuild per type, labelled with the raw YAML key:

| Type | Fields |
| --- | --- |
| `msi` | `product_code`, `upgrade_code`, `version` |
| `msix` | `identity_name`, `version` |
| `registry` | `path`, `version` |
| `file` and anything else | `path`, `version`, `md5checksum` |

**Switching a row's type loses the values that type does not display.** Change `msi` to `file` and the
GUIDs are gone. If a rule is complex, edit it in YAML.

### Uninstaller

**Uninstaller path** is editable (`uninstaller_path`). Below it, the `uninstaller:` operation list is
**read-only**, labelled *Uninstall operations (read-only — edit YAML directly for advanced cases)*.
Each operation renders as one line joining its populated fields. The list round-trips untouched.

### Scripts

Six slots, labelled with their literal YAML keys:

`installcheck_script`, `preinstall_script`, `postinstall_script`, `uninstallcheck_script`,
`preuninstall_script`, `postuninstall_script`.

Each is a monospaced editor with a line-number gutter and PowerShell syntax highlighting — comments,
strings, variables, keywords, `Verb-Noun` cmdlets and numbers, in a light and a dark palette.
Highlighting re-runs on a short debounce after you stop typing.

The expand button on a script header (*Open in full editor*) opens a large **Edit script** dialog with
**Done** and **Cancel**, plus a lint panel. The linter is advisory and never blocks a save; it reports
exactly four kinds of issue:

| Message | Trigger |
| --- | --- |
| `Line {n}: unterminated double-quoted string` / `… single-quoted string` | A quote left open at the end of that line. |
| `Line {n}: did you mean Write-Host?` | The line contains `Wrte-Host`. |
| `Unbalanced braces (net {k})` | Brace count does not balance; a line hint is appended when a closer went negative. |
| `Unbalanced parentheses (net {k})` / `Unbalanced brackets (net {k})` | Same for `()` and `[]`. |

When nothing fires the panel reads *No issues detected.* Quote state resets per line, so here-strings
and multi-line strings produce false "unterminated" reports — treat the panel as a typo catcher, not a
parser.

### `_metadata`

Shown only when the file has a `_metadata:` block, and read-only. Nested mappings render as `{…}` and
sequences as `[…]`, but the whole block round-trips verbatim and is re-emitted last.

## Saving

**Dirty tracking is by object reference and lives in a session-wide store.** Typing in any field marks
the package dirty. Selecting a different package while dirty **flushes your edits onto the in-memory
package and keeps it dirty** — nothing is lost when you click away, but nothing is on disk either.

| Action | Effect |
| --- | --- |
| **Save** | Writes the pkginfo immediately — a full overwrite of the existing file, with no backup, no staging and no git commit. Status: *Saved — Wrote {path}*. |
| **Revert** | Repopulates from the **in-memory model**, not from disk. If edits were already flushed by a switch-away, Revert does not restore the on-disk state. |
| **Save all (N)** | A title-bar button, shown only when something is dirty. Saves every dirty package then every dirty manifest; failures do not abort the rest and stay dirty for retry. |

If a save fails, the summary dialog is titled `Save all: {n} saved, {m} failed`, with body *These items
remain dirty and can be retried:* and up to five `• {path} — {reason}` lines.

### The file is never renamed

Changing `name` or `version` rewrites the file at its existing path. The pkginfo filename is not
derived from the fields on save — only the import path chooses a filename. If you want
`Firefox-121.0.yaml`, copy the file first, or import the new version properly.

### What the write does to the file

See [Pkgsinfo Field Reference](Pkgsinfo-Field-Reference#how-the-file-is-written) for canonical key
order and normalisation. The two things to internalise:

- **YAML comments are lost on save.**
- **Keys the model does not know are kept on save.** They have no control in the editor. The v0.0.2
  release drops them, so with that build check the Git tab's diff before committing.

## Validation

There is essentially none. No required-field marks, no version-format check, no `HH:MM` validation, no
GUID or hash format check, and no confirmation when navigating away dirty. A non-numeric **Size**
is silently discarded rather than reported.

Save is blocked only structurally:

| Message | Cause |
| --- | --- |
| `Package.FilePath must be set before saving. Use CreatePackageAsync for new packages.` | The package in the editor has no file on disk — typically one reconstructed from catalog YAML. Shown as *Save failed*. |
| `Package has no file on disk to delete.` | Delete on the same kind of object. Shown as *Delete failed*. |
| `Failed to load package from {path}` | The YAML would not parse. |
| `No repository is currently open.` | No repo selected. |

Deleting asks first: **Delete this pkginfo?** — *This permanently deletes: {path}. The installer file
in pkgs/ is left in place.* Buttons **Delete** / **Cancel**, defaulting to Cancel.

## Keyboard

The Packages page and the pkginfo editor define **no keyboard accelerators**. Standard control
behaviour applies: Enter in a chip box commits the chip, Enter activates a dialog's default button.
The only page with accelerators is the Git tab.

## Related pages

- [Pkgsinfo Field Reference](Pkgsinfo-Field-Reference)
- [Editing Manifests](Editing-Manifests)
- [Catalogs And Promotion](Catalogs-And-Promotion)
- [Coming From MunkiAdmin](Coming-From-MunkiAdmin)
