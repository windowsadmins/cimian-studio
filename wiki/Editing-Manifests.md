# Editing Manifests

The Manifests tab is the direct counterpart of MunkiAdmin's Manifests view: browse the manifest tree,
edit the install lists as chips instead of hand-editing YAML, and scope entries to conditions.

## Manifest file shape

A Cimian manifest is a flat YAML mapping. Every key Cimian Studio reads and writes:

| Key | Type | Meaning |
| --- | --- | --- |
| `display_name` | string | Human-readable name. |
| `catalogs` | list of string | Catalogs this manifest resolves package names against. |
| `included_manifests` | list of string | Other manifests to inherit, by name. Written with forward slashes. |
| `managed_installs` | list of string | Install and keep up to date. |
| `managed_uninstalls` | list of string | Remove if present. |
| `managed_updates` | list of string | Update if already installed, but do not install. |
| `optional_installs` | list of string | Offered to the user in Managed Software Center. |
| `default_installs` | list of string | Top level only — conditionals have no such bucket. |
| `conditional_items` | list of mappings | Scoped blocks; see below. |
| `notes` | string | Free text. |

A `conditional_items` entry carries `condition`, the legacy `fact` / `operator` / `value` triple, the
four scoped lists (`managed_installs`, `managed_uninstalls`, `managed_updates`, `optional_installs`),
`included_manifests`, and a nested `conditional_items`. The editor reads and preserves the legacy
triple but only ever **writes** `condition`.

## The browser

Left column: heading, search box, Find button, group-by and sort-by pickers, a catalog filter, a
count line, and the tree. Right column: the editor.

### Manifest names

A manifest's name is its path relative to `manifests\` with the extension stripped and separators
normalised, so `manifests\sites\eng.yaml` is the manifest **`sites/eng`**. That name is what you put
in another manifest's `included_manifests`.

### Filtering

Three filters compose with AND:

- **Search** — matches `name`, `display_name` and `notes`, case-insensitively. It does **not** search
  the install lists or the file path.
- **Filter by catalog** — the first entry is `All catalogs`; the rest are the catalogs any manifest
  declares, ordered Development, Testing, Staging, Production, then alphabetically.
- **Find** — the **Find manifests** criteria dialog, same shape as the package one:
  `All`/`Any` **of the following are true**, rows of field · operator · value, **+ Add rule**, and
  **Apply** / **Clear** / **Cancel**. The button reads `Find (N)` while rules are active.

| Find fields | Operators |
| --- | --- |
| Name, Display name, Notes, File path, Catalog, Managed install, Managed uninstall, Managed update, Optional install, Default install, Included manifest | contains, does not contain, equals, starts with, ends with, is empty, is not empty |

The list-valued fields **also look inside conditional items, recursively** — searching for a package
in "Managed install" finds it whether the entry is top level or scoped to a condition. The two
exceptions are **Catalog** and **Default install**, which are top-level only because conditionals have
no such buckets.

Nothing here is saved. There are no persisted smart searches.

### Group by

| Option | Behaviour |
| --- | --- |
| `By directory` (default) | Mirrors the folder structure under `manifests\`. Folders sort before files at every level. A manifest that is also a folder — `Faculty.yaml` next to `Faculty\` — is demoted into a self-named leaf at the top of its folder. |
| `By catalog` | One bucket per catalog a manifest declares; a manifest in several catalogs appears in each. Manifests with none land in `(No catalogs)`, pinned last. |
| `All manifests` | One flat expanded root. |

### Sort by

`Sort: Name` (default), `Sort: Recently modified`, `Sort: Recently created` — both timestamps are
filesystem times of the working copy, not repository history.

### What the browser cannot do

The tree is single-selection and its only context command is **Open in new window**.

There is **no create, duplicate, or rename** command for manifests anywhere in the app, and no bulk
operations. New manifests are created outside Cimian Studio — copy a file into `manifests\` and it
appears in the tree. Delete exists, but only inside the editor.

## The editor

Header: display name (falling back to the manifest name), the manifest name, the repo-relative path,
and created/modified timestamps. On the right: a **Modified on disk** caution label (tooltip *This
file differs from HEAD in the git working tree.*), a **Modified** dirty label, a trash button
(*Delete this manifest*), **Revert**, and **Save**.

Empty state: *Select a manifest to view or edit its details.*

### General

- **Catalogs** — a checkbox row, built from the union of the repository's catalog names and the
  manifest's own, minus the generated `All`, ordered Development, Testing, Staging, Production, then
  alphabetically. Unchecking every box omits the `catalogs:` key entirely.
- **Included manifests** — a chip list whose suggestions are every known manifest name.
- **Display name** — free text.

### Managed

Five chip lists:

| Label | Key |
| --- | --- |
| Managed installs | `managed_installs` |
| Managed uninstalls | `managed_uninstalls` |
| Managed updates | `managed_updates` |
| Optional installs | `optional_installs` |
| Default installs | `default_installs` |

Suggestions are every package `name` in the repository, capped at 50 in the dropdown.

Chips are added by choosing a suggestion **or by typing free text and pressing Enter**. Duplicates are
silently refused. Each chip has an × to remove it, and chips can be dragged to reorder within their
list — a reorder marks the manifest dirty.

**Package names are not validated.** The repository package list is autocomplete, nothing more. A
chip naming a package that does not exist is accepted, saved, and never flagged. The same is true of
`included_manifests`. If you need to know whether a manifest points at something real, use the Find
dialog or the repository-wide search rather than expecting a warning.

### Conditions

The Conditions card lists the manifest's top-level `conditional_items`. Each row is an **Edit**
button, a remove button (*Remove condition*), and the condition expression in a monospaced font — or
*(no expression)* if the entry has none. When there are none the card reads *No conditions defined.
Add one to scope items to specific machines.* **Add condition…** creates one.

#### Assigning an item to a condition

Every chip in the four scoped lists — and in Included manifests — carries a small context dropdown.
The dropdown offers top level (rendered as a blank label) plus every conditional item, nested ones
indented. Pick a context and the chip moves into that condition's bucket on the next save. The
dropdown is hidden entirely when the manifest has no conditions.

**Default installs is the exception**: it is a plain chip list with no context dropdown, because
`default_installs` exists only at the top level.

On save the app clears every managed list — top level and every conditional, recursively — and
redistributes the chips according to their context. A chip whose context no longer resolves falls back
to top level rather than being lost.

#### The predicate editor

Edit opens a **Condition** dialog with **OK** and **Cancel** and two tabs.

**Predicate Editor** builds the expression from rows. A compound picker offers **All** / **Any** /
**None** followed by *of the following are true*; each row is a keypath, an operator, a value, and
**−** / **+** buttons. Changing the keypath re-filters the operator list to those valid for that
keypath's type.

**Custom** is a raw text box for expressions the builder cannot represent, with the placeholder
`hostname == 'MAC-123' AND os_build_number >= 22000`. Test for Windows 11 by build number, since it
reports major version 10.

The tabs sync: opening an existing condition parses it into the builder, and one the builder cannot
write back with the same meaning stays in Custom with the raw text; the **Predicate Editor** tab is
unavailable while the text is like that. Once you edit the Custom box by hand, switching back and
forth stops overwriting it.

In the v0.0.2 release, pressing **OK** on a hand-written condition opened in the builder can change
what it matches, and it writes **None** as `NOT (a AND b)`. Check such a condition on the **Custom**
tab.

**Operators**

| Token | Label | Offered for |
| --- | --- | --- |
| `==` | is | string, integer, date, boolean, string list |
| `!=` | is not | string, integer, date, boolean, string list |
| `CONTAINS` | contains | string, string list |
| `NOT CONTAINS` | does not contain | string list only |
| `BEGINSWITH` | begins with | string, date |
| `ENDSWITH` | ends with | string |
| `LIKE` | is like | string |
| `>` | is greater than | integer, date |
| `>=` | is at least | integer |
| `<` | is less than | integer, date |
| `<=` | is at most | integer |

The client has no `MATCHES` operator; use `LIKE`. An existing condition that uses `MATCHES` opens in
the Custom tab with its text unchanged, and the client cannot evaluate it.

**Keypaths** — the machine facts the client can evaluate, in dropdown order:

| Keypath | Label | Type |
| --- | --- | --- |
| `hostname` | Hostname | string |
| `arch` | Processor architecture | string |
| `os_version` | Full OS version | string |
| `os_vers_major` | OS major version | integer |
| `os_vers_minor` | OS minor version | integer |
| `os_build_number` | OS build number | integer |
| `domain` | AD domain | string |
| `username` | Logged-in user | string |
| `machine_type` | Machine type | string |
| `machine_model` | Machine model | string |
| `model_version` | Model friendly name | string |
| `joined_type` | Join method | string |
| `battery_state` | Battery state | string |
| `date` | Current date | date |
| `catalogs` | Catalogs | string list |
| `gpu_names` | GPU names | string list |
| `gpu_driver_version` | GPU driver version | string |
| `gpu_vram_gb` | GPU VRAM (GB) | integer |
| `cpu_name` | CPU model | string |
| `cpu_manufacturer` | CPU manufacturer | string |
| `cpu_cores` | CPU cores | integer |
| `cpu_logical_cores` | CPU logical cores | integer |
| `npu_name` | NPU model | string |
| `npu_available` | NPU present | boolean |
| `ram_total_gb` | Total RAM (GB) | integer |
| `ram_type` | RAM type | string |
| `storage_type` | Primary storage type | string |
| `storage_capacity_gb` | Primary storage size (GB) | integer |

The client also evaluates facts the builder does not offer, which you write in the **Custom** tab:
`gpu_pci_ids` and `gpu_vendors` (lists), `gpu_driver_missing` (true/false), and facts printed as
`key=value` lines by condition scripts in `C:\ProgramData\ManagedInstalls\conditions`. Write custom
fact names in lowercase.

**What gets written.** A row serializes as `<keypath> <operator> <value>`. Strings and dates are
single-quoted, or double-quoted when the value contains a single quote; integers and booleans are emitted bare. String-list
keypaths (`catalogs`, `gpu_names`) become `ANY` membership tests, with `CONTAINS` mapped to `==` and
`NOT CONTAINS` (and `!=`) written as a negated test,
`NOT (ANY catalogs == 'Testing')`. An existing `ANY … !=` condition opens in the Custom tab. Rows join with `AND` for All, `OR` for Any, and `NOT (… OR …)` for None.

```yaml
conditional_items:
  - condition: hostname == 'LAB-01' AND os_build_number >= 22000
    managed_installs:
      - vscode
  - condition: ANY catalogs == 'Production'
    optional_installs:
      - remote-desktop-manager
  - condition: NOT (machine_type == 'virtual')
    managed_installs:
      - gpu-driver-bundle
```

**What the builder will not parse.** Mixed `AND` and `OR` in one expression; parentheses other than
an outer `NOT (…)` and the `NOT (ANY …)` form above; nested `NOT`s; `NOT (a AND b)`; `IN`; facts the
builder does not list; an operator the fact's row does not offer; and a list fact compared with
`CONTAINS`, which matches part of an item where the builder writes whole-item tests. These are not
errors — they simply open in the Custom tab, where you edit them as text. An empty expression is discarded and no condition is created.

**Nested conditions are read but not authorable.** `conditional_items` inside a conditional item is
fully honoured on read, in chip contexts, in save, and in search — but the Conditions card only lists
and creates top-level conditions. Nested ones authored elsewhere stay in the file and remain valid
chip targets; you just cannot edit their expressions in the GUI.

### Notes

A multi-line text box mapping to `notes`.

## Saving

Dirty tracking is shared session state keyed by object reference. Clicking another manifest while
dirty flushes your edits into the in-memory manifest and keeps it dirty — nothing is lost, and nothing
is written.

- **Save** applies the editor to the model and overwrites the file. Success shows *Saved — Wrote
  {path}*.
- **Revert** repopulates from the **in-memory model**, which may already include flushed edits. It is
  not "reload from disk".
- **Save all (N)** in the title bar commits every dirty package and manifest.

On write, `included_manifests` entries are normalised from `\` to `/` — manifest references are paths
consumed by agents, not Windows paths. Null values and empty collections are omitted, so a cleared
field disappears from the file rather than being written empty. Unlike pkginfo, manifest keys are not
sorted: they keep the model's order. Keys the editor does not know are kept, with `name` written first
and the others after the known keys (the v0.0.2 release drops them). The write is a plain full overwrite: no backup, no merge, no atomic rename, and YAML
comments do not survive.

## Validation

Nothing blocks a save. There is no required-field check, no warning for a package name that does not
exist, no warning for an `included_manifests` entry that does not resolve, and no confirmation
dialog on save.

The failure messages that do exist:

| Message | Cause |
| --- | --- |
| `Manifest.FilePath must be set before saving. Use CreateManifestAsync for new manifests.` | Saving a manifest with no file on disk. |
| `Manifest has no file on disk to delete.` | Delete on the same. |
| `Failed to load manifest from {path}` | YAML would not parse. |
| `No repository is currently open.` | No repo selected. |

Delete asks first: **Delete this manifest?** — *This permanently deletes: {path}* — with **Delete** /
**Cancel**, defaulting to Cancel.

**A manifest whose YAML does not parse is silently dropped from the tree.** It is not listed, and
nothing warns you. If a manifest you expect is missing from the browser, that is the first thing to
check — see [Troubleshooting](Troubleshooting).

## Keyboard

No accelerators on this page or in its dialogs. Enter confirms a dialog's default button and commits
a chip in an autocomplete box.

## Related pages

- [Editing Package Info](Editing-Package-Info)
- [Catalogs And Promotion](Catalogs-And-Promotion)
- [Coming From MunkiAdmin](Coming-From-MunkiAdmin)
