# Pkgsinfo Field Reference

Every key Cimian Studio's package model understands, its YAML type, its meaning, and whether the
editor exposes it as a control. Field names are cross-checked against the Cimian client's canonical
pkginfo reader (`cli/makecatalogs/Models/PkgsInfo.cs`), which is what actually consumes these files —
so the names here are the ones the fleet reads, not the ones the GUI invented.

Read this page together with [Editing Package Info](Editing-Package-Info), which describes the
controls.

## Conventions

| Column | Meaning |
| --- | --- |
| Key | The literal YAML key. Keys are `snake_case` except `OnDemand`, which is deliberately mixed case. |
| Type | YAML type as parsed. |
| Editor | `field` = a control in the package editor; `read-only` = displayed but not editable; `round-trip` = preserved on save but never shown. |

## Identity

| Key | Type | Editor | Meaning |
| --- | --- | --- | --- |
| `name` | string | field | Package identity. This is what a manifest's `managed_installs` entry refers to. Required in practice — a pkginfo with no `name` cannot be targeted. |
| `display_name` | string | field | Human-readable name shown in Managed Software Center and in Cimian Studio's lists. Falls back to `name` when absent. |
| `version` | string | field | Version string. Always quote it in YAML — `120.0` unquoted parses as a float. |
| `description` | string | field | Long description, shown to end users. Multi-line values are written as a literal `\|` block. |
| `developer` | string | field | Vendor/publisher. Also the grouping key for the Developers view. |
| `category` | string | field | Free-text category. Also the grouping key for the Categories view. |
| `icon_name` | string | field | Filename inside the repo's `icons/` directory. Set this when the icon filename is not `<name>.png`. |
| `catalogs` | list of string | field (checkboxes) | Which catalogs this pkginfo is published into. See [Catalogs And Promotion](Catalogs-And-Promotion). |
| `identifier` | string | round-trip | Legacy. The Cimian runtime never reads it. Preserved if present, never shown. |
| `installer_type` | string | round-trip | Legacy top-level key; `installer.type` is the one to use. Preserved if present, never shown. |

## Installer

The `installer:` block describes how to obtain and run the payload.

| Key | Type | Editor | Meaning |
| --- | --- | --- | --- |
| `installer.type` | string | field (editable combo) | Installer technology. The editor offers `msi`, `msix`, `exe`, `ps1`, `nupkg`, `bat`, `cmd`, and accepts free text. |
| `installer.location` | string | field | Path to the payload, resolved against the repo (see [Repository Layout](Repository-Layout)). |
| `installer.hash` | string | field | SHA-256 of the payload. The client verifies it before running. |
| `installer.size` | integer | field | Payload size in bytes. |
| `installer.arguments` | list of string | field (one per line) | Arguments passed to the installer. |
| `installer.switches` | list of string | field (one per line) | Alternate argument list, carried by the client. |
| `installer.flags` | list of string | field (one per line) | Alternate argument list, carried by the client. |
| `installer.subcommand` | string | field | Subcommand for wrapper-style installers. |
| `installer.temp_dir` | string | field | Directory the payload is expanded into before running. |
| `installer.args` | list of string | round-trip | Legacy alias for `arguments`. No control. |
| `installer.product_code` | string | round-trip | MSI ProductCode. Cimian convention puts detection GUIDs on `installs[]`, not here — see the note below. |
| `installer.upgrade_code` | string | round-trip | MSI UpgradeCode. Same note. |
| `installer.identity_name` | string | round-trip | MSIX/APPX identity name. Same note. |

The Installer card hides irrelevant fields per type: `msi`/`msix`/`nupkg` hide arguments, switches,
flags, subcommand and temp dir; `ps1`/`bat`/`cmd` show only arguments and subcommand; `exe` and
unknown types show everything.

**Detection GUIDs belong on `installs[]`.** A `product_code` on the `installer:` block is not a
detection rule. Putting a GUID only there is a classic cause of a package that reports installed
forever, or reinstalls on every run.

## Uninstaller

| Key | Type | Editor | Meaning |
| --- | --- | --- | --- |
| `uninstaller` | list of installer blocks | read-only | Cimian models uninstall as a **sequence of operations**, each with the same field set as `installer:`. The editor lists them one line per operation and does not edit them — edit the YAML directly for advanced cases. |
| `uninstaller_path` | string | field | Path to an uninstaller executable. |
| `uninstallable` | boolean | field (checkbox) | Whether the client is permitted to remove this item; an absent key means removable. Written as `false` when unchecked, unless the file never had the key (v0.0.2 omits it instead). |

## Behaviour flags

| Key | Type | Editor | Meaning |
| --- | --- | --- | --- |
| `unattended_install` | boolean | field | Install without waiting for a user session. Written explicitly even when `false`. |
| `unattended_uninstall` | boolean | field | Uninstall without a user session. Written explicitly even when `false`. |
| `OnDemand` | boolean | field | The item is run on demand and leaves no receipt — the client never considers it "installed". Omitted entirely when false (no live pkginfo writes `OnDemand: false`). |

## Requirements and relationships

| Key | Type | Editor | Meaning |
| --- | --- | --- | --- |
| `installs` | list of mappings | field (rule rows) | Detection rules — how the client decides the item is already present. See the table below. |
| `supported_architectures` | list of string | field (`x64`, `arm64` checkboxes) | Architectures the payload may install on. |
| `minimum_os_version` | string | field | Lowest Windows build the item may install on, e.g. `10.0.17763`. |
| `maximum_os_version` | string | field | Highest Windows build. |
| `minimum_cimian_version` | string | field | Lowest client version required. |
| `blocking_applications` | list of string | field (chips) | Process names (`firefox.exe`) that block the install while running. |
| `requires` | list of string | field (chips, autocomplete over repo package names) | Packages that must be installed first. |
| `update_for` | list of string | field (chips, autocomplete) | Marks this item as an update to the named packages. |
| `managed_profiles` | list of string | field (chips) | Profiles managed alongside this item. |
| `managed_apps` | list of string | field (chips) | Apps managed alongside this item. |

### `installs[]` entries

| Key | Type | Meaning |
| --- | --- | --- |
| `type` | string | `file`, `msi`, `msix`, `registry`, `exe`, `ps1`. The editor rebuilds the row's fields per type. |
| `path` | string | Filesystem path (type `file`/`exe`/`ps1`) or registry path (type `registry`). |
| `version` | string | Version to compare against. |
| `md5checksum` | string | Checksum for file detection. |
| `product_code` | string | MSI ProductCode (type `msi`). |
| `upgrade_code` | string | MSI UpgradeCode (type `msi`). |
| `identity_name` | string | MSIX/APPX identity name (type `msix`). |

The client's reader also accepts `display_name` on an `installs[]` entry — an ARP DisplayName
fallback for wrapper MSIs that leave no Windows Installer registration. Cimian Studio has no field for
it, but keeps it on save; the v0.0.2 release drops it.

## Scripts

All six take a string, are written as a literal `|` block, and are edited in the Scripts card with
PowerShell syntax highlighting.

| Key | When it runs |
| --- | --- |
| `preinstall_script` | Before the installer. |
| `postinstall_script` | After a successful install. |
| `preuninstall_script` | Before the uninstall operations. |
| `postuninstall_script` | After a successful uninstall. |
| `installcheck_script` | Decides whether an install is needed. Exit 0 means "install needed"; a non-zero exit means no install is needed. |
| `uninstallcheck_script` | Decides whether an uninstall is needed. Exit 0 means "removal needed"; a non-zero exit skips removal. |

## Schedule

| Key | Type | Editor | Meaning |
| --- | --- | --- | --- |
| `install_window.start` | string `HH:MM` | field | Earliest time of day an install may start. |
| `install_window.end` | string `HH:MM` | field | Latest time of day. |
| `install_window.weekdays` | list of string | field (comma/space separated) | Days the window applies to, e.g. `Mon, Tue`. |

If all three are blank the whole `install_window:` block is omitted on save.

## `_metadata`

| Key | Type | Editor | Meaning |
| --- | --- | --- | --- |
| `_metadata` | mapping | read-only | Free-form trailing block used by external tooling (a promoter writing an edit date, for example). Values may be scalars, sequences or nested mappings. Cimian Studio reads it with the raw YAML representation model, shows it read-only, and re-emits it verbatim as the **last** key of the file. |

The special handling exists because the YAML library the app uses will not bind a `[YamlMember]`
alias that starts with an underscore; the block is spliced in manually on write.

## How the file is written

`CimianYaml.SerializePkgInfo` produces a canonical form:

1. `name`, `display_name`, `version` first, in that order.
2. Every other key in ordinal-alphabetical order.
3. `_metadata` last.

Also applied on every save:

- Null values and empty collections are omitted.
- Empty-string scalars are dropped entirely (no `description: ""` lines).
- Multi-line strings are forced to literal `|` blocks — the YAML default folded style would collapse
  newlines and destroy embedded PowerShell.
- CRLF is normalised to LF, and runs of three or more blank lines collapse to two.
- Script fields get a trailing newline so the emitted style is `|` (clip) rather than `|-` (strip),
  matching the rest of the Cimian corpus.
- `OnDemand: false` is omitted; `unattended_install: false` and `unattended_uninstall: false` are not.

**YAML comments are lost.** The file is reserialized from the parsed model, so `#` comments in a
pkginfo do not survive a save from the GUI.

## Keys the editor has no field for

Keys the model does not know are kept on save, at every level, and top-level ones are sorted
alphabetically with the rest. YAML comments and top-level empty strings are still dropped. Removing an
`installs` row removes its extra keys. The v0.0.2 release predates this: saving a file with it removes
those keys, so check the diff in the Git tab before committing.

## Worked example

A complete example pkginfo:

```yaml
name: firefox
display_name: Mozilla Firefox
version: "120.0"
blocking_applications:
  - firefox.exe
catalogs:
  - testing
  - production
category: Browsers
description: A free and open-source web browser developed by Mozilla Foundation
developer: Mozilla
installer:
  type: exe
  size: 61234816
  location: pkgs/Mozilla/Firefox-120.0.exe
  hash: e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855
  arguments:
    - /S
installs:
  - type: file
    path: '%ProgramFiles%\Mozilla Firefox\firefox.exe'
    version: "120.0"
minimum_os_version: "10.0.17763"
supported_architectures:
  - x64
unattended_install: true
unattended_uninstall: true
uninstaller:
  - type: exe
    location: '%ProgramFiles%\Mozilla Firefox\uninstall\helper.exe'
    arguments:
      - /S
```

## Manifest keys

Manifest field names are documented on [Editing Manifests](Editing-Manifests).
