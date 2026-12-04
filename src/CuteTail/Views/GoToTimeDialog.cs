using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Wpf.Ui.Controls;

namespace CuteTail.Views;

/// <summary>
/// Asks where to jump: a time typed by hand, or one of the quick choices (start, a few minutes before the last line, end).
/// Returns the text for <see cref="ViewModels.LogTabViewModel.GoToTime"/>, or null when cancelled.
/// </summary>
public static class GoToTimeDialog
{
    private static readonly (string Label, string Value)[] QuickChoices =
    [
        ("Start", "start"), ("−1 h", "-1h"), ("−15 min", "-15m"), ("−5 min", "-5m"), ("−1 min", "-1m"), ("End", "end"),
    ];

    public static string? Show(Window owner, string initial, DateTime? first, DateTime? last)
    {
        string? result = null;
        FluentWindow? window = null;

        var secondary = (Brush)Application.Current.FindResource("TextFillColorSecondaryBrush");
        var tertiary = (Brush)Application.Current.FindResource("TextFillColorTertiaryBrush");

        var range = new System.Windows.Controls.TextBlock { FontSize = 13, Margin = new Thickness(0, 0, 0, 14), TextWrapping = TextWrapping.Wrap };
        range.Inlines.Add(new System.Windows.Documents.Run("This view  ") { Foreground = tertiary });
        range.Inlines.Add(new System.Windows.Documents.Run(RangeText(first, last)) { FontWeight = FontWeights.SemiBold });

        var box = new Wpf.Ui.Controls.TextBox
        {
            Text = initial,
            PlaceholderText = "e.g. 14:05, 14:05:30, 2026-12-03 14:05 or -10m",
            Icon = new SymbolIcon(SymbolRegular.Clock24),
        };
        var hint = new System.Windows.Controls.TextBlock
        {
            Text = "A time, a date and time, or a time before the last line: -30s, -5m, -1h30m",
            FontSize = 12,
            Foreground = secondary,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(2, 6, 0, 14),
        };

        var quick = new WrapPanel();
        foreach (var (label, value) in QuickChoices)
        {
            var button = new Wpf.Ui.Controls.Button
            {
                Content = label,
                Padding = new Thickness(12, 4, 12, 5),
                Margin = new Thickness(0, 0, 6, 6),
                FontSize = 12,
                ToolTip = value switch
                {
                    "start" => "The first line",
                    "end" => "The last line, and follow the file again",
                    _ => $"{label.Replace("−", "")} before the last line",
                },
            };
            button.Click += (_, _) =>
            {
                result = value;
                window!.DialogResult = true;
            };
            quick.Children.Add(button);
        }

        var ok = new Wpf.Ui.Controls.Button
        {
            Content = "Go",
            Appearance = ControlAppearance.Primary,
            IsDefault = true,
            MinWidth = 90,
            Margin = new Thickness(0, 0, 8, 0),
            Icon = new SymbolIcon(SymbolRegular.ArrowRight24),
        };
        var cancel = new Wpf.Ui.Controls.Button { Content = "Cancel", IsCancel = true, MinWidth = 90 };
        ok.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(box.Text))
                return;
            result = box.Text;
            window!.DialogResult = true;
        };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);

        var panel = new StackPanel { Margin = new Thickness(20, 6, 20, 20) };
        panel.Children.Add(range);
        panel.Children.Add(box);
        panel.Children.Add(hint);
        panel.Children.Add(new System.Windows.Controls.TextBlock
        {
            Text = "QUICK",
            FontSize = 11,
            FontWeight = FontWeights.SemiBold,
            Foreground = tertiary,
            Margin = new Thickness(0, 0, 0, 6),
        });
        panel.Children.Add(quick);
        panel.Children.Add(buttons);

        var root = new DockPanel();
        var titleBar = new TitleBar { Title = "Go to time", ShowMaximize = false, ShowMinimize = false };
        DockPanel.SetDock(titleBar, Dock.Top);
        root.Children.Add(titleBar);
        root.Children.Add(panel);

        window = new FluentWindow
        {
            Owner = owner,
            Title = "Go to time",
            Width = 460,
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ExtendsContentIntoTitleBar = true,
            WindowBackdropType = WindowBackdropType.None,
            Content = root,
            ShowInTaskbar = false,
        };
        window.Loaded += (_, _) =>
        {
            box.Focus();
            box.SelectAll();
            Keyboard.Focus(box);
        };
        return window.ShowDialog() == true ? result : null;
    }

    private static string RangeText(DateTime? first, DateTime? last)
    {
        if (first is not { } a || last is not { } b)
            return "no lines with a time";
        return a.Date == b.Date
            ? $"{a:yyyy-MM-dd}   {a:HH:mm:ss} → {b:HH:mm:ss}"
            : $"{a:yyyy-MM-dd HH:mm:ss} → {b:yyyy-MM-dd HH:mm:ss}";
    }
}
