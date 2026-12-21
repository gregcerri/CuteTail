namespace CuteTail.Core;

/// <summary>What one version brought, in a few lines for the "What's new" card.</summary>
public sealed record WhatsNewEntry(Version Version, IReadOnlyList<string> Items)
{
    public string VersionText => Version.ToString(3);
}

/// <summary>
/// The news shown once after an update. Add an entry at the top for each release that changes something a user
/// would notice; keep each line short and about what the user can do.
/// </summary>
public static class WhatsNew
{
    /// <summary>Newest first.</summary>
    public static IReadOnlyList<WhatsNewEntry> Entries { get; } =
    [
        new(new Version(1, 2, 4),
        [
            "Each device card shows whether the PC answers ping: a green or red dot on its icon. Hover it for the reply time.",
            "Turn it off in Settings → Ping the devices, if your network blocks ping.",
        ]),
        new(new Version(1, 2, 3),
        [
            "Releases are now built by GitHub from the public source code, and each download can be verified. See the project page.",
            "Updating is more reliable: the app saves your tabs first, then swaps in the new version and restarts.",
        ]),
        new(new Version(1, 2, 1),
        [
            "After an update, this card shows what changed. You can open it again from Settings → About.",
        ]),
        new(new Version(1, 2, 0),
        [
            "The toolbar sits in the title bar, in groups: one more row for the log.",
            "A new look: the teal of the cat icon, a solid background and a dimmer date in the log lines.",
            "Focus mode (F11) also hides the tabs: the log takes almost the whole screen.",
            "Ctrl+click adds a line to the selection or takes it out. Right-click to copy them.",
            "Go to time (Ctrl+G) has quick buttons, and takes times like -5m, counted back from the last line.",
            "When filters are hidden but on, a small note beside the tabs says so.",
            "Starts about a second faster.",
        ]),
    ];

    /// <summary>At most this many versions in one card; the release page has the rest.</summary>
    public const int MaxVersions = 3;

    /// <summary>
    /// The entries to show after the app went from <paramref name="previous"/> to <paramref name="current"/>, newest first.
    /// <paramref name="previous"/> is null when the version that ran before is not known (it was not recorded before
    /// 1.2.1): then everything up to <paramref name="current"/> is news.
    /// </summary>
    public static IReadOnlyList<WhatsNewEntry> Between(Version? previous, Version current) =>
        Entries
            .Where(e => e.Version <= current && (previous == null || e.Version > previous))
            .Take(MaxVersions)
            .ToList();
}
