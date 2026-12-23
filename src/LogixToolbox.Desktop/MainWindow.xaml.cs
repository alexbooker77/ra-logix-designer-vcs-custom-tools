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
    private bool _checkingUpdates;

    public MainWindow()
    {
        InitializeComponent();
        UpdateSdkStatus();
        ContentRendered += async (_, _) => await CheckForUpdatesCoreAsync(showNoUpdate: false);
    }

    private void CopyLog(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(LogBox.Text))
            System.Windows.Clipboard.SetText(LogBox.Text);
    }

    private void ShowPrerequisites(object sender, RoutedEventArgs e)
    {
        System.Windows.MessageBox.Show(PrerequisiteChecks.Summary(),
            "Logix Toolbox — Prerequisite checks", MessageBoxButton.OK, MessageBoxImage.Information);
        UpdateSdkStatus();
    }

    private async void CheckForUpdates(object sender, RoutedEventArgs e) =>
        await CheckForUpdatesCoreAsync(showNoUpdate: true);

    private async Task CheckForUpdatesCoreAsync(bool showNoUpdate)
    {
        if (_checkingUpdates || _running) return;
        _checkingUpdates = true;
        CheckUpdatesMenuItem.IsEnabled = false;
        UpdateStatusText.Text = "Checking GitHub Releases...";
        try
        {
            var update = await ReleaseUpdater.FindUpdateAsync();
            if (update is null)
            {
                UpdateStatusText.Text = "Up to date (v" + ReleaseUpdater.InstalledVersion.ToString(3) + ")";
                if (showNoUpdate)
                    System.Windows.MessageBox.Show("You're running the latest published Logix Toolbox release.",
                        "No update available", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            UpdateStatusText.Text = "Version " + update.Tag + " is available";
            if (_running) return;
            var decision = System.Windows.MessageBox.Show(
                "Logix Toolbox " + update.Tag + " is available.\n\n" +
                "Download the installer from the official GitHub Release, verify its SHA-256 checksum, " +
                "then run the installer?\n\n" +
                "The app will close after the installer starts. " +
                "Your existing Rockwell SDK installation and local integration worker will not be deliberately removed.",
                "Update Logix Toolbox", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
            if (decision != MessageBoxResult.Yes) return;

            UpdateStatusText.Text = "Downloading and verifying update...";
            var installer = await ReleaseUpdater.DownloadVerifiedInstallerAsync(update);
            if (_running)
            {
                UpdateStatusText.Text = "Close the active operation before applying the update.";
                return;
            }
            ReleaseUpdater.LaunchInstaller(installer);
            System.Windows.Application.Current.Shutdown();
        }
        catch (Exception ex)
        {
            UpdateStatusText.Text = "Update check/download failed";
            if (showNoUpdate)
                System.Windows.MessageBox.Show(ex.Message +
                    "\n\nYou can still download manually from the repository Releases page.",
                    "Update unavailable", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            _checkingUpdates = false;
            CheckUpdatesMenuItem.IsEnabled = !_running;
        }
    }

    private bool IsExplode => OperationBox.SelectedIndex == 0;
    private bool IsImplode => OperationBox.SelectedIndex == 1;
    private bool IsAcdToL5x => OperationBox.SelectedIndex == 2;

    private static string SdkSetupScript =>
        Path.Combine(AppContext.BaseDirectory, "sdk-setup", "Install-LocalSdkWorker.ps1");

    private void ConfigureSdk(object sender, RoutedEventArgs e)
    {
        if (!File.Exists(SdkSetupScript))
        {
            System.Windows.MessageBox.Show("SDK setup files are missing. Install the latest Logix Toolbox release.",
                "SDK setup missing", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
        var confirm = System.Windows.MessageBox.Show(
            "This will open a PowerShell window to build the optional SDK worker locally. " +
            "The licensed Rockwell Logix Designer SDK and .NET 10 SDK must already be installed. " +
            "No Rockwell SDK files are downloaded or distributed by Logix Toolbox. Continue?",
            "Configure Rockwell SDK", MessageBoxButton.YesNo, MessageBoxImage.Information, MessageBoxResult.No);
        if (confirm != MessageBoxResult.Yes) return;
        try
        {
            var start = new ProcessStartInfo("powershell.exe")
            {
                UseShellExecute = true,
                WorkingDirectory = Path.GetDirectoryName(SdkSetupScript)!
            };
            start.ArgumentList.Add("-NoProfile");
            start.ArgumentList.Add("-NoExit");
            start.ArgumentList.Add("-ExecutionPolicy");
            start.ArgumentList.Add("RemoteSigned");
            start.ArgumentList.Add("-File");
            start.ArgumentList.Add(SdkSetupScript);
            Process.Start(start);
            SdkStatusText.Text = "SDK setup window launched. When setup completes, restart Logix Toolbox.";
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show("Cannot launch SDK setup: " + ex.Message,
                "SDK setup error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static string SdkWorkerPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "LogixToolbox", "SdkWorker", "LogixToolbox.SdkWorker.exe");

    private void UpdateSdkStatus()
    {
        if (!File.Exists(SdkWorkerPath))
        {
            SdkStatusText.Text = "SDK worker not configured. Click Configure Rockwell SDK integration.";
            return;
        }
        try
        {
            var version = FileVersionInfo.GetVersionInfo(SdkWorkerPath);
            SdkStatusText.Text = version.FileMajorPart < 0 || version.FileMinorPart < 0 ||
                new Version(Math.Max(0, version.FileMajorPart), Math.Max(0, version.FileMinorPart),
                    Math.Max(0, version.FileBuildPart)) < new Version(0, 3, 2)
                ? "Older SDK worker detected. Click Configure Rockwell SDK integration to rebuild the diagnostic worker after updating the app."
                : "SDK worker detected. Rockwell SDK licensing and Studio 5000 compatibility must still be validated with an ACD conversion.";
        }
        catch (Exception)
        {
            SdkStatusText.Text = "SDK worker detected, version unknown. Click Configure Rockwell SDK integration to rebuild it.";
        }
    }

    private void OperationChanged(object sender, SelectionChangedEventArgs e)
    {
        if (InputLabel is null || OutputLabel is null || OperationHint is null
            || CompatibilityCheck is null || SdkStatusText is null || SdkSetupPanel is null) return;
        InputLabel.Text = IsExplode ? "Source L5X file" : IsImplode ? "Source exploded folder" : "Source ACD project";
        OutputLabel.Text = IsExplode ? "New destination folder" : IsAcdToL5x ? "Output folder (L5X named after source ACD)" : "New destination L5X file";
        OperationHint.Text = IsExplode
            ? "Break an L5X export into Git-friendly files. Compatibility bypass requires explicit confirmation."
            : IsImplode
                ? "Reassemble a previously extracted folder into an L5X file."
                : "Export ACD via the locally installed Rockwell SDK. Older v20-v30 projects may need an explicit upgrade of a COPY to v31+.";
        CompatibilityCheck.Visibility = IsExplode ? Visibility.Visible : Visibility.Collapsed;
        CompatibilityCheck.IsChecked = false;
        SdkSetupPanel.Visibility = IsAcdToL5x ? Visibility.Visible : Visibility.Collapsed;
        UpdateSdkStatus();
        InputPath.Text = "";
        OutputPath.Text = "";
    }

    private void BrowseInput(object sender, RoutedEventArgs e)
    {
        if (IsImplode)
        {
            using var folderDialog = new Forms.FolderBrowserDialog();
            if (folderDialog.ShowDialog() == Forms.DialogResult.OK)
            {
                InputPath.Text = folderDialog.SelectedPath;
                OutputPath.Text = folderDialog.SelectedPath.TrimEnd(Path.DirectorySeparatorChar) + "_rebuilt.L5X";
            }
            return;
        }

        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = IsAcdToL5x ? "Logix project (*.ACD)|*.ACD" : "Logix XML (*.L5X)|*.L5X"
        };
        if (dialog.ShowDialog() == true)
        {
            InputPath.Text = dialog.FileName;
            OutputPath.Text = IsExplode
                ? Path.Combine(Path.GetDirectoryName(dialog.FileName)!,
                    Path.GetFileNameWithoutExtension(dialog.FileName) + "_exploded")
                : Path.GetDirectoryName(dialog.FileName)!;
        }
    }

    private void BrowseOutput(object sender, RoutedEventArgs e)
    {
        if (IsExplode || IsAcdToL5x)
        {
            using var dialog = new Forms.FolderBrowserDialog();
            if (Directory.Exists(OutputPath.Text)) dialog.SelectedPath = OutputPath.Text;
            if (dialog.ShowDialog() == Forms.DialogResult.OK)
                OutputPath.Text = IsExplode
                    ? Path.Combine(dialog.SelectedPath,
                        Path.GetFileNameWithoutExtension(InputPath.Text.Trim()) + "_exploded")
                    : dialog.SelectedPath;
        }
        else
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Logix XML (*.L5X)|*.L5X",
                DefaultExt = ".L5X",
                AddExtension = true,
                OverwritePrompt = true
            };
            if (dialog.ShowDialog() == true)
                OutputPath.Text = dialog.FileName;
        }
    }

    private static string EnginePath =>
        Path.Combine(AppContext.BaseDirectory, "engine", "LogixToolbox.Engine.exe");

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
        CheckUpdatesMenuItem.IsEnabled = !running && !_checkingUpdates;
        CancelButton.IsEnabled = running;
        OperationBox.IsEnabled = !running;
        CompatibilityCheck.IsEnabled = !running;
        if (running) StatusText.Text = "Working…";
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
                if (Directory.Exists(output))
                    throw new InvalidOperationException("Destination folder already exists. Choose a new folder.");
                if (File.Exists(output)) throw new InvalidOperationException("A file already exists at the destination.");
            }
            else if (IsImplode)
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
            else if (IsAcdToL5x)
            {
                if (!File.Exists(input) || !Path.GetExtension(input).Equals(".ACD", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Choose an existing .ACD source project.");
                if (!Directory.Exists(output))
                    throw new InvalidOperationException("Choose an existing output folder.");
                output = Path.Combine(output, Path.GetFileNameWithoutExtension(input) + ".L5X");
                if (File.Exists(output) || Directory.Exists(output))
                    throw new InvalidOperationException("That folder already contains an L5X with the source project's name. Choose a different folder.");
            }
            if (string.Equals(input.TrimEnd('\\'), output.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Source and destination must be different.");
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(ex.Message, "Check input", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (IsExplode && CompatibilityCheck.IsChecked == true)
        {
            var reply = System.Windows.MessageBox.Show(
                "Compatibility mode ignores missing dependency information for encoded/source-protected AOIs. " +
                "This can change AOI ordering in a rebuilt L5X and lead to import errors. " +
                "Do NOT use rebuilt output without Studio 5000 validation. Continue with extraction?",
                "Unsafe compatibility mode — explicit approval required",
                MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
            if (reply != MessageBoxResult.Yes) return;
        }

        string executable = IsAcdToL5x ? SdkWorkerPath : EnginePath;
        if (!File.Exists(executable))
        {
            System.Windows.MessageBox.Show(IsAcdToL5x
                ? "The optional SDK converter is not configured. Select the ACD → L5X operation and click Configure Rockwell SDK integration. A licensed Rockwell SDK and .NET 10 SDK are required."
                : "The L5X engine was not found. Reinstall Logix Toolbox.",
                "Required converter not found", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        var start = new ProcessStartInfo(executable)
        {
            WorkingDirectory = IsAcdToL5x ? Path.GetDirectoryName(SdkWorkerPath)! : AppContext.BaseDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        start.ArgumentList.Add(IsAcdToL5x ? "acd2l5x" : IsExplode ? "explode" : "implode");
        start.ArgumentList.Add(input);
        start.ArgumentList.Add(output);
        if (IsExplode && CompatibilityCheck.IsChecked == true)
            start.ArgumentList.Add("--allow-missing-dependencies");

        LogBox.Clear();
        if (IsAcdToL5x) Log("Export file: " + output);
        Log("Starting " + (IsExplode ? "extract" : IsImplode ? "build" : "ACD to L5X SDK conversion") + "...");
        SetRunning(true);
        bool dependencyError = false;
        bool conversionSucceeded = false;
        try
        {
            using var process = new Process { StartInfo = start };
            _process = process;
            if (!process.Start()) throw new InvalidOperationException("Failed to start the conversion worker.");
            var stdout = Task.Run(async () =>
            {
                while (await process.StandardOutput.ReadLineAsync() is { } line) Log(line);
            });
            var stderr = Task.Run(async () =>
            {
                while (await process.StandardError.ReadLineAsync() is { } line)
                {
                    if (line.Contains("without the 'Dependencies' export option", StringComparison.OrdinalIgnoreCase) ||
                        line.Contains("missing dependency information", StringComparison.OrdinalIgnoreCase))
                        dependencyError = true;
                    Log("ERROR: " + line);
                }
            });
            await Task.WhenAll(stdout, stderr, process.WaitForExitAsync());
            var result = process.ExitCode;
            conversionSucceeded = result == 0;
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

        // Offer an opt-in retry only for the specific missing dependency error.
        // No silent bypass and no retry if a partial destination exists.
        if (!conversionSucceeded && dependencyError && IsExplode &&
            CompatibilityCheck.IsChecked != true && !Directory.Exists(output) && !File.Exists(output))
        {
            var retry = System.Windows.MessageBox.Show(
                "This export is missing protected-AOI dependency information. You can retry extraction " +
                "with legacy compatibility mode, but AOI order might be wrong if rebuilt. " +
                "You must verify reconstructed L5X in Studio 5000. Retry using compatibility mode?",
                "Legacy L5X compatibility available",
                MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
            if (retry == MessageBoxResult.Yes)
            {
                CompatibilityCheck.IsChecked = true;
                RunOperation(sender, e);
            }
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
