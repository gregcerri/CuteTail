using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using LogFlowStudio.Core;

namespace LogFlowStudio.Services;

/// <summary>
/// Looks for a newer release on GitHub and installs it: the release zip is downloaded, its exe replaces this one
/// (a running exe can be renamed, though not overwritten) and the app restarts. Settings are not touched.
/// </summary>
public static class UpdateService
{
    public const string ProjectUrl = "https://github.com/gregcerri/LogFlowStudio";
    public const string ReleasesUrl = ProjectUrl + "/releases";
    private const string LatestApi = "https://api.github.com/repos/gregcerri/LogFlowStudio/releases/latest";

    public static Version Current { get; } = ReleaseInfo.Normalize(typeof(UpdateService).Assembly.GetName().Version ?? new Version(0, 0, 0));

    public static string CurrentText => $"{Current.Major}.{Current.Minor}.{Current.Build}";

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(15) };
        // Only the app's name and version: GitHub's API requires a User-Agent.
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("LogFlowStudio", CurrentText));
        return client;
    }

    private static string ExePath => Environment.ProcessPath ?? "";

    /// <summary>The latest published release, or null when GitHub cannot be reached.</summary>
    public static async Task<ReleaseInfo?> GetLatestAsync()
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, LatestApi);
            request.Headers.Accept.ParseAdd("application/vnd.github+json");
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            using var response = await Http.SendAsync(request, timeout.Token);
            if (!response.IsSuccessStatusCode)
                return null;
            return ReleaseInfo.Parse(await response.Content.ReadAsStringAsync(timeout.Token));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
        {
            return null;
        }
    }

    /// <summary>
    /// The update can be installed in place: the app runs as the single-file exe (not from a build folder),
    /// and its folder can be written.
    /// </summary>
    public static bool CanInstall(ReleaseInfo release)
    {
        // A build folder (dotnet run, Debug) has LogFlowStudio.dll next to the exe; the published single-file exe does not.
        if (release.DownloadUrl == null || ExePath.Length == 0 || File.Exists(Path.Combine(AppContext.BaseDirectory, "LogFlowStudio.dll")))
            return false;
        try
        {
            string probe = Path.Combine(Path.GetDirectoryName(ExePath)!, $".write-test-{Environment.ProcessId}");
            File.WriteAllText(probe, "");
            File.Delete(probe);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Downloads the release and puts its exe in place of this one. The new version runs at the next start.</summary>
    public static async Task InstallAsync(ReleaseInfo release, IProgress<double> progress, CancellationToken cancel)
    {
        string exe = ExePath;
        string folder = Path.GetDirectoryName(exe)!;
        string work = Path.Combine(Path.GetTempPath(), "LogFlowStudio-update");
        Directory.CreateDirectory(work);
        string zip = Path.Combine(work, ReleaseInfo.PackageName);
        try
        {
            using (var response = await Http.GetAsync(release.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, cancel))
            {
                response.EnsureSuccessStatusCode();
                long total = response.Content.Headers.ContentLength ?? release.DownloadSize;
                await using var input = await response.Content.ReadAsStreamAsync(cancel);
                await using var output = File.Create(zip);
                var buffer = new byte[1 << 16];
                long done = 0;
                int read;
                while ((read = await input.ReadAsync(buffer, cancel)) > 0)
                {
                    await output.WriteAsync(buffer.AsMemory(0, read), cancel);
                    done += read;
                    if (total > 0)
                        progress.Report(Math.Min(1, (double)done / total));
                }
            }

            if (release.Sha256 != null)
            {
                await using var stream = File.OpenRead(zip);
                string hash = Convert.ToHexStringLower(await SHA256.HashDataAsync(stream, cancel));
                if (hash != release.Sha256)
                    throw new InvalidDataException("The download is damaged (checksum mismatch). Try again later.");
            }

            string newExe = exe + ".new";
            using (var archive = ZipFile.OpenRead(zip))
            {
                foreach (var entry in archive.Entries)
                {
                    // Flat package: only the exe and the text files next to it; never a path from the zip.
                    string name = Path.GetFileName(entry.Name);
                    if (name.Equals("LogFlowStudio.exe", StringComparison.OrdinalIgnoreCase))
                        entry.ExtractToFile(newExe, overwrite: true);
                    else if (name.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
                        TryExtract(entry, Path.Combine(folder, name));
                }
            }
            if (!File.Exists(newExe))
                throw new InvalidDataException("The download does not contain LogFlowStudio.exe.");

            string old = exe + ".old";
            File.Move(exe, old, overwrite: true);
            try
            {
                File.Move(newExe, exe);
            }
            catch
            {
                File.Move(old, exe);
                throw;
            }
        }
        finally
        {
            try
            {
                File.Delete(zip);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }
    }

    private static void TryExtract(ZipArchiveEntry entry, string path)
    {
        try
        {
            entry.ExtractToFile(path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    /// <summary>Starts the (new) exe; called once this instance has saved its session.</summary>
    public static void Restart() => Process.Start(new ProcessStartInfo(ExePath) { UseShellExecute = false });

    /// <summary>Removes what an earlier update left behind (the old exe could not be deleted while it ran).</summary>
    public static void CleanUp()
    {
        if (ExePath.Length == 0)
            return;
        foreach (string leftover in new[] { ExePath + ".old", ExePath + ".new" })
        {
            try
            {
                if (File.Exists(leftover))
                    File.Delete(leftover);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }
    }
}
