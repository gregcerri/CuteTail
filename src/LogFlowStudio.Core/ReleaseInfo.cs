using System.Text.Json;

namespace LogFlowStudio.Core;

/// <summary>A published release of the app, as read from the GitHub "latest release" API.</summary>
public sealed record ReleaseInfo(Version Version, string PageUrl, string? DownloadUrl, long DownloadSize, string? Sha256)
{
    /// <summary>The release asset that holds the self-contained app.</summary>
    public const string PackageName = "LogFlowStudio-win-x64.zip";

    public string VersionText => $"{Version.Major}.{Version.Minor}.{Version.Build}";

    public bool IsNewerThan(Version current) => Version > Normalize(current);

    /// <summary>Major.Minor.Build: "1.0.1" and the assembly's 1.0.1.0 must compare as equal.</summary>
    public static Version Normalize(Version v) => new(v.Major, v.Minor, Math.Max(v.Build, 0));

    /// <summary>"v1.2.3" or "1.2.3"; null for anything else.</summary>
    public static Version? ParseVersion(string? tag)
    {
        if (string.IsNullOrWhiteSpace(tag))
            return null;
        string text = tag.Trim().TrimStart('v', 'V');
        return Version.TryParse(text, out var version) ? Normalize(version) : null;
    }

    /// <summary>Reads the JSON of GitHub's releases/latest; null when it is not a usable release.</summary>
    public static ReleaseInfo? Parse(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return null;
            if (root.TryGetProperty("draft", out var draft) && draft.ValueKind == JsonValueKind.True)
                return null;
            if (root.TryGetProperty("prerelease", out var pre) && pre.ValueKind == JsonValueKind.True)
                return null;
            var version = ParseVersion(GetString(root, "tag_name"));
            string? page = GetString(root, "html_url");
            if (version == null || page == null)
                return null;

            string? url = null, sha = null;
            long size = 0;
            if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
            {
                foreach (var asset in assets.EnumerateArray())
                {
                    if (!string.Equals(GetString(asset, "name"), PackageName, StringComparison.OrdinalIgnoreCase))
                        continue;
                    url = GetString(asset, "browser_download_url");
                    if (asset.TryGetProperty("size", out var s) && s.TryGetInt64(out long n))
                        size = n;
                    string? digest = GetString(asset, "digest");
                    if (digest != null && digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
                        sha = digest["sha256:".Length..].ToLowerInvariant();
                    break;
                }
            }
            return new ReleaseInfo(version, page, url, size, sha);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? GetString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
