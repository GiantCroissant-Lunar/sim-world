using System;
using Avalonia;
using Avalonia.Styling;

namespace SimWorld.Window.Avalonia.Services.Settings;

/// <summary>
/// Service for managing application theme (dark/light).
/// RFC-014 Phase 3: Dark/light theme switching.
/// </summary>
public sealed class ThemeService
{
    private readonly ISettingsService _settings;

    public ThemeService(ISettingsService settings)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
    }

    /// <summary>
    /// Gets the current theme variant.
    /// </summary>
    public ThemeVariant CurrentTheme => _settings.Settings.Theme switch
    {
        "Light" => ThemeVariant.Light,
        "Dark" => ThemeVariant.Dark,
        _ => ThemeVariant.Default
    };

    /// <summary>
    /// Sets the application theme.
    /// </summary>
    /// <param name="theme">Theme name: "Dark", "Light", or "System"</param>
    public void SetTheme(string theme)
    {
        _settings.Settings.Theme = theme;

        var variant = theme switch
        {
            "Light" => ThemeVariant.Light,
            "Dark" => ThemeVariant.Dark,
            _ => ThemeVariant.Default
        };

        if (Application.Current is not null)
        {
            Application.Current.RequestedThemeVariant = variant;
        }
    }

    /// <summary>
    /// Toggles between dark and light themes.
    /// </summary>
    public void ToggleTheme()
    {
        var newTheme = _settings.Settings.Theme == "Dark" ? "Light" : "Dark";
        SetTheme(newTheme);
    }

    /// <summary>
    /// Applies the saved theme on startup.
    /// </summary>
    public void ApplySavedTheme()
    {
        SetTheme(_settings.Settings.Theme);
    }
}
