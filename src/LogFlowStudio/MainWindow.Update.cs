using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Windows;
using LogFlowStudio.Core;
using LogFlowStudio.Services;

namespace LogFlowStudio;

/// <summary>The "new version available" notice and the in-place update.</summary>
public partial class MainWindow
{
    private ReleaseInfo? _update;
    private CancellationTokenSource? _updateCancel;
    private bool _restartAfterClose;

    /// <summary>A few seconds after start, at most once a day, asks GitHub whether a newer version is out.</summary>
    private async Task CheckForUpdatesInBackground()
    {
        var settings = _vm.Settings;
        if (!settings.CheckForUpdates || DateTime.Now - settings.LastUpdateCheck < TimeSpan.FromHours(20))
            return;
        await Task.Delay(TimeSpan.FromSeconds(5));
        var latest = await UpdateService.GetLatestAsync();
        if (latest == null)
            return; // offline: try again at the next start
        settings.LastUpdateCheck = DateTime.Now;
        if (latest.IsNewerThan(UpdateService.Current))
            ShowUpdate(latest);
    }

    public void ShowUpdate(ReleaseInfo release)
    {
        if (_updateCancel != null)
            return; // already installing
        _update = release;
        bool canInstall = UpdateService.CanInstall(release);
        UpdateTitle.Text = $"LogFlow Studio {release.VersionText} is available";
        UpdateText.Text = canInstall
            ? $"You have {UpdateService.CurrentText}. Update now downloads it ({release.DownloadSize / 1048576.0:0} MB) and restarts the app; tabs and settings are kept."
            : $"You have {UpdateService.CurrentText}. Download the new version from its release page.";
        UpdateNowButton.Content = canInstall ? "Update now" : "Download";
        UpdateNowButton.IsEnabled = true;
        UpdateLaterButton.Content = "Later";
        UpdateProgress.Visibility = Visibility.Collapsed;
        UpdatePanel.Visibility = Visibility.Visible;
    }

    private async void OnUpdateNow(object sender, RoutedEventArgs e)
    {
        if (_update == null || _updateCancel != null)
            return;
        if (!UpdateService.CanInstall(_update))
        {
            OpenUrl(_update.PageUrl);
            UpdatePanel.Visibility = Visibility.Collapsed;
            return;
        }

        var cancel = _updateCancel = new CancellationTokenSource();
        UpdateNowButton.IsEnabled = false;
        UpdateLaterButton.Content = "Cancel";
        UpdateProgress.Value = 0;
        UpdateProgress.Visibility = Visibility.Visible;
        UpdateText.Text = "Downloading…";
        var progress = new Progress<double>(p =>
        {
            UpdateProgress.Value = p;
            UpdateText.Text = $"Downloading… {p:P0}";
        });
        try
        {
            await UpdateService.InstallAsync(_update, progress, cancel.Token);
            UpdateText.Text = "Restarting…";
            _restartAfterClose = true;
            Close();
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        {
            UpdatePanel.Visibility = Visibility.Collapsed;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or InvalidDataException or UnauthorizedAccessException or OperationCanceledException)
        {
            UpdateText.Text = "The update failed: " + ex.Message;
            UpdateProgress.Visibility = Visibility.Collapsed;
            UpdateNowButton.Content = "Try again";
            UpdateNowButton.IsEnabled = true;
            UpdateLaterButton.Content = "Later";
        }
        finally
        {
            _updateCancel = null;
            cancel.Dispose();
        }
    }

    private void OnUpdateNotes(object sender, RoutedEventArgs e)
    {
        if (_update != null)
            OpenUrl(_update.PageUrl);
    }

    private void OnUpdateLater(object sender, RoutedEventArgs e)
    {
        if (_updateCancel != null)
            _updateCancel.Cancel();
        else
            UpdatePanel.Visibility = Visibility.Collapsed;
    }

    /// <summary>After an update the window has closed and saved the session: start the new exe.</summary>
    private void OnClosedRestart(object? sender, EventArgs e)
    {
        if (!_restartAfterClose)
            return;
        try
        {
            UpdateService.Restart();
        }
        catch (Win32Exception)
        {
            // The new exe is in place; it runs at the next start.
        }
    }

    public static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
        }
    }
}
