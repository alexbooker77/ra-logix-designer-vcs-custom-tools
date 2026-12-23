using L5xploderLib;
using L5xploderLib.Services;

if (args.Length != 3 || (args[0] != "explode" && args[0] != "implode"))
{
    Console.Error.WriteLine("Usage: LogixToolbox.Engine explode <source.L5X> <new-folder> | implode <exploded-folder> <new.L5X>");
    return 2;
}

try
{
    string input = Path.GetFullPath(args[1]);
    string output = Path.GetFullPath(args[2]);
    if (args[0] == "explode")
    {
        if (!File.Exists(input) || !Path.GetExtension(input).Equals(".L5X", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Source must be an existing .L5X file.");
        if (File.Exists(output) || Directory.Exists(output))
            throw new InvalidOperationException("Choose a new destination folder (it must not already exist).");

        var persistence = PersistenceServiceFactory.Create(
            explodedDir: output,
            options: new L5xSerializationOptions
            {
                OmitExportDate = true,
                UnsafeSkipDependencyCheck = false
            });

        using var source = File.OpenRead(input);
        L5xExploder.Explode(source, L5xDefaultConfig.DefaultConfig, persistence);
        Console.WriteLine("Extracted project into: " + output);
    }
    else
    {
        if (!Directory.Exists(input))
            throw new InvalidOperationException("Source exploded folder does not exist.");
        if (!File.Exists(Path.Combine(input, "RSLogix5000Content", "export-options.yaml")))
            throw new InvalidOperationException("Source is not a recognized exploded project.");
        if (!Path.GetExtension(output).Equals(".L5X", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Destination must end with .L5X.");
        if (File.Exists(output) || Directory.Exists(output))
            throw new InvalidOperationException("Destination file already exists.");

        var persistence = PersistenceServiceFactory.Create(
            explodedDir: input,
            options: L5xSerializationOptions.LoadFromFile(Paths.GetOptionsFilePath(input))
                     ?? L5xSerializationOptions.DefaultOptions);

        L5xImploder.Implode(output, L5xDefaultConfig.DefaultConfig, persistence);
        Console.WriteLine("Rebuilt L5X: " + output);
    }
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine("Error: " + ex.Message);
    return 1;
}
