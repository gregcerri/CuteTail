using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using CuteTail.Core;

namespace CuteTail.Services;

/// <summary>
/// Looks for a newer release on GitHub and installs it: the release zip is downloaded and its exe is put next to this
/// one (CuteTail.exe.new). When the app has saved its session and closed, <see cref="FinishAndRestart"/> swaps the two
/// (a running exe can be renamed, though not overwritten) and starts the new one. Settings are not touched.
/// </summary>
public static class UpdateService
{
    public const string ProjectUrl = "https://github.com/gregcerri/CuteTail";
    public const string ReleasesUrl = ProjectUrl + "/releases";
    private const string LatestApi = "https://api.github.com/repos/gregcerri/CuteTail/releases/latest";

    public static Version Current { get; } = ReleaseInfo.Normalize(typeof(UpdateService).Assembly.GetName().Version ?? new Version(0, 0, 0));

    public static string CurrentText => $"{Current.Major}.{Current.Minor}.{Current.Build}";

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(15) };
        // Only the app's name and version: GitHub's API requires a User-Agent.
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("CuteTail", CurrentText));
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
        // A build folder (dotnet run, Debug) has CuteTail.dll next to the exe; the published single-file exe does not.
        if (release.DownloadUrl == null || ExePath.Length == 0 || File.Exists(Path.Combine(AppContext.BaseDirectory, "CuteTail.dll")))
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

    /// <summary>
    /// Downloads the release, checks it and puts its exe next to this one as CuteTail.exe.new.
    /// This exe stays in place until <see cref="FinishAndRestart"/>.
    /// </summary>
    public static async Task InstallAsync(ReleaseInfo release, IProgress<double> progress, CancellationToken cancel)
    {
        string exe = ExePath;
        string folder = Path.GetDirectoryName(exe)!;
        string work = Path.Combine(Path.GetTempPath(), "CuteTail-update");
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
                    if (name.Equals("CuteTail.exe", StringComparison.OrdinalIgnoreCase))
                        entry.ExtractToFile(newExe, overwrite: true);
                    else if (name.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
                        TryExtract(entry, Path.Combine(folder, name));
                }
            }
            if (!File.Exists(newExe))
                throw new InvalidDataException("The download does not contain CuteTail.exe.");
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

    /// <summary>
    /// Puts the downloaded exe in place of this one, starts it and ends this process. Called last, once the session is
    /// saved and the window closed.
    /// The order matters: a single-file app reads some of its .NET libraries from its own exe only when they are first
    /// needed. Once the new exe is in place, a library read from it would not match this version (.NET then stops the
    /// process), so after the swap this instance only starts the new one and exits.
    /// If the swap fails, the old exe stays and nothing changes.
    /// </summary>
    public static void FinishAndRestart()
    {
        string exe = ExePath;
        string newExe = exe + ".new";
        string old = exe + ".old";
        if (exe.Length == 0 || !File.Exists(newExe))
            return;

        // Load what starting a process needs while the old exe is still in place.
        using (Process.GetCurrentProcess())
        {
        }
        var start = new ProcessStartInfo(exe) { UseShellExecute = false };
        try
        {
            File.Move(exe, old, overwrite: true);
        }
        catch (Exception)
        {
            return;
        }
        try
        {
            File.Move(newExe, exe);
        }
        catch (Exception)
        {
            File.Move(old, exe);
            return;
        }
        try
        {
            Process.Start(start)?.Dispose();
        }
        catch (Exception)
        {
            // The new exe is in place; it runs at the next start.
        }
        Environment.Exit(0);
    }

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
