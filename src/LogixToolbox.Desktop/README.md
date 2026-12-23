# Logix Toolbox — Windows desktop MVP

An experimental WPF front end for Rockwell Automation's `l5xplode` CLI. This is a **developer MVP**, not yet an end-user installer. Original Rockwell tooling and MIT license remain unchanged.

## Requirements

- Windows 10 or 11
- .NET 10 SDK
- Restored Rockwell dependencies (see upstream README for NuGet/SDK requirements)

## Build and run

From the **repository root** in PowerShell:

```powershell
dotnet build src/l5xplode/l5xplode.csproj -c Release
dotnet run --project src/LogixToolbox.Desktop/LogixToolbox.Desktop.csproj -c Release
```

The desktop app finds the repository by walking upward from its output directory, then runs the **already built Release** CLI via `dotnet run --no-build`. If the L5X CLI has not been built, its command will fail; build it with the first command above. The application is intentionally not standalone yet.

## MVP features

- Browse for an L5X input file and select a new folder to extract into.
- Browse for an exploded directory and rebuild it into a new L5X file.
- Validate input types and reject overwriting existing files and nonempty folders.
- Display process output and errors and allow cancellation.
- Use argument arrays, not a shell string, for paths with spaces and to prevent shell injection.

## Safety / limitations

- This is a GUI wrapper around the existing CLI, **not** a replacement parser.
- It currently requires a local source checkout and .NET SDK.
- The existing CLI may create an output folder before encountering an error; inspect partial results after failures.
- The app does not inspect or modify running controllers, nor validate a generated L5X against Studio 5000.
- Do not use output in production without validating the exported/reconstructed project.
- Encoded AOIs and dependencies have constraints documented in the upstream README. This UI intentionally does not expose `--unsafe-skip-dependency-check`.
- Never commit proprietary customer project files, secrets, or controller exports to a public GitHub repository.

## Next steps

Package the engine with the desktop executable, add operation-level tests, provide optional detailed validation, progress reporting, and an installer. ACD conversion requires separate SDK evaluation.
