# Installation

Cimian Studio is an admin workstation app, not a fleet agent. Install it on the machine where you
author the repository, not on managed endpoints.

## Requirements

| Item | Requirement |
| --- | --- |
| OS | Windows 10 version 1809 (build 10.0.17763) or later. This is the `SupportedOSPlatformVersion` the projects target. |
| Architecture | x64 or ARM64. Both are published per release. |
| .NET | Not required for the release artifacts — they are published self-contained (`SelfContained=true`, `WindowsAppSDKSelfContained=true`). Building from source needs the .NET 10 SDK. |
| Windows App SDK | Bundled in the artifact. Nothing to install separately. |
| Cimian CLI tools | Optional but strongly recommended. `makecatalogs.exe`, `cimiimport.exe` and `cimipkg.exe` are shelled out to by the Catalogs, Import and Build tabs. They are looked up under `%ProgramFiles%\Cimian\` and on `PATH`. |
| Repository access | Read/write on the repository path — local disk, mapped drive, or a UNC share you are already authenticated to. |

## Install methods

### MSI (recommended)

Each release publishes MSIs built by `cimipkg`:

```text
CimianStudio-x64-<version>.msi
CimianStudio-arm64-<version>.msi
```

Download the one matching your architecture from the repository's Releases page and install it:

```powershell
msiexec /i CimianStudio-x64-2026.09.03.0900.msi /qn
```

The MSI installs to `C:\Program Files\CimianStudio`, creates a Start Menu shortcut at
`Programs\Cimian\Cimian Studio.lnk`, and writes a version stamp to the registry:

```text
HKLM\SOFTWARE\Cimian\CimianStudio
    Version      REG_SZ   <version>
    InstallPath  REG_SZ   C:\Program Files\CimianStudio
```

The `Cimian` Start Menu folder and the `HKLM\SOFTWARE\Cimian` key are shared with the Cimian client
tooling, so a machine with both gets one Start Menu group and one inventory root.

An upgrade stops any running `CimianStudio.exe` first (the MSI's preinstall custom action), so close
the app or expect it to be terminated during the install.

### nupkg

The same release publishes NuGet-format packages for package managers that consume them:

```text
CimianStudio-x64-<version>.nupkg
CimianStudio-arm64-<version>.nupkg
```

### Portable zip

For a no-installer copy — running from a share, or testing a build without touching the machine's
installed state:

```text
CimianStudio-x64.zip
CimianStudio-arm64.zip
```

Extract anywhere and run `CimianStudio.exe`. No Start Menu entry, no registry stamp, and no upgrade
path — you replace the folder by hand.

### Deploying it with Cimian itself

The MSI is a normal Cimian payload. Import it with `cimiimport`, add a detection rule against the
registry stamp above, and put it in an admin-workstation manifest. Nothing about the app is special
in that regard.

## Release artifacts are unsigned

Every artifact published by the GitHub Actions release workflow is **unsigned**. Hosted runners have
no access to a code-signing certificate, so the workflow explicitly strips the `signing_certificate`
key from the package definition before calling `cimipkg`.

That matters in two ways:

- **Microsoft Defender Exploit Guard's ASR rule** "Block executable files from running unless they
  meet a prevalence, age, or trusted list criterion"
  (`01443614-cd74-433a-b99e-2ecdc07bfc25`) will refuse to start a freshly downloaded unsigned build.
- Enterprise deployment of unsigned binaries is usually against policy anyway.

Sign the payload with your organization's certificate before distributing it. Sign the binaries
first, repackage, then sign the MSI:

```powershell
$cert = "Your Certificate Name"
$timestampUrl = "http://timestamp.digicert.com"
Get-ChildItem -Recurse -Include *.exe,*.dll | ForEach-Object {
    signtool sign /fd SHA256 /tr $timestampUrl /td SHA256 /n $cert $_.FullName
}
```

```powershell
Get-ChildItem -Filter "CimianStudio-*.msi" | ForEach-Object {
    signtool sign /fd SHA256 /tr $timestampUrl /td SHA256 /n $cert $_.FullName
}
```

The repository's own `build.ps1` does this end to end for local release builds — see
[Development](Development).

## Verify the install

Check the registry stamp:

```powershell
Get-ItemProperty HKLM:\SOFTWARE\Cimian\CimianStudio
```

Check the binary is where the postinstall expects it:

```powershell
Test-Path 'C:\Program Files\CimianStudio\CimianStudio.exe'
```

Then launch it from the Start Menu ("Cimian Studio") and confirm the welcome screen offers to open a
repository. First run creates nothing until you open a repo.

## Uninstall

Through Windows Settings > Apps, or:

```powershell
msiexec /x CimianStudio-x64-<version>.msi /qn
```

The uninstall custom action stops the running app, removes the Start Menu shortcut (and prunes the
`Cimian` folder if it is then empty), and deletes `HKLM\SOFTWARE\Cimian\CimianStudio`. It leaves the
shared `HKLM\SOFTWARE\Cimian` key alone because the Cimian client tools own it.

Uninstalling does **not** remove your user settings. Delete them by hand if you want a clean slate:

```powershell
Remove-Item "$env:LOCALAPPDATA\Cimian Studio" -Recurse
```

Nothing in your repository is touched by an uninstall — the app stores no state inside the repo.

## Next

- [Getting Started](Getting-Started) — connect to a repo and make a first edit
- [Development](Development) — build from source
