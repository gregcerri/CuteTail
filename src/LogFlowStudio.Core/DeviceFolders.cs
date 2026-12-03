using System.Text.RegularExpressions;

namespace LogFlowStudio.Core;

/// <summary>
/// Device folders: the logs folder holds one sub-folder per machine, named after the machine's IPv4 address,
/// optionally with a prefix (<c>10.0.0.5</c>, <c>PC-10.0.0.5</c>, <c>line2_10.0.0.5</c>).
/// </summary>
public static partial class DeviceFolders
{
    [GeneratedRegex(@"(?:^|[^0-9.])((?:25[0-5]|2[0-4]\d|1?\d?\d)(?:\.(?:25[0-5]|2[0-4]\d|1?\d?\d)){3})$")]
    private static partial Regex TrailingAddress();

    /// <summary>The IPv4 address a folder name ends with (<c>PC-10.0.0.5</c> → <c>10.0.0.5</c>), or null.</summary>
    public static string? AddressOf(string folderName)
    {
        var match = TrailingAddress().Match(folderName);
        return match.Success ? match.Groups[1].Value : null;
    }

    /// <summary>What comes before the address (<c>PC-10.0.0.5</c> → <c>PC</c>); empty when there is none.</summary>
    public static string PrefixOf(string folderName)
    {
        string? address = AddressOf(folderName);
        return address == null ? "" : folderName[..^address.Length].TrimEnd('-', '_', ' ', '.');
    }

    /// <summary>The folder a path refers to: the path itself when it is a folder, otherwise the folder of the file.</summary>
    public static string FolderName(string path)
    {
        string folder = Directory.Exists(path) ? path : Path.GetDirectoryName(path) ?? path;
        return Path.GetFileName(folder.TrimEnd('\\', '/'));
    }

    /// <summary>Short name of the device of a log or folder: its address when the folder name ends with one, else the folder name.</summary>
    public static string DisplayName(string path)
    {
        string name = FolderName(path);
        return AddressOf(name) ?? name;
    }
}
