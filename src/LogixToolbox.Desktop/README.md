# Logix Toolbox — Windows installer MVP

A WPF desktop front end for Rockwell Automation's L5X extraction/rebuild library, distributed as a self-contained Windows x64 installer. Rockwell's original source code and MIT license remain in the fork.

## Installing (no Git or SDK required)

Go to the GitHub **Actions** tab of this repository, open **Build Windows installer**, select a successful run, then download the `LogixToolbox-Setup-win-x64` artifact. Unzip the artifact and run `LogixToolbox-Setup-win-x64.exe`.

The installer installs per user, creates a Start menu shortcut, and optionally a desktop shortcut. It bundles .NET 10 with both executables. It does not require Studio 5000 for plain L5X extraction/rebuild.

**Until the workflow reports a successful run, no installer has been verified.** Windows SmartScreen may warn about this unsigned early build. Only run software from a repository and build you trust.

## MVP features

- Extract `.L5X` files into Rockwell's Git-friendly exploded layout.
- Rebuild an exploded directory into a new `.L5X` file.
- Browse for file and folder inputs / destinations.
- View errors and operation log, and cancel the processing subprocess.
- Refuse to overwrite existing destination paths.
- Preserve encoded-AOI dependency checks (no unsafe bypass).

## Packaging for maintainers

The GitHub Actions workflow `.github/workflows/build-logix-toolbox-installer.yml` publishes two self-contained applications using .NET 10, then invokes Inno Setup:

- `src/LogixToolbox.Desktop`: WPF UI, shipped as `LogixToolbox.exe`.
- `src/LogixToolbox.Engine`: console worker, shipped at `engine/LogixToolbox.Engine.exe`, directly referencing `src/L5xploderLib`.

The engine deliberately avoids the `L5xCommands` project and its Logix Designer SDK dependency. It does not provide ACD conversions.

Push changes to the feature branch / update its pull request to trigger an installer workflow. You can also launch the workflow manually from Actions once available.

## Important limitations

- Not yet validated on real controller projects, or against Studio 5000.
- Never load reconstructed content into production without checking it in Logix Designer and following your change-control procedures.
- A failed conversion can leave a partial output folder; inspect and delete it before retrying.
- Source-protected AOIs and dependency ordering carry the upstream documented caveats.
- This build is unsigned. It does not include automatic updates.
- ACD conversions remain out of scope and would need licensed Rockwell SDK prerequisites.
- Do not put customer controller exports or proprietary projects into a public repository.

## Local build (developers)

Install .NET 10 SDK on Windows and run:

```powershell
dotnet run --project src/LogixToolbox.Desktop/LogixToolbox.Desktop.csproj -c Release
```

For local *published* operation, publish the engine into the UI output's `engine` subfolder (the GitHub Actions pipeline performs this automatically).
