using System.Windows;
using Microsoft.Win32;

namespace AlarmClock.Services;

public sealed class ThemeService
{
    public const string System = "System";
    public const string Light = "Light";
    public const string Dark = "Dark";

    public string CurrentPreference { get; private set; } = System;

    public event EventHandler? ThemeChanged;

    public void Apply(string preference)
    {
        CurrentPreference = preference switch
        {
            Light => Light,
            Dark => Dark,
            _ => System
        };

        var useDark = CurrentPreference switch
        {
            Light => false,
            Dark => true,
            _ => IsSystemDark()
        };

        var app = Application.Current;
        if (app is null)
            return;

        var dicts = app.Resources.MergedDictionaries;
        // Keep Styles.xaml (index 0), swap theme at index 1
        while (dicts.Count > 1)
            dicts.RemoveAt(dicts.Count - 1);

        var themeUri = new Uri(
            useDark
                ? "pack://application:,,,/Themes/DarkTheme.xaml"
                : "pack://application:,,,/Themes/LightTheme.xaml");

        dicts.Add(new ResourceDictionary { Source = themeUri });
        ThemeChanged?.Invoke(this, EventArgs.Empty);

    }

    public static bool IsSystemDark()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            var value = key?.GetValue("AppsUseLightTheme");
            if (value is int i)
                return i == 0;
        }
        catch
        {
            // ignore
        }

        return false;
    }
}
