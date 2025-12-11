using System.Threading.Tasks;

namespace SimWorld.Window.Avalonia.Services.Settings;

/// <summary>
/// Service for managing user settings persistence.
/// RFC-014 Phase 3: Preferences/settings system.
/// </summary>
public interface ISettingsService
{
    /// <summary>
    /// Gets the current user settings.
    /// </summary>
    UserSettings Settings { get; }

    /// <summary>
    /// Loads settings from persistent storage.
    /// </summary>
    Task LoadAsync();

    /// <summary>
    /// Saves current settings to persistent storage.
    /// </summary>
    Task SaveAsync();

    /// <summary>
    /// Resets settings to defaults.
    /// </summary>
    void ResetToDefaults();
}
