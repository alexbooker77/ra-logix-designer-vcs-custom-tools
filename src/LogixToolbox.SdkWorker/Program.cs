using RockwellAutomation.LogixDesigner;
using RockwellAutomation.LogixDesigner.Logging;
using System.Reflection;

if (args.Length == 1 && args[0] == "--check")
{
    Console.WriteLine("Logix Toolbox SDK worker version: " +
        (Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "unknown"));
    Console.WriteLine("Worker present. Studio 5000 version, SDK configuration and licensing have not been verified.");
    return 0;
}

if (args.Length != 3 || !string.Equals(args[0], "acd2l5x", StringComparison.OrdinalIgnoreCase))
{
    Console.Error.WriteLine("Usage: LogixToolbox.SdkWorker acd2l5x <source.ACD> <new-destination.L5X>");
    return 2;
}

string stage = "Validating input";
try
{
    if (string.IsNullOrWhiteSpace(args[1]) || string.IsNullOrWhiteSpace(args[2]))
        throw new ArgumentException("Source and output paths must not be empty.");

    string source = Path.GetFullPath(args[1]);
    string destination = Path.GetFullPath(args[2]);

    if (!File.Exists(source) || !Path.GetExtension(source).Equals(".ACD", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Choose an existing .ACD file.");
    if (!Path.GetExtension(destination).Equals(".L5X", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Choose an .L5X destination.");
    if (File.Exists(destination) || Directory.Exists(destination))
        throw new InvalidOperationException("Destination already exists. Originals will not be overwritten.");
    if (!Directory.Exists(Path.GetDirectoryName(destination)))
        throw new DirectoryNotFoundException("The output folder does not exist.");

    Console.WriteLine("SDK worker: " + (Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "unknown"));
    Console.WriteLine("Input ACD exists: yes");
    Console.WriteLine("Input size (bytes): " + new FileInfo(source).Length);
    Console.WriteLine("Source directory exists: " + Directory.Exists(Path.GetDirectoryName(source)));
    Console.WriteLine("Output directory exists: " + Directory.Exists(Path.GetDirectoryName(destination)));
    Console.WriteLine("Rockwell SDK client assembly: " +
        typeof(LogixProject).Assembly.GetName().Name + " " +
        (typeof(LogixProject).Assembly.GetName().Version?.ToString() ?? "unknown"));
    Console.WriteLine("Note: SDK package presence does not establish compatible Studio 5000/SDK runtime configuration.");

    stage = "Opening ACD project with Rockwell SDK";
    Console.WriteLine("Stage: " + stage);
    using LogixProject project = await LogixProject.OpenLogixProjectAsync(source, new StdOutEventLogger());

    stage = "Saving L5X through Rockwell SDK";
    Console.WriteLine("Stage: " + stage);
    await project.SaveAsAsync(destination, overwrite: false);

    stage = "Checking exported file";
    if (!File.Exists(destination) || new FileInfo(destination).Length == 0)
        throw new InvalidOperationException("SDK did not produce a usable L5X output file.");

    Console.WriteLine("Created: " + destination);
    Console.WriteLine("Verify any rebuilt project offline in a compatible Studio 5000 Logix Designer installation.");
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine("SDK conversion failed during: " + stage);
    Console.Error.WriteLine("Exception type: " + ex.GetType().FullName);
    Console.Error.WriteLine("Error: " + ex.Message);

    if (ex is ArgumentNullException argNull &&
        string.Equals(argNull.ParamName, "path1", StringComparison.OrdinalIgnoreCase))
    {
        Console.Error.WriteLine("Diagnostic: Rockwell SDK or a dependency attempted to combine a null path. " +
            "The input file passed the preliminary path checks, so a missing SDK runtime/configuration path is possible. " +
            "This does NOT prove that the ACD revision is unsupported.");
    }

    Console.Error.WriteLine("Exception details (local diagnostic; may include PC paths):");
    Console.Error.WriteLine(ex.ToString());
    Console.Error.WriteLine("If the ACD is revision 20-30, compatibility with the newer SDK is not guaranteed. " +
        "Verify the installed Studio 5000 version and SDK prerequisites; only upgrade a COPY after explicit approval.");
    Console.Error.WriteLine("Logix Toolbox has not modified the source ACD or PLC firmware.");
    return 1;
}
