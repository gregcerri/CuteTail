using System.Windows;
using System.Windows.Threading;
using CuteTail.Core;
using CuteTail.Services;

namespace CuteTail;

/// <summary>The "What's new" card: once after each update, and on request from Settings → About.</summary>
public partial class MainWindow
{
    /// <summary>
    /// Compares the version that ran last with this one. After an update the card shows, a moment after the window,
    /// once. A first start or the same version again shows nothing.
    /// </summary>
    private void ShowWhatsNewAfterUpdate()
    {
        var settings = _vm.Settings;
        var current = UpdateService.Current;
        string last = settings.LastRunVersion;
        settings.LastRunVersion = current.ToString(3);
        if (settings.IsFirstStart)
            return;
        Version? previous = Version.TryParse(last, out var parsed) ? ReleaseInfo.Normalize(parsed) : null;
        if (previous != null && previous >= current)
            return;
        var entries = WhatsNew.Between(previous, current);
        if (entries.Count == 0)
            return;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            ShowWhatsNew(entries, previous);
        };
        timer.Start();
    }

    /// <summary>The card with these versions' news. <paramref name="previous"/>, when known, is the version updated from.</summary>
    public void ShowWhatsNew(IReadOnlyList<WhatsNewEntry> entries, Version? previous = null)
    {
        if (entries.Count == 0)
            return;
        WhatsNewTitle.Text = $"What's new in CuteTail {entries[0].VersionText}";
        WhatsNewSubtitle.Text = previous != null
            ? $"Updated from {previous.ToString(3)}"
            : "The latest changes";
        WhatsNewList.ItemsSource = entries;
        WhatsNewPanel.Visibility = Visibility.Visible;
    }

    private void OnWhatsNewClose(object sender, RoutedEventArgs e) => WhatsNewPanel.Visibility = Visibility.Collapsed;

    private void OnWhatsNewNotes(object sender, RoutedEventArgs e) => OpenUrl("https://github.com/gregcerri/CuteTail/releases");
}
