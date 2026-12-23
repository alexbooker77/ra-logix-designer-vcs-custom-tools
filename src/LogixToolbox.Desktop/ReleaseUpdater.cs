using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

namespace LogixToolbox.Desktop;

// Only use the official releases for this exact GitHub repository.
// The installer must have a SHA-256 digest in the release's SHA256SUMS.txt asset.
internal static class ReleaseUpdater
{
    private const string Repository = "alexbooker77/ra-logix-designer-vcs-custom-tools";
    private const string SetupName = "LogixToolbox-Setup-win-x64.exe";
    private const string ChecksumName = "SHA256SUMS.txt";
    private const long MaximumInstallerSize = 250L * 1024 * 1024;
    private static readonly Uri LatestReleaseUri =
        new("https://api.github.com/repos/" + Repository + "/releases/latest");

    public sealed record UpdateInfo(Version Version, string Tag, Uri InstallerUrl, Uri ChecksumUrl);

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(8) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("LogixToolbox-Windows-Updater");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    }

    public static Version InstalledVersion =>
        Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0);

    public static async Task<UpdateInfo?> FindUpdateAsync(CancellationToken token = default)
    {
        using var client = CreateClient();
        using var response = await client.GetAsync(LatestReleaseUri, token);
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(token));
        var root = json.RootElement;
        if (root.GetProperty("draft").GetBoolean() || root.GetProperty("prerelease").GetBoolean())
            return null;

        var tag = root.GetProperty("tag_name").GetString() ?? "";
        if (!tag.StartsWith("v", StringComparison.Ordinal) ||
            !Version.TryParse(tag[1..], out var version) || version is null ||
            version <= InstalledVersion)
            return null;

        Uri? installer = null;
        Uri? checksum = null;
        foreach (var asset in root.GetProperty("assets").EnumerateArray())
        {
            var name = asset.GetProperty("name").GetString();
            var raw = asset.GetProperty("browser_download_url").GetString();
            if (!Uri.TryCreate(raw, UriKind.Absolute, out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps || uri.Host != "github.com")
                continue;

            var expected = "/" + Repository + "/releases/download/" + tag + "/" + name;
            if (!string.Equals(uri.AbsolutePath, expected, StringComparison.Ordinal))
                continue;
            if (name == SetupName) installer = uri;
            if (name == ChecksumName) checksum = uri;
        }
        if (installer is null || checksum is null)
            throw new InvalidOperationException("The newest GitHub release lacks a verified Windows installer or checksum.");

        return new UpdateInfo(version, tag, installer, checksum);
    }

    public static async Task<string> DownloadVerifiedInstallerAsync(
        UpdateInfo update, CancellationToken token = default)
    {
        // Stage in a unique private temp directory; never overwrite app files directly.
        var directory = Path.Combine(Path.GetTempPath(), "LogixToolbox-Update-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var destination = Path.Combine(directory, SetupName);
        try
        {
            using var client = CreateClient();
            var sums = await client.GetStringAsync(update.ChecksumUrl, token);
            string? expectedHash = null;
            foreach (var line in sums.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = line.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2 &&
                    parts[1].TrimStart('*') == SetupName &&
                    parts[0].Length == 64 &&
                    parts[0].All(Uri.IsHexDigit))
                {
                    expectedHash = parts[0].ToLowerInvariant();
                    break;
                }
            }
            if (expectedHash is null)
                throw new InvalidOperationException("Installer SHA-256 checksum was not present or was malformed.");

            using var response = await client.GetAsync(update.InstallerUrl, HttpCompletionOption.ResponseHeadersRead, token);
            response.EnsureSuccessStatusCode();
            if (response.Content.Headers.ContentLength is > MaximumInstallerSize)
                throw new InvalidOperationException("Installer exceeds the maximum permitted update size.");

            await using (var input = await response.Content.ReadAsStreamAsync(token))
            await using (var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                var buffer = new byte[1024 * 128];
                long total = 0;
                int read;
                while ((read = await input.ReadAsync(buffer, token)) != 0)
                {
                    total += read;
                    if (total > MaximumInstallerSize)
                        throw new InvalidOperationException("Installer exceeds the maximum permitted update size.");
                    await output.WriteAsync(buffer.AsMemory(0, read), token);
                }
            }
            await using var verify = File.OpenRead(destination);
            var actualHash = Convert.ToHexString(await SHA256.HashDataAsync(verify, token)).ToLowerInvariant();
            if (!string.Equals(actualHash, expectedHash, StringComparison.Ordinal))
                throw new InvalidOperationException("Downloaded installer failed SHA-256 verification. No update was started.");

            return destination;
        }
        catch
        {
            try { Directory.Delete(directory, recursive: true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            throw;
        }
    }

    public static void LaunchInstaller(string verifiedInstallerPath)
    {
        var info = new ProcessStartInfo(verifiedInstallerPath)
        {
            UseShellExecute = true,
            WorkingDirectory = Path.GetDirectoryName(verifiedInstallerPath)!
        };
        if (Process.Start(info) is null)
            throw new InvalidOperationException("Windows could not launch the downloaded installer.");
    }
}
