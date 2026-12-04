using System.Windows;
using System.Windows.Media;
using CuteTail.Core;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace CuteTail.Services;

/// <summary>Applies the Fluent theme (WPF-UI) and keeps the log palette and level brushes in step with it.</summary>
public static class ThemeService
{
    private static Window? _watched;
    private static ThemeChoice _choice = ThemeChoice.Dark;
    private static bool _applying;

    public static bool IsDark => LogPalette.Current.IsDark;

    // The aqua green of the cat icon: the app's own accent instead of the Windows one.
    private static readonly Color[] DarkAccent = [Rgb(0x14B8A6), Rgb(0x2DD4BF), Rgb(0x5EEAD4), Rgb(0x99F6E4)];
    private static readonly Color[] LightAccent = [Rgb(0x0D9488), Rgb(0x0F766E), Rgb(0x115E59), Rgb(0x134E4A)];

    public static Color Accent => IsDark ? DarkAccent[1] : LightAccent[1];

    public static void Initialize()
    {
        ApplicationThemeManager.Changed += (theme, _) =>
        {
            bool dark = theme == ApplicationTheme.Dark || theme == ApplicationTheme.HighContrast;
            ApplyAccent(dark);
            SyncPalette(dark);
            // Windows switched theme on its own (choice "System"): switch again our way, with the accent set first.
            if (!_applying && _choice == ThemeChoice.System)
                Application.Current?.Dispatcher.BeginInvoke(() => Apply(ThemeChoice.System, _watched ?? Application.Current.MainWindow));
        };
    }

    private static void ApplyAccent(bool dark)
    {
        var c = dark ? DarkAccent : LightAccent;
        ApplicationAccentColorManager.Apply(c[0], c[1], c[2], c[3]);
    }

    private static Color Rgb(int rgb) => Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);

    public static void Apply(ThemeChoice choice, Window? window)
    {
        _applying = true;
        try
        {
            ApplyCore(choice, window);
        }
        finally
        {
            _applying = false;
        }
    }

    private static void ApplyCore(ThemeChoice choice, Window? window)
    {
        _choice = choice;
        if (_watched != null)
        {
            SystemThemeWatcher.UnWatch(_watched);
            _watched = null;
        }

        ApplicationTheme theme = choice switch
        {
            ThemeChoice.Light => ApplicationTheme.Light,
            ThemeChoice.System => ApplicationThemeManager.GetSystemTheme() == SystemTheme.Light ? ApplicationTheme.Light : ApplicationTheme.Dark,
            _ => ApplicationTheme.Dark,
        };
        // The accent goes in before the switch too: the theme's own brushes (AccentButtonBackground and the like)
        // take the accent colours that are there when its dictionary loads, so they must already be this theme's.
        ApplyAccent(theme == ApplicationTheme.Dark);
        ApplicationThemeManager.Apply(theme, WindowBackdropType.None, false);
        ApplyAccent(theme == ApplicationTheme.Dark);

        if (choice == ThemeChoice.System && window != null)
        {
            SystemThemeWatcher.Watch(window, WindowBackdropType.None, false);
            _watched = window;
        }
        SyncPalette(theme == ApplicationTheme.Dark);
    }

    private static void SyncPalette(bool dark)
    {
        LogPalette.SetCurrent(dark);
        var p = LogPalette.Current;
        var res = Application.Current.Resources;
        res["Log.Background"] = p.Background;
        res["Log.Debug"] = p.Debug;
        res["Log.Info"] = p.Info;
        res["Log.Warning"] = p.Warning;
        res["Log.Error"] = p.Error;
        res["Log.Other"] = p.TextDim;
        res["Log.Bookmark"] = p.Bookmark;
        res["Log.Live"] = LogPalette.Parse(dark ? "#4ADE80" : "#16A34A");
        res["Log.Accent"] = new SolidColorBrush(Accent);
        // Text on the accent: dark on the pale dark-theme aqua, white on the deep light-theme teal.
        res["Log.OnAccent"] = LogPalette.Parse(dark ? "#062925" : "#FFFFFF");
    }
}
