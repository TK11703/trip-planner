namespace TripPlanner.Web.Features.Theme;

public enum ThemeMode
{
    Light,
    Dark,
    System
}

public enum ThemeModeSource
{
    DeviceBrowser,
    AccountPreference,
    TemporaryVisitorChoice
}

public static class ThemeModeNames
{
    public const string Light = "light";
    public const string Dark = "dark";
    public const string System = "system";
    public const string CookieName = "tp-theme";
    public const string AccountPreference = "accountPreference";
    public const string DeviceBrowser = "deviceBrowser";
    public const string TemporaryVisitorChoice = "temporaryVisitorChoice";

    public static string ToCssValue(this ThemeMode mode) => mode switch
    {
        ThemeMode.Dark => Dark,
        ThemeMode.Light => Light,
        _ => System
    };

    public static string ToSourceValue(this ThemeModeSource source) => source switch
    {
        ThemeModeSource.AccountPreference => AccountPreference,
        ThemeModeSource.TemporaryVisitorChoice => TemporaryVisitorChoice,
        _ => DeviceBrowser
    };

    /// <summary>Parses a stored or applied mode; missing or unrecognized values mean System.</summary>
    public static ThemeMode FromCssValue(string? value)
    {
        if (string.Equals(value, Dark, StringComparison.OrdinalIgnoreCase)) return ThemeMode.Dark;
        if (string.Equals(value, Light, StringComparison.OrdinalIgnoreCase)) return ThemeMode.Light;
        return ThemeMode.System;
    }

    public static ThemeMode FromContract(TripPlanner.Contracts.Theme.ThemeMode mode) => mode switch
    {
        TripPlanner.Contracts.Theme.ThemeMode.Dark => ThemeMode.Dark,
        TripPlanner.Contracts.Theme.ThemeMode.Light => ThemeMode.Light,
        _ => ThemeMode.System
    };

    public static TripPlanner.Contracts.Theme.ThemeMode ToContract(this ThemeMode mode) => mode switch
    {
        ThemeMode.Dark => TripPlanner.Contracts.Theme.ThemeMode.Dark,
        ThemeMode.Light => TripPlanner.Contracts.Theme.ThemeMode.Light,
        _ => TripPlanner.Contracts.Theme.ThemeMode.System
    };
}
