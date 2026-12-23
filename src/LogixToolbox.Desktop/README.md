# Logix Toolbox — desktop and optional Rockwell SDK integration

Logix Toolbox is a Windows desktop application that extracts and rebuilds L5X files. ACD to L5X export is available through an **optional, locally built SDK worker**.

## End-user installer

Download the latest published installer from [GitHub Releases](https://github.com/alexbooker77/ra-logix-designer-vcs-custom-tools/releases/latest). The public installer bundles the non-SDK L5X processing engine and .NET runtime and does **not** contain Rockwell's proprietary SDK. This branch adds an ACD-to-L5X interface, but **the optional worker must be installed separately on the licensed engineering PC**.

## Functions

- **Extract L5X:** uses Rockwell's L5xploderLib.
- **Build L5X:** reassembles an exploded folder into a separate L5X file.
- **ACD to L5X (SDK):** calls the locally installed SDK worker using Rockwell's C# SDK client. An installed and properly licensed Logix Designer SDK and a compatible installed version of Logix Designer are needed.
- **Legacy L5X compatibility (explicit opt-in):** extraction with missing protected-AOI dependency metadata. A warning and user confirmation precede this operation. This is *not* a solution for ACD conversion and does not guarantee AOI import order.

## Configure the optional SDK worker (no Git command needed)

Prerequisites on the engineering PC:

1. Rockwell Studio 5000 Logix Designer, including the appropriate Logix Designer SDK installation and license.
2. The SDK's local NuGet package folder (default `C:\Users\Public\Documents\Studio 5000\Logix Designer SDK\dotnet`).
3. .NET 10 **SDK** for this **one-time local SDK worker build** (the public installer itself needs no .NET SDK).

Download the project source ZIP using **Code → Download ZIP** on GitHub (no Git CLI), extract it, and run this in PowerShell from the extracted repository folder:

```powershell
.\scripts\Install-LocalSdkWorker.ps1
```

This compiles `src/LogixToolbox.SdkWorker` on that licensed PC using its local SDK packages and publishes the worker to:

```text
%LOCALAPPDATA%\LogixToolbox\SdkWorker\LogixToolbox.SdkWorker.exe
```

Restart Logix Toolbox and select **Convert ACD → L5X (Rockwell SDK)**. The status line shows whether the worker executable was detected. It cannot guarantee the SDK license or Logix Designer installation will work until you try the conversion.

**Licensing:** Do not redistribute any Rockwell SDK binaries or packages in public GitHub releases without explicit rights to do so. This optional component is for use only on the licensed local engineering workstation.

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
