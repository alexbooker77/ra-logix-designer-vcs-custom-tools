# Logix Toolbox — desktop and optional Rockwell SDK integration

Logix Toolbox is a Windows desktop application that extracts and rebuilds L5X files. ACD to L5X export is available through an **optional, locally built SDK worker**.

## End-user installer

Download the latest published installer from [GitHub Releases](https://github.com/alexbooker77/ra-logix-designer-vcs-custom-tools/releases/latest). The public installer bundles the non-SDK L5X processing engine and .NET runtime and does **not** contain Rockwell's proprietary SDK. The installer includes an in-app **Configure Rockwell SDK integration** action. The worker is compiled locally and requires the licensed Rockwell SDK plus .NET 10 SDK on the engineering PC.

## SDK diagnostics (v0.3.2)

ACD conversion errors now identify whether failure occurred while opening the ACD or saving the L5X, show the underlying exception type and stack trace, and flag the common `ArgumentNullException (path1)` without falsely labeling it an unsupported project revision. Stack traces may include local file paths, so remove customer paths before sharing logs. SDK worker launches from its own directory.

**After updating Logix Toolbox, run Configure Rockwell SDK integration again** to rebuild the optional locally compiled worker. The app now indicates when that worker is an old version. A new installer alone does not replace the locally built worker; Rockwell's licensed SDK must still be installed.

## SDK setup fix (v0.3.1)\n\nFixes NU1301 caused by repeated NuGet `--source` switches: setup now verifies that the Rockwell C# SDK client `.nupkg` exists and builds using a temporary, explicit `NuGet.Config` with the local Rockwell package directory and nuget.org. The script does not change system-wide NuGet sources. The app updates to v0.3.1 through the existing updater.\n\n## Compact desktop UI and detailed version report (v0.3.3)

Utilities now live under **Tools → Check for updates**, **Tools → Check prerequisites and versions**, and **Tools → Copy operation log**. The old safety banner is removed to reserve more height for a resizable operation log. The log also has a **Copy log** button.

For **ACD → L5X**, browse for an input ACD and select an **output folder** (not a new output filename). The program writes `<source-project-name>.L5X` inside that folder, and refuses to overwrite an existing output. Other L5X folder-extract/build workflows retain their destination behavior.

The prerequisite window reports the **bundled .NET runtime version**, installed **.NET 10 SDK versions**, **RockwellAutomation.LogixDesigner.CSClient NuGet package versions**, and **local ACD worker executable version**. Rockwell's C# SDK package version is not the same as the installed Studio 5000 Logix Designer major revision; actual license/version compatibility is not inferred from these file checks.

## Installation prerequisites and updates

The Windows setup wizard checks the following before installation:

- **Windows x64:** required for the app.
- **.NET runtime:** already bundled with the self-contained app; users do not need to install it separately.
- **.NET 10 SDK:** optional, required only to compile the Rockwell SDK conversion worker locally.
- **Rockwell Logix Designer SDK packages:** optional, checked at the standard SDK package directory.
- **Local SDK worker:** optional, checked in the current user's local app data folder.

Missing optional items do **not** prevent ordinary L5X extraction/rebuilding from installing. These are filesystem checks only: detection does not prove Rockwell licensing, a supported Logix Designer version, or compatibility of a controller project.

### In-app updater

Version 0.3 and later checks the latest published GitHub Release at startup and provides a **Check for updates** button. It asks before downloading or installing. It downloads the published installer to a temporary folder, verifies its SHA-256 digest against the release's SHA256SUMS.txt, launches setup, and closes Logix Toolbox. A failed download or checksum mismatch does not install anything. The setup upgrades the existing per-user installation. Rockwell SDK packages are not bundled or modified; the local worker is installed separately from the app.

Windows SmartScreen may display a warning because the installer remains unsigned. The updater requires access to GitHub Releases; the L5X tools remain usable offline.

## Functions

- **Extract L5X:** uses Rockwell's L5xploderLib.
- **Build L5X:** reassembles an exploded folder into a separate L5X file.
- **ACD to L5X (SDK):** calls the locally installed SDK worker using Rockwell's C# SDK client. An installed and properly licensed Logix Designer SDK and a compatible installed version of Logix Designer are needed.
- **Legacy L5X compatibility (explicit opt-in):** extraction with missing protected-AOI dependency metadata. A warning and user confirmation precede this operation. This is *not* a solution for ACD conversion and does not guarantee AOI import order.

## Configure the optional SDK worker from the installed app

The public installer contains the SDK worker's source code and a local setup script, **not Rockwell proprietary SDK binaries**. You do **not** need Git, a clone, or a source ZIP.

1. Install the licensed Rockwell Logix Designer SDK and compatible Studio 5000 Logix Designer version on the engineering PC.
2. Install the **.NET 10 SDK** once on that PC for compiling the optional local worker. This is separate from the .NET runtime already bundled with Logix Toolbox.
3. Install Logix Toolbox from the Release installer.
4. Open Logix Toolbox, choose **Convert ACD → L5X (Rockwell SDK)**, then click **Configure Rockwell SDK integration...**.
5. The app opens PowerShell to compile the integration worker using the locally installed Rockwell SDK package source, by default at `C:\Users\Public\Documents\Studio 5000\Logix Designer SDK\dotnet`.
6. Read any setup errors in that PowerShell window. After successful setup, restart Logix Toolbox. A worker's presence does not guarantee the SDK license/version is compatible until an ACD conversion succeeds.

No Rockwell SDK packages are uploaded to GitHub. The generated worker stays in `%LOCALAPPDATA%\LogixToolbox\SdkWorker`.

## Compatibility limits

- **v31+**: SDK conversion is designed for supported local Studio 5000 revisions. Verify each revision/SDK combination.
- **v20–v30 ACD**: Rockwell's newer SDK may require upgrading a **copy** of the project to a supported v31+ revision before export. This feature does not automatically upgrade a project, and it cannot preserve the original v30 ACD revision through a newer SDK.
- **v20–v30 L5X**: the optional legacy compatibility checkbox can extract exports that lack protected-AOI dependency metadata. AOI ordering is not guaranteed; verify rebuilds.
- No PLC firmware changes, online operations, or controller downloads are performed by the desktop app.
- Files are never overwritten. An operation that fails may leave partially generated output. Remove or inspect partial results before retrying.

## Security and testing

- Original ACD/L5X input files are not modified.
- The SDK operation runs as a separate process so the user can cancel it.
- Conversion errors are shown in the operation log.
- Reconstructed projects and SDK exports must be validated against representative project files in Studio 5000 prior to use.
- The GUI worker build can be tested by public CI without SDK dependencies; the SDK worker requires a *separate* test on a licensed workstation.
- Do not upload proprietary project files to a public GitHub repository.
