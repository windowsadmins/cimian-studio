# Catalogs And Promotion

Catalogs are generated, not authored. Nothing in Cimian Studio edits a catalog file — the app assigns
packages to catalogs in their pkginfo and then calls `makecatalogs` to regenerate the catalog files
from `pkgsinfo\`. This is the same model as Munki, and the same reason MunkiAdmin has a
"Make catalogs" action rather than a catalog editor.

## The promotion loop

```text
pkginfo  catalogs: [Testing]        ← you edit this
   │
   │  Catalogs tab → Rebuild  (runs makecatalogs)
   ▼
catalogs\Testing.yaml, catalogs\All.yaml   ← regenerated
   │
   │  Git tab → commit + push  (or your own publish job)
   ▼
clients resolve manifests against the published catalogs
```

Promoting a package from Testing to Production is one edit: tick **Production** in the package
editor's Catalogs row, save, rebuild, commit. There is no dedicated promote command, and no bulk
promote — see [the gaps](#what-this-page-cannot-do).

## Catalog ordering

Wherever the app lists catalogs for selection it orders them by pipeline position, not
alphabetically:

```text
Development, Testing, Staging, Production, then everything else alphabetically
```

The matching is case-insensitive and your own spelling is preserved. Names outside that set are not
second-class — they just sort after the four. This ordering is applied to the package editor's catalog
checkboxes, the manifest editor's catalog checkboxes, and the manifest catalog filter.

The catalog list in the Catalogs tab itself is sorted alphabetically rather than by pipeline order.

## `All.yaml`

`makecatalogs` writes a union catalog named `All.yaml`. Cimian Studio treats it as a generated rollup
and hides it everywhere: it is not listed in the Catalogs tab, not counted on the dashboard, and not
offered as a checkbox in either editor. Do not create a real catalog named `All`.

## The Catalogs tab

Left: the catalog list, with a **Compare** and a **Rebuild** button, and a status bar at the bottom.
Each row shows the catalog name and its package count. Right: a search box
(*Search packages in this catalog*) and a tree of that catalog's contents.

The tree groups by category — blank categories land in `(Uncategorized)`, always last — and then by
display name. A package with several versions in the catalog collapses into a
`{name} ({n} versions)` parent whose children are the versions, newest first (numeric segments compare
numerically, so 10 sorts above 9).

Searching filters within the selected catalog only, matching `name`, `display_name` and `category`.

Right-clicking any row offers **Open in package editor** and **Open in new window**; clicking a row
opens it in the Packages tab.

### The Catalogs tab is read-only

There is no drag-and-drop, no multi-select, and no command to add, remove, promote, copy or move a
package between catalogs from this page. Catalog membership is a pkginfo field, and the package editor
is where it is edited.

## Rebuilding catalogs

**Rebuild** confirms first:

> **Rebuild catalogs** — Catalogs are regenerated from the pkginfo files on disk. Any unsaved changes
> in open editors won't appear in the new catalogs — save first if you need them included.

That warning is literal. Rebuild reads the **files**, not the editor. Use **Save all** before
rebuilding.

On confirm, the app runs `makecatalogs.exe` with the repository root as the working directory:

```powershell
makecatalogs.exe --repo_path C:\path\to\repo
```

The binary is resolved as `%ProgramFiles%\Cimian\makecatalogs.exe` if that file exists, otherwise the
bare name is used and Windows resolves it from `PATH`. The repo path must be passed as
`--repo_path`; passed positionally, `makecatalogs` rejects it.

Status is reported as a single line in the left status bar:

| Message | Meaning |
| --- | --- |
| `Running makecatalogs...` | In progress. |
| `Rebuilt {n} catalog(s).` | Exit code 0. `n` counts the `*.yaml` files in `catalogs\` afterwards, including `All.yaml`. |
| `makecatalogs failed: {stderr}` | Non-zero exit with stderr. |
| `makecatalogs exited with code {n}` | Non-zero exit with no stderr. |
| `makecatalogs error: {message}` | An exception escaped. |
| `Could not launch makecatalogs.exe: {message}` | The binary was not found or would not start. |

`makecatalogs`' stdout is captured but not displayed. If you need the full log — parse errors,
payload-check warnings, hash mismatches — run it from a terminal:

```powershell
& "$env:ProgramFiles\Cimian\makecatalogs.exe" --repo_path C:\path\to\repo
```

Useful flags when you do: `--skip_payload_check` to skip installer-file existence checks,
`--hash_check` to validate hashes and sizes (slow), `--tolerate_parse_errors` to write catalogs even
when some pkginfo files fail to parse (they are omitted), `--silent` to minimise output.

If `--repo_path` is omitted, `makecatalogs` falls back to `repo_path` from the Cimian client config —
which on an admin workstation is usually not what you want. Cimian Studio always passes it explicitly.

## Comparing catalogs

**Compare** opens a three-column diff. It needs at least two catalogs; otherwise the status bar reads
*Need at least two catalogs to compare.*

Two pickers, **Catalog A** and **Catalog B**, default to a promotion-shaped comparison: A is the
currently selected catalog, else `Staging`, else the first; B is `Production`, else the second. The
question it is built to answer is "what is queued in Staging that has not promoted to Production yet".

The columns are `Only in {A} ({n})`, `Only in {B} ({n})`, and `In both ({n})`, each listing the
package name with its version.

**Comparison is by package name only, not by version.** A package present in both catalogs at
different versions appears in "In both", showing A's version. Version drift between catalogs is not
what this dialog detects.

Double-clicking a row opens that package in a new editor window. Because catalog entries are flattened
copies with no file path, the app looks the real pkginfo up by name and version, then by name; if
neither resolves it does nothing rather than open an editor that cannot save.

There is no promote or copy button in the dialog. It reports; you act in the package editor.

## Icons and `_icon_hashes.plist`

Icon hashes are generated the same way catalogs are, and the Icons view is where you regenerate them.

The Icons view lists every `.png`, `.jpg`, `.jpeg` and `.icns` under `icons\`, recursively, showing a
preview, the file size and the SHA-256. When a file has no recorded hash the line reads
`SHA-256: (not hashed — click Rebuild hashes)`.

**Rebuild hashes** computes SHA-256 for every icon and writes `icons\_icon_hashes.plist` — an Apple
plist mapping repo-relative icon path to lowercase hex hash, deliberately matching Munki's
`makecatalogs` output shape so existing tooling keeps working. The write goes to a `.tmp` file and is
moved into place, so an interrupted rebuild cannot leave a half-written plist. Progress shows as
`Hashing icons... {n}` and finishes with `Rebuilt _icon_hashes.plist ({n} icons).`

The Icons view is a browser plus that one action. It cannot add, rename, delete or assign an icon —
association is the pkginfo's `icon_name` field, edited in the package editor.

## What this page cannot do

Honest list of promotion workflow gaps, for anyone arriving from a Munki toolchain:

| Not available | Do this instead |
| --- | --- |
| Bulk promote / bulk catalog assignment | Edit each package's Catalogs checkboxes, or script the pkginfo edits and rebuild. |
| Drag a package between catalogs | Same. |
| A "promote to next stage" command | Same. |
| Version-aware catalog diff | Compare shows name-level membership; use the version column or a git diff of the catalogs. |
| Automatic rebuild on save | Rebuild is explicit. Save, then rebuild. |
| Retention / cleanup of old versions | Not implemented in the app. Use the Cimian repo cleanup tooling. |

## Related pages

- [Editing Package Info](Editing-Package-Info)
- [Repository Layout](Repository-Layout)
- [Coming From MunkiAdmin](Coming-From-MunkiAdmin)
- [Troubleshooting](Troubleshooting)
