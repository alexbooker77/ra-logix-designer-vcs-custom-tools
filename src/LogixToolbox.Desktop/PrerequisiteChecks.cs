using System.Diagnostics;
using System.IO;

namespace LogixToolbox.Desktop;

internal static class PrerequisiteChecks
{
    private const string PackagePrefix = "RockwellAutomation.LogixDesigner.CSClient.";
    private static readonly string RockwellPackages =
        @"C:\Users\Public\Documents\Studio 5000\Logix Designer SDK\dotnet";

    private static readonly string Worker =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "LogixToolbox", "SdkWorker", "LogixToolbox.SdkWorker.exe");

    private static IEnumerable<string> InstalledDotNetSdkVersions()
    {
        var roots = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet", "sdk"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "dotnet", "sdk")
        };
        foreach (var root in roots.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            string[] folders;
            try { folders = Directory.Exists(root) ? Directory.GetDirectories(root) : []; }
            catch (IOException) { continue; }
            catch (UnauthorizedAccessException) { continue; }
            foreach (var folder in folders)
            {
                var version = Path.GetFileName(folder);
                if (version.StartsWith("10.", StringComparison.OrdinalIgnoreCase))
                    yield return version;
            }
        }
    }

    public static bool HasDotNet10Sdk() => InstalledDotNetSdkVersions().Any();

    private static IEnumerable<string> RockwellPackageVersions()
    {
        if (!Directory.Exists(RockwellPackages)) yield break;
        string[] files;
        try
        {
            files = Directory.GetFiles(RockwellPackages,
                "RockwellAutomation.LogixDesigner.CSClient.*.nupkg", SearchOption.AllDirectories);
        }
        catch (IOException) { yield break; }
        catch (UnauthorizedAccessException) { yield break; }

        foreach (var file in files)
        {
            var name = Path.GetFileName(file);
            if (name.StartsWith(PackagePrefix, StringComparison.OrdinalIgnoreCase) &&
                name.EndsWith(".nupkg", StringComparison.OrdinalIgnoreCase))
                yield return name.Substring(PackagePrefix.Length, name.Length - PackagePrefix.Length - ".nupkg".Length);
        }
    }

    private static string WorkerVersion()
    {
        if (!File.Exists(Worker)) return "not configured";
        try
        {
            var info = FileVersionInfo.GetVersionInfo(Worker);
            if (info.FileMajorPart >= 0 && info.FileMinorPart >= 0 && info.FileBuildPart >= 0)
                return $"{info.FileMajorPart}.{info.FileMinorPart}.{info.FileBuildPart} (local worker)";
            return info.FileVersion ?? "installed, version unknown";
        }
        catch (IOException) { return "installed, version unreadable"; }
        catch (System.ComponentModel.Win32Exception) { return "installed, version unreadable"; }
    }

    public static string Summary()
    {
        var sdkVersions = InstalledDotNetSdkVersions().Distinct().OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray();
        var rockwellVersions = RockwellPackageVersions().Distinct().OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray();

        return "Logix Toolbox .NET runtime: " + Environment.Version + " (bundled with the app)\n" +
               ".NET 10 SDK installed: " + (sdkVersions.Length == 0 ? "not detected" : string.Join(", ", sdkVersions)) + "\n" +
               "Rockwell Logix Designer C# SDK client package: " +
                   (rockwellVersions.Length == 0 ? "not detected" : string.Join(", ", rockwellVersions)) + "\n" +
               "ACD conversion worker: " + WorkerVersion() + "\n\n" +
               "Rockwell SDK package location checked: " + RockwellPackages + "\n" +
               "The Rockwell package version above is the NuGet CSClient version, not a verified Studio 5000 installation version.\n" +
               "These checks do not verify licenses or Logix Designer project revision compatibility.\n" +
               "L5X extraction and rebuilding work without the optional SDK components.";
    }
}
