using System.IO;

namespace LogixToolbox.Desktop;

internal static class PrerequisiteChecks
{
    private static string RockwellPackages =>
        @"C:\Users\Public\Documents\Studio 5000\Logix Designer SDK\dotnet";

    private static string Worker =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "LogixToolbox", "SdkWorker", "LogixToolbox.SdkWorker.exe");

    public static bool HasDotNet10Sdk()
    {
        // The application bundles its own .NET runtime. This SDK is needed only
        // to compile the optional locally licensed Rockwell SDK conversion adapter.
        var roots = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet", "sdk"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "dotnet", "sdk")
        };
        foreach (var root in roots)
        {
            try
            {
                if (Directory.Exists(root) &&
                    Directory.EnumerateDirectories(root, "10.*", SearchOption.TopDirectoryOnly).Any())
                    return true;
            }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
        }
        return false;
    }

    public static string Summary()
    {
        var packages = Directory.Exists(RockwellPackages) &&\n            Directory.EnumerateFiles(RockwellPackages, "RockwellAutomation.LogixDesigner.CSClient.*.nupkg", SearchOption.AllDirectories).Any();
        var sdk = HasDotNet10Sdk();
        var worker = File.Exists(Worker);
        return "Logix Toolbox runtime: bundled (no separate .NET installation required).\n" +
               ".NET 10 SDK for optional Rockwell worker: " + (sdk ? "detected" : "not found") + "\n" +
               "Rockwell Logix Designer SDK packages: " + (packages ? "detected" : "not found") + "\n" +
               "Local ACD conversion worker: " + (worker ? "detected" : "not configured") + "\n\n" +
               "L5X extraction and rebuilding work without these optional components.\n" +
               "ACD conversion needs the licensed SDK, a compatible Logix Designer installation, " +
               "and a locally compiled worker. File detection cannot verify SDK licensing or project compatibility.";
    }
}
