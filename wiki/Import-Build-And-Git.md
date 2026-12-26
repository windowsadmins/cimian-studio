# Import, Build And Git

Three tabs that are not repository editors. Import and Build drive Cimian's command-line tools; Git
drives `git.exe` against the working tree the repository lives in. None of them reimplements the tool
they wrap — the app builds an argument list, streams the output, and reports the exit.

This is where Cimian Studio goes beyond MunkiAdmin. There is no equivalent of any of these three tabs
on the macOS side.

## Import

The Windows analogue of `munkiimport`. The tab is a front end for `cimiimport.exe`, which does the
real work: metadata extraction, hashing, copying the payload into `pkgs\`, and writing the pkginfo.

> Drop installer files (MSI / EXE / MSIX / NUPKG) below or pick them. CimianStudio runs cimiimport.exe
> for each file with the options you set — name, version, developer, catalogs, etc. come from the
> installer itself and can be tweaked afterward in the Package Editor.

### The flow

1. **Queue the files.** Drop them onto the page (*Drop installer files here, or…*) or use
   **Pick installer files…**. Dropping installers anywhere on the Packages tab also lands here. The
   queue lists each file with a status and an × to remove it; **Clear** empties it.
2. **Set options.** They apply to **every file in the queue**. Anything left unset falls back to
   `cimiimport`'s own defaults and autodetection.
3. **Run cimiimport.** Output streams line by line into a console pane.
4. **Follow up** with **Open most-recent pkginfo in Package Editor** or **Commit imports in Git tab**.

### Options and the flags they map to

The labels name the flag explicitly, so what you set is what is passed:

| Control | Flag |
| --- | --- |
| Architecture override — `(auto-detect)`, `x64`, `arm64`, `x64,arm64` | `--arch` |
| Uninstaller path | `--uninstaller` |
| Minimum OS version (placeholder `e.g. 10.0.19041`) | `--minimum_os_version` |
| Maximum OS version | `--maximum_os_version` |
| Minimum Cimian version | `--minimum_cimian_version` |
| Extract icon | `--extract-icon` |
| Scripts expander — paths to PowerShell files | `--preinstall-script`, `--postinstall-script`, `--preuninstall-script`, `--postuninstall-script`, `--install-check-script`, `--uninstall-check-script` |

The installer path is the positional argument. The open repository's root is always passed as
`--repo_path`, so the run never falls back to `cimiimport`'s config file. `--nointeractive` is always
passed — the GUI has already collected everything the CLI would otherwise prompt for.

Scripts are supplied as **file paths**; `cimiimport` reads each and embeds it in the produced pkginfo.

### How the app finds the results

`cimiimport` places files according to its own template and detection logic, and the app does not try
to predict where. Instead it snapshots `pkgsinfo\` and `pkgs\` before the run and diffs afterwards,
taking the newest new `.yaml` as the pkginfo and the newest new file as the payload. That is what the
"open most-recent pkginfo" button uses.

Because the import writes the pkginfo directly rather than going through the app's own save path, the
tab explicitly tells the Packages, Categories and Developers views to refresh afterwards.

### Tool discovery and failure

Lookup order: the **Settings → Import** path override, then `%ProgramFiles%\Cimian\cimiimport.exe`,
then `PATH`.

| Message | Meaning |
| --- | --- |
| `cimiimport.exe not found. Install Cimian (…) or configure its path in Settings → Import.` | Nothing resolved. |
| `Could not launch cimiimport: <message>` | The process would not start. |
| `cimiimport failed to start.` | Same, without a Win32 message. |
| `Import cancelled.` | Cancelled — the process tree is killed. |

Settings → Import shows a live detection line: `Detected cimiimport v<version> at <path>`.

## Build

Drives `cimipkg.exe`, the Cimian package builder. This is where you author the payload and metadata
for a package **before** it is imported into the repository — closer to `munkipkg` than to anything in
MunkiAdmin.

### Projects

Point **Settings → Build → Projects folder** at a root directory. Every **immediate subdirectory that
contains a `build-info.yaml`** becomes one project in the list. Discovery is one level deep only — a
project nested two levels down will not appear.

The project list has a filter box (*Filter projects…*) and a context menu: **Build**,
**Reveal in File Explorer**, **Rename…**, **Duplicate**, **Delete…**.

When no projects folder is configured the page shows *No projects folder configured* with an
**Open Settings** button.

### The project pane

Three sections, plus a build console:

- **Build Info** — a form over the project's `build-info.yaml`, with an **Advanced** expander.
- **Payload** — a tree of the files that will be packaged, with **New Folder**, **Add Files**,
  **Delete**, **Reveal** and **Collapse**.
- **Scripts** — the script slots. `cimipkg` recognises `preinstall.ps1`, `postinstall.ps1` and
  `uninstall.ps1`; those three are always offered, and any other `.ps1` actually present in the
  project's `scripts\` folder is listed too. **Saving an empty script deletes the file**, which is how
  you tell `cimipkg` there is no script for that phase — an empty `.ps1` would otherwise be packaged
  as a no-op.

Actions: **Build Package**, **Options**, **Import into Repo**, **Reveal Built Package**,
**Re-sign .pkg…**. Build output streams into a **Build output** console with a **Clear** button.

### `build-info.yaml` fields the form edits

| Key | Notes |
| --- | --- |
| `product.name`, `product.version`, `product.developer`, `product.identifier`, `product.description` | Identity. Version defaults to `1.0.0`. |
| `product.installer_type`, `product.url`, `product.copyright`, `product.license`, `product.tags` | Product metadata. |
| `install_location` | Where the payload lands. |
| `install_arguments`, `uninstall_arguments`, `valid_exit_codes` | Installer behaviour. |
| `software_detection` | Detection strategy. |
| `postinstall_action` | Action after install. |
| `signing_certificate`, `signing_thumbprint` | Signing configuration. |
| `minimum_os_version`, `category`, `icon`, `blocking_applications` | Package metadata. |
| `override_uninstall_script`, `upgrade_code`, `msi_properties` | Advanced. |

Keys outside that set are held in passthrough dictionaries and re-emitted, so a load-and-save round
trip does not drop fields you authored by hand.

Values commonly contain placeholders such as `${TIMESTAMP}` and `${ARCH}`; they are preserved verbatim
rather than resolved or normalised.

### Build options and their flags

| Option | Flag |
| --- | --- |
| Build a nupkg | `--nupkg` |
| Build an `.intunewin` | `--intunewin` |
| Skip import (default **on**, keeps the build non-interactive) | `--skip-import` |
| Verbose | `--verbose` |
| Env file path | `--env` |
| Signing certificate subject | `--sign-cert` |
| Signing thumbprint | `--sign-thumbprint` |

The project directory is the positional argument.

Two more operations use the same runner:

- **New project** runs `cimipkg --create <projectsFolder>\<name>`, which scaffolds the directory,
  `build-info.yaml`, `payload/` and `scripts/`. The target must not already exist.
- **Re-sign** runs `cimipkg --resign <package>` with optional `--resign-cert` and
  `--resign-thumbprint`, re-signing an existing package in place without recompressing. It runs from
  the package's own directory so relative `.env` and signing config resolve as they would in a build.

### Tool discovery and failure

Lookup order: the **Settings → Build** path override, then `%ProgramFiles%\Cimian\cimipkg.exe`, then
`PATH`. (The settings caption describes a slightly different order; the code does the above.)

| Message | Meaning |
| --- | --- |
| `cimipkg.exe not found. Configure its path in Settings → Build.` | Nothing resolved. |
| `Could not launch cimipkg: <message>` | The process would not start. |
| `cimipkg failed to start.` | Same, without a Win32 message. |
| `Not found. Set the executable path in Settings.` | The detection line in Settings. |

Settings → Build shows `Detected cimipkg v<version> at <path>` when it resolves.

The Build tab stays enabled with no repository open, and its page instance is kept alive across tab
switches so an in-flight build and its console output survive navigation.

## Git

A full working-tree client scoped to the repository you have open. Commit, push, pull, fetch, stash,
history and the history-rewriting commands run `git.exe`, so hooks, the credential helper and config
apply. Status, diffs, file staging, branch listing and branch checkout use LibGit2Sharp; switching
branches from the app does not run git hooks.

The git root is found by walking up from the repository path. If there is none, the tab reports
*No git repository detected for this Cimian deployment.* and the title-bar git chip is hidden; the
rest of the app works unchanged, minus diffs and the "Modified on disk" badges.

### Changes

The **Changes** panel lists every changed file inside the repository's scope — unchanged and ignored
files are excluded. Select files with the checkboxes, **Select all** or **Clear**, and view the
selected file's diff in the pane beside it (*Select a changed file to see its diff.*). A clean tree
reads *Working tree clean — no changes to commit.*

Per-hunk staging is supported: the diff viewer pipes a patch to `git apply`, with `--cached` for Stage
and `--reverse` for Discard.

Discarding is destructive and is confirmed first — tracked files are restored with
`git restore --staged --worktree`, untracked files are deleted from disk.

### Committing

A **Subject** box (*Subject (≤72 chars recommended)*) and an optional **Body**. Alongside:

| Control | Effect |
| --- | --- |
| **Amend** | Amend the previous commit instead of creating one. |
| **Skip hooks** | *Bypass pre-commit and commit-msg hooks (--no-verify).* Hooks run by default. |
| **Commit** | *Commit selected files (Ctrl+Enter)* |
| **Commit & push** | Commit, then push to the configured upstream. |

The configured `user.name` / `user.email` are shown, or `(no identity)` when unset; identity can be
written at local or global scope from here. There is also a remote-credential test that runs
`git ls-remote --heads origin`.

### Branches, stashes, remotes

Toolbar: **Fetch** (`git fetch --all --prune`), **Pull** (`git pull --rebase --autostash`), the
current **Branch:**, and a **Stash** menu.

Branches: list local branches newest-tip first, checkout, create, rename (`git branch -m`), delete
(`-d`, or `-D` when forced).

Stashes: push (`git stash push -m <message> --include-untracked`), list, apply, pop, drop.

### History

A commit graph with a filter box (*Filter by SHA, subject, author, or ref*) and
**Load 200 more commits** paging. Selecting a commit shows its diff against its first parent
(*Select a commit to see its diff.*). An empty branch reads *No commits yet on this branch.*

The per-commit context menu:

| Command | Runs |
| --- | --- |
| **Edit Commit Message...** | Amend for HEAD; a non-interactive rebase for any older commit. |
| **Tag...** | Lightweight or annotated tag at that commit. |
| **Create Branch...** | New branch pointing at that commit. |
| **Checkout** | Detached-HEAD checkout of that commit. |
| **Cherry-Pick** | Cherry-pick onto HEAD. |
| **Revert** | Create a revert commit. |
| **Merge** | Merge into HEAD. |
| **Rebase onto This** | Rebase the current branch onto that commit. |
| **Reset to This...** | Soft, mixed or hard reset. |
| **Copy Hash** / **Copy Subject** / **Copy as .patch** | Clipboard helpers; the patch is in `git format-patch` mailbox format. |

Rewriting published history from here is as dangerous as it is from the command line. The GUI does not
add guardrails beyond git's own.

### Hooks

A **Hooks** panel lists the repository's hooks and lets you view, edit (**Save**) and enable or disable
them. Disabling renames the file to a `.disabled` suffix; enabling renames it back. Hook files are
written UTF-8 with LF line endings.

The hooks directory is resolved in this order:

1. the **Settings → Git Hooks** override (absolute or repo-relative),
2. `git config --get core.hooksPath`,
3. `.githooks/` at the git root,
4. `git rev-parse --git-path hooks`.

The panel shows which of those was used. With no repository open it reads *No git repository open.*

### Keyboard shortcuts

The Git tab is the only part of the app with keyboard accelerators.

| Key | Action |
| --- | --- |
| `Ctrl+A` | Select all changed files |
| `Ctrl+Shift+A` | Clear the selection |
| `Ctrl+Enter` | Commit the selected files |
| `F5` | Refresh |
| `Space` | Toggle the selected row |

With focus on the changes list, single-letter shortcuts also apply — they are scoped to the list so
they never interfere with typing a commit message:

| Key | Action |
| --- | --- |
| `a` | Toggle all rows |
| `c` | Focus the commit subject box |
| `o` | Open the selected file in its editor |
| `r` | Refresh |
| `j` / `k` | Move down / up |
| `?` | Show the shortcut help |

The toolbar's **Keyboard shortcuts (?)** button shows the same help.

## Related pages

- [Catalogs And Promotion](Catalogs-And-Promotion) — the publish loop these tabs sit inside
- [Editing Package Info](Editing-Package-Info)
- [Troubleshooting](Troubleshooting)
