# FAQ

Questions a Windows admin arriving from Munki and MunkiAdmin actually asks.

### Is this MunkiAdmin for Windows?

That is the intent. It browses and edits a Cimian repository — pkginfo, manifests, catalogs, icons,
categories, developers — the same way MunkiAdmin does for a Munki repository. The concepts map almost
one for one; the file format is YAML instead of plists, and a handful of features differ in each
direction. [Coming From MunkiAdmin](Coming-From-MunkiAdmin) is the honest comparison, including the
gaps.

### Can it connect to a repository over HTTPS, or to a repo on a server?

No. It opens a filesystem path: local disk, a mapped drive, or a UNC share you are already
authenticated to. There is no HTTP client, no URL support, no credential store, and no repository
plugin API. For a repository that lives elsewhere, clone it with git and work on the clone — the app
has a full Git tab for the round trip.

### Does it commit to git for me?

Never. MunkiAdmin can auto-commit as a preference; Cimian Studio deliberately does not. Saving writes
the file and stops. The Git tab is where you stage, review the diff, commit and push, and package and
manifest headers show a "Modified on disk" badge so you can see what is uncommitted.

### Does it run `makecatalogs`?

Yes — Catalogs tab → **Rebuild**. It shells out to `makecatalogs.exe` with `--repo_path` set to your
repository root, resolving the binary from `%ProgramFiles%\Cimian\` or `PATH`. It is an explicit
action; nothing rebuilds automatically after a save. Only a one-line summary is shown, so for full
output run the tool in a terminal.

### Can I import a new installer from inside the app?

Yes. The Import tab drives `cimiimport.exe` — drag installers onto the Packages or Import page, set
the flags once for the whole queue, and run it. The tool copies the payload into `pkgs\`, hashes it,
and writes the pkginfo. Cimian Studio does not reimplement any of that; it drives the CLI you already
have installed. See [Import Build And Git](Import-Build-And-Git).

### Where is "New package" / "New manifest"?

There isn't one. New pkginfo files come from the Import tab. New manifests are created by putting a
YAML file into `manifests\` — it appears in the tree on the next refresh. Delete exists inside each
editor; duplicate and rename do not exist for manifests.

### Can I select twenty packages and set the category on all of them?

No. Every browser in the app is single-selection and there are no bulk operations — no bulk catalog
assignment, no bulk category change, no bulk delete. Promoting a set of packages is one edit each, or
a script over the pkginfo files followed by a rebuild.

### How do I promote a package from Testing to Production?

Tick **Production** in the package editor's Catalogs row, **Save**, then **Rebuild** in the Catalogs
tab, then commit. There is no dedicated promote command — catalog membership is a pkginfo field, and
catalogs are regenerated from pkginfo, exactly as in Munki.

### Is there an undo?

No. There is no undo stack. Revert restores from the in-memory model, which is not the same as
reloading from disk — if you need the committed state back, discard the file in the Git tab.

### I clicked another package while editing. Did I lose my changes?

No. Switching selection while dirty flushes your edits onto the in-memory object and keeps it marked
dirty. Return to it and the fields are as you left them. Nothing is on disk until you press **Save**
or **Save all (N)**.

### Will saving from the GUI mangle my hand-written pkginfo?

It will reformat it. Comments are lost, keys are rewritten in canonical order and empty values are
dropped. Keys the app has no field for are kept, although the v0.0.2 release drops them.

Check the Git diff before committing a GUI save of a file you did not author. See
[how the file is written](Pkgsinfo-Field-Reference#how-the-file-is-written).

### Does it validate that a package name in a manifest actually exists?

No. The repository's package list feeds autocomplete, and that is all it does. A typed name that
matches nothing is accepted, saved, and never flagged — the same is true of `included_manifests`
entries. Use the Find dialog or the repo-wide search to check references yourself.

### What is the Windows equivalent of a Munki `receipts` array?

There isn't one. Detection is the `installs` array with Windows-specific rule types: `msi`
(`product_code` / `upgrade_code`), `msix` (`identity_name`), `registry` (`path` + `version`), and
`file` (`path`, `version`, `md5checksum`). Put detection GUIDs on `installs[]` entries, not on the
`installer:` block — a `product_code` on `installer:` is not a detection rule and is a classic cause
of a package that reinstalls forever or reports installed forever.

### Can I write conditions like I do with NSPredicate in MunkiAdmin?

Close. Conditions are predicate-style strings in `conditional_items`, and the app has a builder with
an All / Any / None compound plus a raw-text tab for anything it cannot represent. Keypaths are
Windows facts — `hostname`, `arch`, `os_vers_major`, `domain`, `machine_type`, `joined_type`,
`ram_total_gb`, `gpu_names` and so on. The builder cannot parse mixed `AND`/`OR`, parentheses other
than a single outer `NOT (…)`, or nested `NOT`s; those open in the raw tab instead of erroring.
It also leaves there any condition it could not write back with the same meaning. Full list on
[Editing Manifests](Editing-Manifests).

### Are there keyboard shortcuts?

Only on the Git tab: `Ctrl+A` select all, `Ctrl+Shift+A` clear the selection, `Ctrl+Enter` commit,
`F5` refresh, `Space` toggle the selected row — plus lazygit-style single letters when the changes
list has focus (`a` toggle all, `c` focus the commit subject, `o` open the file, `r` refresh,
`j`/`k` navigate, `?` help). Nothing else in the app defines an accelerator. See
[Import Build And Git](Import-Build-And-Git#keyboard-shortcuts).

### Where are my settings, and what is in them?

`%LOCALAPPDATA%\Cimian Studio\settings.json` — the last repository path, the recent list, and a map of
per-feature blobs (git hooks override, `cimipkg` path and projects folder, `cimiimport` path). Nothing
is written inside the repository, and there is no cache or database. Settings → About has an **Open
settings file** button.

### Why are the release downloads unsigned?

The GitHub Actions runners have no access to a code-signing certificate, so the release workflow
explicitly strips the signing configuration before packaging. Sign the artifacts with your own
certificate before deploying them — the release notes and [Installation](Installation) carry the
commands. Unsigned builds are also blocked from launching by Defender's ASR rules on many managed
workstations.

### Does it need to run elevated?

No. The app manifest requests `asInvoker` and it never elevates. It needs write access to the
repository path and to `%LOCALAPPDATA%`, nothing more.

### Which Windows versions and architectures?

Windows 10 1809 (build 17763) or later, x64 and ARM64. Both architectures are published on every
release. The artifacts are self-contained, so no separate .NET install is needed.

### Is there a log file?

Not in this revision. Logging packages are referenced but no logger is wired up, so there is no log
and no verbosity to raise. When something a CLI does goes wrong, run that CLI from a terminal.

### Can I use it against a Munki repo?

No. The directory names are the same but the file format is not — Cimian pkginfo and manifests are
YAML, and the field set is Windows-shaped. Cimian Studio parses YAML only.

### Something is missing from the browser and no error appeared. Why?

A file whose YAML does not parse is silently dropped from the list — packages, manifests and catalogs
alike. Nothing tells you. Run `makecatalogs` from a terminal, which does report parse failures, or
check the file in a text editor. See [Troubleshooting](Troubleshooting).

### Can it clean up old package versions?

No. There is no retention or keep-N-versions tool in the GUI. Use the Cimian repository cleanup
tooling for that.
