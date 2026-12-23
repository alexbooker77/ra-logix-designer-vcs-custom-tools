using RockwellAutomation.LogixDesigner;
using RockwellAutomation.LogixDesigner.Logging;

if (args.Length == 1 && args[0] == "--check")
{
    Console.WriteLine("SDK worker is available. A supported licensed Logix Designer SDK and Logix Designer must also be installed.");
    return 0;
}

if (args.Length != 3 || !string.Equals(args[0], "acd2l5x", StringComparison.OrdinalIgnoreCase))
{
    Console.Error.WriteLine("Usage: LogixToolbox.SdkWorker acd2l5x <source.ACD> <new-destination.L5X>");
    return 2;
}

try
{
    string source = Path.GetFullPath(args[1]);
    string destination = Path.GetFullPath(args[2]);
    if (!File.Exists(source) || !Path.GetExtension(source).Equals(".ACD", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Choose an existing .ACD file.");
    if (!Path.GetExtension(destination).Equals(".L5X", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Choose an .L5X destination.");
    if (File.Exists(destination) || Directory.Exists(destination))
        throw new InvalidOperationException("Destination already exists. Originals will not be overwritten.");
    if (!Directory.Exists(Path.GetDirectoryName(destination)!))
        throw new DirectoryNotFoundException("The output folder does not exist.");

    Console.WriteLine("Opening ACD with the licensed Rockwell Logix Designer SDK...");
    Console.WriteLine("SDK conversions require compatible installed Logix Designer versions.");
    using var project = await LogixProject.OpenLogixProjectAsync(source, new StdOutEventLogger());
    Console.WriteLine("Exporting detailed L5X (includes additional references and dependency context where supported)...");
    await project.SaveAsAsync(destination, false, true);
    if (!File.Exists(destination) || new FileInfo(destination).Length == 0)
        throw new InvalidOperationException("SDK did not produce a usable L5X output file.");
    Console.WriteLine("Created: " + destination);
    Console.WriteLine("Check the exported L5X and verify any future reconstructed controller project in Studio 5000.");
    return 0;
}
catch (Exception e)
{
    Console.Error.WriteLine("SDK conversion failed: " + e.Message);
    Console.Error.WriteLine("If this is a v20-v30 project, the SDK cannot preserve its original revision: " +
        "an explicit upgrade of a COPY to a supported v31+ version may be needed.");
    Console.Error.WriteLine("This tool never automatically upgrades the source ACD or changes PLC firmware.");
    return 1;
}
