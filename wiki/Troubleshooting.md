# Troubleshooting

Symptom, cause, fix. Messages quoted here are the literal strings the app shows.

## The app will not start

### A freshly downloaded build exits immediately, or never appears

**Cause.** Release artifacts are unsigned. Microsoft Defender Exploit Guard's ASR rule "Block
executable files from running unless they meet a prevalence, age, or trusted list criterion"
(`01443614-cd74-433a-b99e-2ecdc07bfc25`) blocks unsigned, low-prevalence executables with no visible
error.

**Confirm it.** Event Viewer → Applications and Services Logs → Microsoft → Windows →
Windows Defender → Operational, event ID 1121.

**Fix.** Sign the binaries with your organization's certificate before deploying them — see
[Installation](Installation) — or add an exclusion on the workstation if your policy allows it.

### There is no log file

**Cause.** The projects reference Serilog but no logger is configured in this revision. There is no
log file to collect, and no verbosity to raise.

**What you can do instead.** Every operation that shells out to a CLI reports the tool's own output
(Build and Import stream it; Catalogs shows only a summary line). For anything the GUI swallows, run
the underlying tool from a terminal and read its output there.

## Opening a repository

### The folder opened but every tab is empty

**Cause.** Opening never fails, and never warns. A folder without `pkgsinfo\` and `manifests\` opens
happily and just has nothing to show.

**Fix.** Dashboard → **Validate repository**. Errors are `Missing required directory: pkgsinfo` and
`Missing required directory: manifests`; warnings are the missing `catalogs` and `pkgs` directories.
Confirm you picked the repository **root**, not a subdirectory.

### `Repository root does not exist: <path>`

The path is gone or unreachable. For a UNC path, this is usually an unauthenticated share — connect
it in Explorer or with `net use` as the same user, then reopen.

### A package or manifest is missing from the tree

**Cause.** A file whose YAML does not parse is **silently dropped** from the list. Nothing tells you.
The same is true of catalogs.

**Fix.** Find it from the outside. Run `makecatalogs` in a terminal, which reports parse failures:

```powershell
& "$env:ProgramFiles\Cimian\makecatalogs.exe" --repo_path C:\path\to\repo
```

Or open the file in a text editor and check it. Tabs used for indentation, an unquoted version like
`1.2.3.4`, and a stray `:` inside an unquoted scalar are the usual causes.

## Saving

### `Package.FilePath must be set before saving. Use CreatePackageAsync for new packages.`

Shown as **Save failed**. The object in the editor has no file backing it — normally one reconstructed
from catalog YAML rather than a real pkginfo. Catalog entries are flattened copies with no path.

**Fix.** Open the package from the Packages tab (or from the catalog tree's *Open in package editor*,
which resolves the real file) and edit it there.

The manifest equivalent is `Manifest.FilePath must be set before saving. Use CreateManifestAsync for
new manifests.`

### `Package has no file on disk to delete.` / `Manifest has no file on disk to delete.`

Same cause as above, on the delete path.

### `No repository is currently open.`

An operation ran with no repository selected. Open one and retry.

### My edits vanished when I clicked another package

They did not. Switching selection while dirty **flushes the edits onto the in-memory object and keeps
it dirty**. Go back to the item — the fields are as you left them and the **Modified** badge is still
showing. Click **Save**, or use **Save all (N)** in the title bar.

### Revert did not restore the file

**Cause.** Revert repopulates from the **in-memory model**, not from disk. If your edits were already
flushed by a switch-away, or by adding/removing a condition, they are in the model and Revert keeps
them.

**Fix.** Discard the file in the Git tab, which restores it from HEAD.

### Keys disappeared from a pkginfo after I saved it

Current code removes only YAML comments and top-level empty-string values on save. The v0.0.2 release
also drops every key the editor has no field for: restore the file from git, then edit it in a text
editor or use a build from the current `main` branch.

### A detection rule lost its GUIDs

**Cause.** Changing an `installs[]` row's type rebuilds the row's fields, and values the new type does
not display are not carried across. Switching `msi` to `file` discards `product_code` and
`upgrade_code`.

**Fix.** Re-enter them, or edit the YAML directly.

### Save all reported failures

The dialog is titled `Save all: {n} saved, {m} failed`, body *These items remain dirty and can be
retried:*, followed by up to five `• {path} — {reason}` lines and `…and N more.` Each save is
independent, so one failure does not abort the rest and the failed items stay dirty. Fix the reason
and press Save all again.

## Catalogs

### `Could not launch makecatalogs.exe: <message>`

The binary was not found. The app looks for `%ProgramFiles%\Cimian\makecatalogs.exe` and otherwise
relies on `PATH`.

**Fix.** Install the Cimian CLI tools on the workstation, or put `makecatalogs.exe` on `PATH`. There is
no settings override for this specific tool.

### `makecatalogs failed: <stderr>` / `makecatalogs exited with code {n}`

The rebuild ran and the tool rejected something. Only the summary line is shown — **stdout is captured
but not displayed** — so run it in a terminal to see the detail:

```powershell
& "$env:ProgramFiles\Cimian\makecatalogs.exe" --repo_path C:\path\to\repo
```

Useful flags: `--skip_payload_check` when payloads live off-repo, `--hash_check` to validate hashes
and sizes, `--tolerate_parse_errors` to write catalogs anyway and omit the broken files.

### My change is not in the rebuilt catalog

**Cause.** Rebuild reads the files on disk. Unsaved editor changes are not in them. The confirmation
dialog says exactly this.

**Fix.** **Save all**, then rebuild.

### A catalog I created is not listed

Two possibilities. A catalog named `All` (any case) is treated as the generated rollup and hidden
everywhere — rename it. Or the file is in a subdirectory of `catalogs\`: that directory is scanned
**top level only**.

### `Need at least two catalogs to compare.`

Compare needs two. Also note the comparison is **by package name only** — a package present in both
catalogs at different versions shows under "In both", not as a difference.

## Icons

### `SHA-256: (not hashed — click Rebuild hashes)`

`icons\_icon_hashes.plist` has no entry for that file. Click **Rebuild hashes**.

### `Icons directory not found: <path>`

The repo has no `icons\` directory. Create it; the app does not.

### `Icon path escapes repository: <filename>`

A path resolved outside the icons root. This is a deliberate guard against a crafted path in a YAML
field making the app read arbitrary files. Fix the offending `icon_name` value.

## Package Inspector

The button next to the installer location opens `.msi`, `.pkg` and `.nupkg` payloads in the external
Package Inspector tool.

| Message | Cause and fix |
| --- | --- |
| **Installer not found** | The location did not resolve. The detail lists what was tried: the raw path, `<repo>\pkgs\<location>` and `<repo>\<location>`. Fix `installer.location`, or the payload is genuinely missing. |
| **Not inspectable** — `Package Inspector opens .pkg / .nupkg / .msi (got: <ext>).` | Wrong payload type. |
| **Inspector not installed** — `pkginspector.exe not found in any known install location.` | The app deliberately does not probe `PATH` (Cimian ships an unrelated binary of the same name). Use the in-app **Install latest**, or install it to `C:\Program Files\PkgInspector\`. |
| **Inspector is unsigned** | The located `pkginspector.exe` has no Authenticode signature and Defender ASR will block it. Reinstall from a signed MSI. |
| **Blocked by Defender ASR** | The launch was denied. Check the Windows Defender Operational log, event 1121. |
| **Open failed** | Anything else; the detail carries the exception message. |

## Tool discovery

| Symptom | Fix |
| --- | --- |
| `cimipkg.exe not found. Configure its path in Settings → Build.` | Set the path explicitly, or install Cimian. Auto-discovery is: settings override → `%ProgramFiles%\Cimian\cimipkg.exe` → `PATH`. (The caption in Settings describes a different order; the code does this one.) |
| `cimiimport.exe not found. Install Cimian (…) or configure its path in Settings → Import.` | Same. Auto-discovery is: settings override → `%ProgramFiles%\Cimian\cimiimport.exe` → `PATH`. |
| Build tab shows no projects | The **Projects folder** setting is unset or points somewhere with no `build-info.yaml` in any immediate subdirectory. Discovery is one level deep only. |

Both sections show a live detection line — `Detected cimipkg v<version> at <path>` — so you can verify
which binary the app resolved.

## Git

### The git chip is missing from the title bar

No git root was found by walking up from the repository, discovery failed, or the branch name is
empty. A repository that is not under git works normally — you just get no git UI, no "Modified on
disk" badges, and no diffs.

### "Modified on disk" is showing but I have not edited anything

The badge means *this file differs from HEAD in the git working tree* — someone or something changed
it since the last commit, which includes your own earlier saves. It is informational and does not
block anything. There is **no conflict detection**: the app does not re-read a file before overwriting
it, so if another process changed a file you have open, saving will overwrite it.

## Things that are working as designed

Worth knowing before you file a bug:

| Behaviour | Why |
| --- | --- |
| No undo | There is no undo stack anywhere in the app. |
| No multi-select, no bulk edit | Every browser is single-selection. |
| No "New manifest" / "New package" | Manifests are created by putting a file in `manifests\`; pkginfo files come from the Import tab. |
| Categories and Developers cannot be renamed | Those views are read-only browsers. |
| Search does not find text in catalogs | The index covers `pkgsinfo\` and `manifests\` only. |
| Recently modified sorts look wrong after a clone | Those are filesystem timestamps of the working copy, not repository history. A clone resets them. |
| The window does not remember its size | Width and height exist in the settings schema but nothing reads them in this revision. |

## Reset the app's state

Settings only — the repository is never touched:

```powershell
Remove-Item "$env:LOCALAPPDATA\Cimian Studio\settings.json"
```

## Related pages

- [Getting Started](Getting-Started)
- [Pkgsinfo Field Reference](Pkgsinfo-Field-Reference)
- [Catalogs And Promotion](Catalogs-And-Promotion)
- [FAQ](FAQ)
