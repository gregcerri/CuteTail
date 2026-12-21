using System.Text.Json;
using System.Text.Json.Serialization;

namespace CuteTail.Core;

public enum ThemeChoice
{
    Dark,
    Light,
    System,
}

public sealed class OpenTabState
{
    public string Path { get; set; } = "";
    public bool IsSeries { get; set; }

    /// <summary>All the logs of a timeline tab (merged view of several devices); null for a single log.</summary>
    public List<string>? Paths { get; set; }

    public FilterSpec? Filter { get; set; }
}

public sealed class FilterPreset
{
    public string Name { get; set; } = "";
    public FilterSpec Filter { get; set; } = new();
}

public sealed class WindowPlacement
{
    public double Left { get; set; } = double.NaN;
    public double Top { get; set; } = double.NaN;
    public double Width { get; set; } = 1400;
    public double Height { get; set; } = 860;
    public bool Maximized { get; set; }
}

public sealed class AppSettings
{
    public ThemeChoice Theme { get; set; } = ThemeChoice.Dark;
    /// <summary>The folder with one sub-folder per device; empty until the user chooses it.</summary>
    public string LogRoot { get; set; } = "";
    public int InitialLoadMB { get; set; } = 20;
    public int MaxLines { get; set; } = 2_000_000;
    public int PollIntervalMs { get; set; } = 250;
    public string FontFamily { get; set; } = "Cascadia Mono, Consolas";
    public double FontSize { get; set; } = 12.5;
    public bool FadeInNewLines { get; set; } = true;

    /// <summary>Line height as a multiple of the font size: 1.3 compact, 1.55 normal, 1.8 comfortable.</summary>
    public double RowSpacing { get; set; } = 1.55;

    public bool ShowFilterBar { get; set; } = true;

    /// <summary>Show the SSH buttons (terminal on the device of a log).</summary>
    public bool SshEnabled { get; set; } = true;
    public string SshUser { get; set; } = "root";
    public int SshPort { get; set; } = 22;

    /// <summary>The SSH password, encrypted for the Windows user (DPAPI, base64). Empty: typed in the terminal.</summary>
    public string SshPasswordProtected { get; set; } = "";

    /// <summary>Height of the terminal panel at the bottom of the window.</summary>
    public double TerminalHeight { get; set; } = 280;

    /// <summary>Columns view (aligned time, level, thread, source) instead of the raw lines: on at first start.</summary>
    public bool ColumnsMode { get; set; } = true;

    /// <summary>Widths (characters) of the Time, Level, Thread and Source columns.</summary>
    public string ColumnWidths { get; set; } = "15,5,9,34";
    public bool WordWrap { get; set; }
    public bool ShowBrowser { get; set; } = true;
    public double BrowserWidth { get; set; } = 290;
    public bool AlwaysOnTop { get; set; }
    public bool RestoreSession { get; set; } = true;

    /// <summary>Ping the devices (folders named after an address) to show whether each one is reachable.</summary>
    public bool PingDevices { get; set; } = true;

    /// <summary>Ask GitHub, at most once a day, whether a newer version is out.</summary>
    public bool CheckForUpdates { get; set; } = true;
    public DateTime LastUpdateCheck { get; set; }

    /// <summary>The version that ran last (e.g. "1.2.1"): when it changes, the app shows what is new.</summary>
    public string LastRunVersion { get; set; } = "";

    /// <summary>No settings file was there: a first start, with nothing to compare against.</summary>
    [JsonIgnore]
    public bool IsFirstStart { get; set; }
    public WindowPlacement Window { get; set; } = new();
    public List<HighlightRule> HighlightRules { get; set; } = HighlightRule.Defaults();
    public List<AlertRule> AlertRules { get; set; } = AlertRule.Defaults();
    public bool AlertsMuted { get; set; }
    public List<FilterPreset> FilterPresets { get; set; } = [];
    public List<string> RecentFiles { get; set; } = [];

    /// <summary>When each device folder was last used (a log in it opened or viewed); orders the Devices panel.</summary>
    public Dictionary<string, DateTime> DeviceLastUsed { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public List<OpenTabState> OpenTabs { get; set; } = [];
    public int SelectedTab { get; set; }

    public void MarkDeviceUsed(string folder) => DeviceLastUsed[folder] = DateTime.Now;

    public void AddRecent(string path)
    {
        RecentFiles.RemoveAll(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase));
        RecentFiles.Insert(0, path);
        if (RecentFiles.Count > 15)
            RecentFiles.RemoveRange(15, RecentFiles.Count - 15);
    }
}

public static class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>%AppData%\CuteTail\settings.json, or the file named by the CUTETAIL_SETTINGS environment variable.</summary>
    public static string DefaultPath { get; } =
        Environment.GetEnvironmentVariable("CUTETAIL_SETTINGS") is { Length: > 0 } custom
            ? custom
            : System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CuteTail", "settings.json");

    public static AppSettings Load(string? path = null)
    {
        if (path == null)
        {
            path = DefaultPath;
            ImportFromPreviousName(path);
        }
        try
        {
            if (File.Exists(path))
            {
                var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), JsonOptions) ?? new AppSettings();
                // JSON gives a case-sensitive dictionary; folder paths on Windows are not.
                settings.DeviceLastUsed = new(settings.DeviceLastUsed ?? [], StringComparer.OrdinalIgnoreCase);
                return settings;
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            // A broken settings file must not stop the app; start from defaults.
            return new AppSettings();
        }
        return new AppSettings { IsFirstStart = true };
    }

    /// <summary>The app's earlier names, newest first: their settings folders under %AppData%.</summary>
    private static readonly string[] PreviousNames = ["LogFlowStudio", "SnakeTailAI"];

    /// <summary>
    /// The app had other names before: on the first start after a rename, carry the newest of their settings over
    /// (tabs, rules, alerts, SSH password) instead of starting from scratch.
    /// </summary>
    private static void ImportFromPreviousName(string path)
    {
        if (File.Exists(path) || Environment.GetEnvironmentVariable("CUTETAIL_SETTINGS") is { Length: > 0 })
            return;
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        try
        {
            string? previous = PreviousNames
                .Select(name => System.IO.Path.Combine(appData, name, "settings.json"))
                .FirstOrDefault(File.Exists);
            if (previous == null)
                return;
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
            File.Copy(previous, path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    public static void Save(AppSettings settings, string? path = null)
    {
        path ??= DefaultPath;
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(settings, JsonOptions));
            File.Move(tmp, path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }
}
