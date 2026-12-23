# Logix Toolbox — desktop and optional Rockwell SDK integration

Logix Toolbox is a Windows desktop application that extracts and rebuilds L5X files. ACD to L5X export is available through an **optional, locally built SDK worker**.

## End-user installer

Download the latest published installer from [GitHub Releases](https://github.com/alexbooker77/ra-logix-designer-vcs-custom-tools/releases/latest). The public installer bundles the non-SDK L5X processing engine and .NET runtime and does **not** contain Rockwell's proprietary SDK. The installer includes an in-app **Configure Rockwell SDK integration** action. The worker is compiled locally and requires the licensed Rockwell SDK plus .NET 10 SDK on the engineering PC.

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
