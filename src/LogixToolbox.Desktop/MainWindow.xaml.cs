using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace LogixToolbox.Desktop;

public partial class MainWindow : Window
{
    private Process? _process;
    private bool _running;

    public MainWindow()
    {
        InitializeComponent();
    }

    private bool IsExplode => OperationBox.SelectedIndex != 1;

    private void OperationChanged(object sender, SelectionChangedEventArgs e)
    {
        if (InputLabel is null) return;
        InputLabel.Text = IsExplode ? "Source L5X file" : "Source exploded folder";
        OutputLabel.Text = IsExplode ? "New destination folder" : "New destination L5X file";
        OperationHint.Text = IsExplode
            ? "Break an L5X export into Git-friendly files."
            : "Reassemble a previously extracted folder into an L5X file.";
        InputPath.Text = "";
        OutputPath.Text = "";
    }

    private void BrowseInput(object sender, RoutedEventArgs e)
    {
        if (IsExplode)
        {
            var dialog = new OpenFileDialog { Filter = "Logix XML (*.L5X)|*.L5X|All files (*.*)|*.*" };
            if (dialog.ShowDialog() == true)
            {
                InputPath.Text = dialog.FileName;
                OutputPath.Text = Path.Combine(Path.GetDirectoryName(dialog.FileName)!,
                    Path.GetFileNameWithoutExtension(dialog.FileName) + "_exploded");
            }
        }
        else
        {
            using var dialog = new Forms.FolderBrowserDialog();
            if (dialog.ShowDialog() == Forms.DialogResult.OK)
            {
                InputPath.Text = dialog.SelectedPath;
                OutputPath.Text = dialog.SelectedPath.TrimEnd(Path.DirectorySeparatorChar) + "_rebuilt.L5X";
            }
        }
    }

    private void BrowseOutput(object sender, RoutedEventArgs e)
    {
        if (IsExplode)
        {
            using var dialog = new Forms.FolderBrowserDialog();
            if (dialog.ShowDialog() == Forms.DialogResult.OK)
                OutputPath.Text = Path.Combine(dialog.SelectedPath,
                    Path.GetFileNameWithoutExtension(InputPath.Text.Trim()) + "_exploded");
        }
        else
        {
            var dialog = new SaveFileDialog { Filter = "Logix XML (*.L5X)|*.L5X", DefaultExt = ".L5X",
                AddExtension = true, OverwritePrompt = true };
            if (dialog.ShowDialog() == true)
                OutputPath.Text = dialog.FileName;
        }
    }

    private static string? LocateRepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "src", "l5xplode", "l5xplode.csproj")))
                return dir.FullName;
        }
        return null;
    }

    private void Log(string line)
    {
        Dispatcher.BeginInvoke(() =>
        {
            LogBox.AppendText(line + Environment.NewLine);
            LogBox.ScrollToEnd();
        });
    }

    private void SetRunning(bool running)
    {
        _running = running;
        RunButton.IsEnabled = !running;
        CancelButton.IsEnabled = running;
        OperationBox.IsEnabled = !running;
        StatusText.Text = running ? "Working…" : "Ready";
    }

    private async void RunOperation(object sender, RoutedEventArgs e)
    {
        if (_running) return;
        string input;
        string output;
        try
        {
            input = Path.GetFullPath(InputPath.Text.Trim().Trim('"'));
            output = Path.GetFullPath(OutputPath.Text.Trim().Trim('"'));
            if (IsExplode)
            {
                if (!File.Exists(input) || !Path.GetExtension(input).Equals(".L5X", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Choose an existing .L5X source file.");
                if (Directory.Exists(output) && Directory.EnumerateFileSystemEntries(output).Any())
                    throw new InvalidOperationException("Destination folder is not empty. Choose a new folder.");
                if (File.Exists(output)) throw new InvalidOperationException("A file already exists at the destination.");
            }
            else
            {
                if (!Directory.Exists(input))
                    throw new InvalidOperationException("Choose an existing exploded directory.");
                if (!File.Exists(Path.Combine(input, "RSLogix5000Content", "export-options.yaml")))
                    throw new InvalidOperationException("The source folder does not contain RSLogix5000Content/export-options.yaml.");
                if (!Path.GetExtension(output).Equals(".L5X", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Destination file must have an .L5X extension.");
                if (File.Exists(output) || Directory.Exists(output))
                    throw new InvalidOperationException("The destination already exists. Choose a new output filename.");
            }
            if (string.Equals(input.TrimEnd('\\'), output.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Source and destination must be different.");
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Check input", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var repoRoot = LocateRepoRoot();
        if (repoRoot is null)
        {
            MessageBox.Show("Cannot find the Rockwell repository next to this development build. Run the application from its source checkout.",
                "Repository not found", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        // ArgumentList avoids shell interpolation and handles paths containing spaces.
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = repoRoot,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        start.ArgumentList.Add("run");
        start.ArgumentList.Add("--no-launch-profile");
        start.ArgumentList.Add("--no-build");
        start.ArgumentList.Add("--configuration");
        start.ArgumentList.Add("Release");
        start.ArgumentList.Add("--project");
        start.ArgumentList.Add(Path.Combine(repoRoot, "src", "l5xplode", "l5xplode.csproj"));
        start.ArgumentList.Add("--");
        start.ArgumentList.Add(IsExplode ? "explode" : "implode");
        start.ArgumentList.Add(IsExplode ? "--l5x" : "--dir");
        start.ArgumentList.Add(input);
        start.ArgumentList.Add(IsExplode ? "--dir" : "--l5x");
        start.ArgumentList.Add(output);

        LogBox.Clear();
        Log("Starting " + (IsExplode ? "extract" : "build") + "...");
        SetRunning(true);
        try
        {
            using var process = new Process { StartInfo = start };
            _process = process;
            if (!process.Start()) throw new InvalidOperationException("Failed to start dotnet.");
            var stdout = Task.Run(async () =>
            {
                while (await process.StandardOutput.ReadLineAsync() is { } line) Log(line);
            });
            var stderr = Task.Run(async () =>
            {
                while (await process.StandardError.ReadLineAsync() is { } line) Log("ERROR: " + line);
            });
            await Task.WhenAll(stdout, stderr, process.WaitForExitAsync());
            var result = process.ExitCode;
            Log(result == 0 ? "Completed successfully." : $"Operation failed (exit code {result}).");
            StatusText.Text = result == 0 ? "Completed" : "Failed";
        }
        catch (Exception ex)
        {
            Log("ERROR: " + ex.Message);
            StatusText.Text = "Failed";
        }
        finally
        {
            _process = null;
            SetRunning(false);
        }
    }

    private void CancelRun(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_process is { HasExited: false } process)
            {
                process.Kill(entireProcessTree: true);
                Log("Cancellation requested.");
            }
        }
        catch (InvalidOperationException) { }
        catch (System.ComponentModel.Win32Exception ex) { Log("Unable to cancel: " + ex.Message); }
    }
}
