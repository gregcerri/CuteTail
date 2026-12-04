using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using CuteTail.ViewModels;
using CuteTail.Views;
using Wpf.Ui.Controls;
using MenuItem = System.Windows.Controls.MenuItem;

namespace CuteTail;

public partial class MainWindow : FluentWindow
{
    private readonly MainViewModel _vm;

    public MainWindow(MainViewModel vm)
    {
        _vm = vm;
        DataContext = vm;
        InitializeComponent();

        RestorePlacement();
        UpdateBrowserColumn();
        UpdateTerminalRow();
        // While typing in the terminal, keys like Ctrl+L or F3 belong to the remote shell, not to the log view.
        TerminalPanel.IsKeyboardFocusWithinChanged += (_, e) => SuspendShortcuts((bool)e.NewValue);
        vm.PropertyChanged += OnViewModelPropertyChanged;
        vm.Toast += (_, message) => ShowToast(message);
        vm.GoToTimeRequested += AskGoToTime;
        vm.TimelineRequested += AskTimeline;
        Loaded += (_, _) =>
        {
            vm.Browser.Start();
            UpdateToolLabels();
            _ = CheckForUpdatesInBackground();
            ShowWhatsNewAfterUpdate();
        };
        // The tray icon of the alerts waits until the window is on screen, so it does not slow the start.
        ContentRendered += (_, _) => Dispatcher.BeginInvoke(vm.Alerts.Start, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        Closing += OnClosing;
        Closed += OnClosedRestart;
        Drop += OnDrop;
        DragOver += OnDragOver;
        SizeChanged += (_, _) => UpdateToolLabels();
        SourceInitialized += (_, _) => HwndSource.FromHwnd(new WindowInteropHelper(this).Handle)?.AddHook(KeepVisible);
    }

    /// <summary>
    /// WPF's window chrome turns WS_VISIBLE off and back on around each WM_SIZE of a maximized window, to update the
    /// system menu without redrawing. When the window opens maximized this can make it vanish for a moment and come
    /// back. A style change that only hides the window is turned into no change (hiding for real goes through
    /// ShowWindow, which does not pass here).
    /// </summary>
    private static IntPtr KeepVisible(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int WM_STYLECHANGING = 0x007C, GWL_STYLE = -16, WS_VISIBLE = 0x10000000;
        if (msg == WM_STYLECHANGING && wParam.ToInt32() == GWL_STYLE)
        {
            int oldStyle = Marshal.ReadInt32(lParam);
            int newStyle = Marshal.ReadInt32(lParam, 4);
            if ((oldStyle & WS_VISIBLE) != 0 && newStyle == (oldStyle & ~WS_VISIBLE))
                Marshal.WriteInt32(lParam, 4, oldStyle);
        }
        return IntPtr.Zero;
    }

    /// <summary>Width of the toolbar with its labels, measured while they show.</summary>
    private double _fullToolbarWidth;

    /// <summary>The title bar takes the icon and the window buttons; the toolbar gets the rest.</summary>
    private const double TitleBarReserved = 200;

    /// <summary>Shows the labels next to the toolbar icons only when they fit, else icons alone.</summary>
    private void UpdateToolLabels()
    {
        if (!IsLoaded)
            return;
        bool showing = Resources["ToolLabelVisibility"] is not Visibility current || current == Visibility.Visible;
        if (showing && LeftTools.IsVisible)
        {
            LeftTools.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            RightTools.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            _fullToolbarWidth = LeftTools.DesiredSize.Width + RightTools.DesiredSize.Width;
        }
        var visibility = _fullToolbarWidth > 0 && _fullToolbarWidth <= ActualWidth - TitleBarReserved ? Visibility.Visible : Visibility.Collapsed;
        if (Resources["ToolLabelVisibility"] is not Visibility old || old != visibility)
            Resources["ToolLabelVisibility"] = visibility;
    }

    public void ShowToast(string message, bool isError = false)
    {
        bool warning = isError || message.Contains("not found", StringComparison.OrdinalIgnoreCase) || message.Contains("failed", StringComparison.OrdinalIgnoreCase);
        var snackbar = new Snackbar(SnackbarPresenter)
        {
            Title = warning ? "Attention" : "CuteTail",
            Content = message,
            Appearance = warning ? ControlAppearance.Caution : ControlAppearance.Secondary,
            Icon = new SymbolIcon(warning ? SymbolRegular.Warning24 : SymbolRegular.Info24),
            Timeout = TimeSpan.FromSeconds(warning ? 5 : 3),
        };
        snackbar.Show();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.ShowBrowser) or nameof(MainViewModel.FocusMode))
            UpdateBrowserColumn();
        else if (e.PropertyName == nameof(MainViewModel.ShowTerminal))
            UpdateTerminalRow();
    }

    private void UpdateBrowserColumn()
    {
        bool show = _vm.ShowBrowser && !_vm.FocusMode;
        Browser.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        Splitter.Visibility = Browser.Visibility;
        BrowserColumn.Width = show ? new GridLength(Math.Clamp(_vm.Settings.BrowserWidth, 200, 600)) : new GridLength(0);
        SplitterColumn.Width = show ? new GridLength(10) : new GridLength(0);
    }

    private void UpdateTerminalRow()
    {
        bool show = _vm.ShowTerminal;
        TerminalPanel.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        TerminalSplitter.Visibility = TerminalPanel.Visibility;
        TerminalRow.Height = show ? new GridLength(Math.Clamp(_vm.Settings.TerminalHeight, 120, 2000)) : new GridLength(0);
    }

    private void OnTerminalSplitterDragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e) =>
        _vm.Settings.TerminalHeight = TerminalRow.ActualHeight;

    private List<System.Windows.Input.InputBinding>? _suspendedShortcuts;

    private void SuspendShortcuts(bool suspend)
    {
        if (suspend && _suspendedShortcuts == null)
        {
            _suspendedShortcuts = InputBindings.Cast<System.Windows.Input.InputBinding>().ToList();
            InputBindings.Clear();
        }
        else if (!suspend && _suspendedShortcuts != null)
        {
            foreach (var binding in _suspendedShortcuts)
                InputBindings.Add(binding);
            _suspendedShortcuts = null;
        }
    }

    private void OnSplitterDragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e) =>
        _vm.Settings.BrowserWidth = BrowserColumn.ActualWidth;

    private void RestorePlacement()
    {
        var p = _vm.Settings.Window;
        Width = Math.Max(MinWidth, p.Width);
        Height = Math.Max(MinHeight, p.Height);
        if (!double.IsNaN(p.Left) && !double.IsNaN(p.Top) &&
            p.Left > SystemParameters.VirtualScreenLeft - 50 && p.Top > SystemParameters.VirtualScreenTop - 50 &&
            p.Left < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 100 &&
            p.Top < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 100)
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = p.Left;
            Top = p.Top;
        }
        if (p.Maximized)
            WindowState = WindowState.Maximized;
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        var p = _vm.Settings.Window;
        var bounds = WindowState == WindowState.Normal ? new Rect(Left, Top, Width, Height) : RestoreBounds;
        p.Left = bounds.Left;
        p.Top = bounds.Top;
        p.Width = bounds.Width;
        p.Height = bounds.Height;
        p.Maximized = WindowState == WindowState.Maximized;
        if (_vm.ShowBrowser)
            _vm.Settings.BrowserWidth = BrowserColumn.ActualWidth;
        _vm.Shutdown();
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] paths)
            return;
        foreach (string path in paths)
        {
            if (File.Exists(path))
            {
                _vm.Open(path);
            }
            else if (Directory.Exists(path))
            {
                string? active = Core.LogSeries.FindActiveLog(path);
                if (active != null)
                    _vm.Open(active);
            }
        }
    }

    private void OnBookmarksClick(object sender, RoutedEventArgs e)
    {
        var tab = _vm.SelectedTab;
        if (tab == null)
            return;
        var menu = new ContextMenu { PlacementTarget = BookmarksButton, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        menu.Items.Add(MenuItemFor("Toggle bookmark", "Ctrl+F2", SymbolRegular.BookmarkAdd24, () => tab.ToggleBookmark(null)));
        menu.Items.Add(MenuItemFor("Next bookmark", "F2", SymbolRegular.ArrowDown24, tab.NextBookmark));
        menu.Items.Add(MenuItemFor("Previous bookmark", "Shift+F2", SymbolRegular.ArrowUp24, tab.PreviousBookmark));

        var lines = tab.BookmarkedLines();
        if (lines.Count > 0)
        {
            menu.Items.Add(new Separator());
            foreach (var line in lines.Take(40))
            {
                string text = line.Raw.Length > 110 ? line.Raw[..110] + "â€¦" : line.Raw;
                var item = new MenuItem { Header = text, FontFamily = (System.Windows.Media.FontFamily)FindResource("MonoFont"), FontSize = 12 };
                item.Click += (_, _) => tab.GoToLine(line);
                menu.Items.Add(item);
            }
            menu.Items.Add(new Separator());
            menu.Items.Add(MenuItemFor("Clear all bookmarks", null, SymbolRegular.BookmarkOff24, tab.ClearBookmarks));
        }
        menu.IsOpen = true;
    }

    private void OnExportClick(object sender, RoutedEventArgs e)
    {
        var tab = _vm.SelectedTab;
        if (tab == null)
            return;
        var menu = new ContextMenu { PlacementTarget = ExportButton, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        menu.Items.Add(MenuItemFor("Export shown linesâ€¦", null, SymbolRegular.ArrowExportLtr24, async () => await tab.ExportFiltered()));
        menu.Items.Add(MenuItemFor("Export selected linesâ€¦", null, SymbolRegular.CopySelect20, async () => await tab.ExportSelection()));
        menu.IsOpen = true;
    }

    private static MenuItem MenuItemFor(string header, string? gesture, SymbolRegular icon, Action action)
    {
        var item = new MenuItem { Header = header, InputGestureText = gesture ?? "", Icon = new SymbolIcon(icon) };
        item.Click += (_, _) => action();
        return item;
    }

    private void OnSettingsClick(object sender, RoutedEventArgs e)
    {
        var window = new SettingsWindow(_vm.Settings) { Owner = this };
        if (window.ShowDialog() == true)
        {
            _vm.Theme = _vm.Settings.Theme;
            _vm.ApplySettings();
        }
    }

    private string _lastGoToTime = "";

    private void AskGoToTime()
    {
        var tab = _vm.SelectedTab;
        if (tab == null)
            return;
        // Start from the time of the selected line, so a small change of it is quick to type.
        string initial = tab.SelectedLine?.Timestamp is { } selected ? selected.ToString("HH:mm:ss") : _lastGoToTime;
        var (first, last) = tab.TimeRange();
        string? text = GoToTimeDialog.Show(this, initial, first, last);
        if (string.IsNullOrWhiteSpace(text))
            return;
        text = text.Trim();
        if (text is not ("start" or "end"))
            _lastGoToTime = text;
        string? problem = tab.GoToTime(text);
        if (problem != null)
            ShowToast(problem);
    }

    private void AskTimeline()
    {
        var paths = TimelinePicker.Show(this, _vm.Browser.Devices);
        if (paths is { Count: > 1 })
            _vm.OpenTimeline(paths);
    }

    private void OnAlertsClick(object sender, RoutedEventArgs e)
    {
        var window = new AlertsWindow(_vm.Settings.AlertRules, _vm.AlertsMuted, _vm.Alerts) { Owner = this };
        if (window.ShowDialog() == true)
        {
            _vm.Settings.AlertRules = window.Rules;
            _vm.AlertsMuted = window.Muted;
            _vm.ApplySettings();
        }
    }

    private void OnHighlightsClick(object sender, RoutedEventArgs e)
    {
        var window = new HighlightEditorWindow(_vm.Settings.HighlightRules) { Owner = this };
        if (window.ShowDialog() == true)
        {
            _vm.Settings.HighlightRules = window.Rules;
            _vm.ApplySettings();
        }
    }
}
